using BacchusShipping.Models;
using Microsoft.EntityFrameworkCore;

namespace BacchusShipping.Services
{
    /// <summary>A rule was broken; the message is safe to show to the user.</summary>
    /// <remarks>
    /// Our own kind of exception (error). Code anywhere can write <c>throw new ShopException("...")</c>
    /// to stop what it is doing; <see cref="ShopExceptionFilter"/> then sends the message to the browser.
    /// ": Exception" means it inherits from .NET's built-in Exception class.
    /// </remarks>
    public class ShopException : Exception
    {
        // statusCode is optional; when left out it is 400 Bad Request ("the request was wrong").
        // ": base(message)" passes the message on to the Exception class.
        public ShopException(string message, int statusCode = StatusCodes.Status400BadRequest) : base(message)
        {
            StatusCode = statusCode;
        }

        /// <summary>The HTTP status code to answer with (400, 403, 404, 409, ...).</summary>
        public int StatusCode { get; }

        /// <summary>Shortcut for "X not found." with status 404, e.g. <c>ShopException.NotFound("Order")</c>.</summary>
        public static ShopException NotFound(string what) => new ShopException(Text.T($"{what} not found."), StatusCodes.Status404NotFound);
    }

    /// <summary>
    /// A price summary shown on the checkout page before the customer places the order:
    /// totals, discount, delivery fee, any problems, and the delivery times they can pick.
    /// </summary>
    public class CheckoutQuote
    {
        public decimal Subtotal { get; set; }
        public decimal Discount { get; set; }
        public Campaign Campaign { get; set; }
        public decimal DeliveryFee { get; set; }
        public decimal Total { get; set; }
        public DeliveryZone Zone { get; set; }
        public bool MeetsMinimum { get; set; }
        // Messages such as "Only 2 of X left." that stop the order from being placed.
        public List<string> Problems { get; set; } = new();
        public IReadOnlyList<DateTime> TimeSlots { get; set; }
    }

    /// <summary>Checkout, order status and deliveries: everything that moves stock or an order along.</summary>
    /// <remarks>
    /// The life of an order:
    /// Placed → (staff) Preparing → (driver picks up) OutForDelivery → (ID checked) Delivered.
    /// It can become Cancelled: by the customer before preparing starts, by the driver refusing it, or by an admin.
    /// </remarks>
    public class OrderService
    {
        private readonly ApplicationDbContext _db;
        private readonly TimeProvider _clock;

        // The database and the clock are given to us by dependency injection.
        // Tests give a fake clock instead, so they can pretend it is any date and time.
        public OrderService(ApplicationDbContext db, TimeProvider clock)
        {
            _db = db;
            _clock = clock;
        }

        /// <summary>The shop's wall-clock time; time slots and campaigns are in local time.</summary>
        public DateTime Now => _clock.GetLocalNow().DateTime;

        // The error text when the order is smaller than the zone's minimum. {1:0} shows the number without decimals.
        private static string MinimumMessage(DeliveryZone zone) =>
            Text.F("The minimum order for {0} is {1:0} kr before discounts.", Text.Pick(zone.Name, zone.NameSv), zone.MinOrderAmount);

        /// <summary>"out for delivery" for OutForDelivery, in the request's language.</summary>
        private static string StatusName(string status) =>
            Text.T(status == OrderStatus.OutForDelivery ? "out for delivery" : status.ToLowerInvariant());

        // Gets the user's cart from the database. Include(...) also loads each line's Product
        // (otherwise c.Product would be null). The query only runs at ToListAsync().
        private Task<List<CartItem>> LoadCart(int userId) =>
            _db.CartItems.Include(c => c.Product).Where(c => c.UserId == userId).OrderBy(c => c.Id).ToListAsync();

        // A message for every cart line that can't be bought: hidden product, sold out, or not enough left.
        // Select turns each matching cart line into a text message.
        private static List<string> StockProblems(IEnumerable<CartItem> cart) =>
            cart.Where(c => !c.Product.IsActive || c.Product.Stock < c.Quantity)
                .Select(c => !c.Product.IsActive || c.Product.Stock == 0
                    ? Text.F("{0} is out of stock.", c.Product.Name)
                    : Text.F("Only {0} of {1} left.", c.Product.Stock, c.Product.Name))
                .ToList();

        /// <summary>
        /// Works out what the order would cost right now, without placing it.
        /// </summary>
        /// <param name="addressId">The chosen delivery address, or null if none is chosen yet (then there is no delivery fee).</param>
        public async Task<CheckoutQuote> Quote(int userId, int? addressId)
        {
            var cart = await LoadCart(userId);
            var now = Now;
            DeliveryZone zone = null;
            if (addressId != null)
            {
                // "a.UserId == userId" makes sure customers can only use their OWN addresses.
                // "?? throw ..." throws an error if nothing was found (the result was null).
                var address = await _db.Addresses.Include(a => a.DeliveryZone)
                    .FirstOrDefaultAsync(a => a.Id == addressId && a.UserId == userId)
                    ?? throw ShopException.NotFound("Address");
                zone = address.DeliveryZone;
            }

            var campaign = CampaignRules.BestActive(await _db.Campaigns.ToListAsync(), now);
            var totals = PricingRules.Calculate(cart.Select(c => new OrderLine(c.Product.Price, c.Quantity)), zone, campaign);
            var quote = new CheckoutQuote
            {
                Subtotal = totals.Subtotal,
                Discount = totals.Discount,
                Campaign = campaign,
                DeliveryFee = totals.DeliveryFee,
                Total = totals.Total,
                Zone = zone,
                MeetsMinimum = zone == null || PricingRules.MeetsMinimum(totals.Subtotal, zone),
                Problems = StockProblems(cart),
                TimeSlots = TimeSlots.Available(now),
            };
            if (cart.Count == 0)
            {
                quote.Problems.Add(Text.T("Your cart is empty."));
            }
            if (!quote.MeetsMinimum)
            {
                quote.Problems.Add(MinimumMessage(zone));
            }
            return quote;
        }

        /// <summary>
        /// Turns the customer's cart into an order. Checks every rule first (age, address, time, stock, minimum)
        /// and throws a <see cref="ShopException"/> if one is broken. On success the stock goes down and the cart is emptied.
        /// </summary>
        public async Task<Order> PlaceOrder(int userId, CheckoutRequest request, int minimumAge)
        {
            // Rule 1: the customer ticked "I am of legal age and will show ID".
            if (!request.ConfirmAge)
            {
                throw new ShopException(Text.T("Please confirm that you are of legal age and will show ID on delivery."));
            }

            // Rule 2: the customer really is old enough (from the date of birth they registered with).
            var now = Now;
            var user = await _db.Users.FindAsync(userId) ?? throw ShopException.NotFound("User");
            if (!AgeRules.IsOldEnough(user.DateOfBirth, DateOnly.FromDateTime(now), minimumAge))
            {
                throw new ShopException(Text.F("You must be at least {0} years old to order.", minimumAge), StatusCodes.Status403Forbidden);
            }

            // Rule 3: the address exists and belongs to this customer.
            var address = await _db.Addresses.Include(a => a.DeliveryZone)
                .FirstOrDefaultAsync(a => a.Id == request.AddressId && a.UserId == userId)
                ?? throw ShopException.NotFound("Address");

            // Rule 4: the delivery time is one of the windows still on offer.
            if (!TimeSlots.IsValid(request.RequestedDeliveryTime, now))
            {
                throw new ShopException(Text.T("That delivery time isn't available any more. Please pick another."));
            }

            // Rule 5: the cart is not empty and everything in it is in stock.
            var cart = await LoadCart(userId);
            if (cart.Count == 0)
            {
                throw new ShopException(Text.T("Your cart is empty."));
            }
            var problems = StockProblems(cart);
            if (problems.Count > 0)
            {
                // 409 Conflict = the request clashes with the current state (here: the stock).
                throw new ShopException(string.Join(" ", problems), StatusCodes.Status409Conflict);
            }

            // Rule 6: the order reaches the delivery zone's minimum amount.
            var zone = address.DeliveryZone;
            var campaign = CampaignRules.BestActive(await _db.Campaigns.ToListAsync(), now);
            var totals = PricingRules.Calculate(cart.Select(c => new OrderLine(c.Product.Price, c.Quantity)), zone, campaign);
            if (!PricingRules.MeetsMinimum(totals.Subtotal, zone))
            {
                throw new ShopException(MinimumMessage(zone));
            }

            // All rules passed: build the order.
            var order = new Order
            {
                UserId = userId,
                AddressId = address.Id,
                // "campaign?.Id" gives null when there is no campaign.
                CampaignId = campaign?.Id,
                OrderDate = now,
                RequestedDeliveryTime = request.RequestedDeliveryTime,
                Status = OrderStatus.Placed,
                Subtotal = totals.Subtotal,
                DeliveryFee = totals.DeliveryFee,
                Total = totals.Total,
                // Prices come from the product table at checkout, never from the client.
                Items = cart.Select(c => new OrderItem { ProductId = c.ProductId, Quantity = c.Quantity, UnitPrice = c.Product.Price }).ToList(),
            };

            // Take the bought bottles out of stock, save the order and empty the cart.
            foreach (var item in cart)
            {
                item.Product.Stock -= item.Quantity;
            }
            _db.Orders.Add(order);
            _db.CartItems.RemoveRange(cart);

            // All the changes above are saved together in one go: either everything is saved or nothing is.
            try
            {
                await _db.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                // Someone else bought the same product in the meantime (Stock is a concurrency token).
                throw new ShopException(Text.T("Stock changed while you were checking out. Please review your cart and try again."), StatusCodes.Status409Conflict);
            }

            return order;
        }

        // Loads an order with its lines, their products and its delivery (or throws "Order not found.").
        // ThenInclude loads something linked to what was just included (each line's Product).
        private async Task<Order> LoadOrder(int orderId) =>
            await _db.Orders.Include(o => o.Items).ThenInclude(i => i.Product)
                .Include(o => o.Delivery)
                .FirstOrDefaultAsync(o => o.Id == orderId)
            ?? throw ShopException.NotFound("Order");

        // Puts an order's bottles back into stock (used when an order is cancelled).
        private static void Restock(Order order)
        {
            foreach (var item in order.Items)
            {
                item.Product.Stock += item.Quantity;
            }
        }

        /// <summary>Customers can cancel their own order until the shop starts preparing it.</summary>
        public async Task Cancel(int userId, int orderId)
        {
            var order = await LoadOrder(orderId);
            // Someone else's order: answer "not found" so we don't reveal that the order exists.
            if (order.UserId != userId)
            {
                throw ShopException.NotFound("Order");
            }
            if (order.Status != OrderStatus.Placed)
            {
                throw new ShopException(Text.T("The shop has already started on this order, so it can't be cancelled here."), StatusCodes.Status409Conflict);
            }
            order.Status = OrderStatus.Cancelled;
            Restock(order);
            await _db.SaveChangesAsync();
        }

        /// <summary>Puts an earlier order's drinks back in the cart. Unavailable ones are skipped.</summary>
        /// <returns>
        /// A "tuple": two values returned together. Added = how many products were put in the cart,
        /// Skipped = the names of the products that could not be added.
        /// </returns>
        public async Task<(int Added, List<string> Skipped)> Reorder(int userId, int orderId)
        {
            var order = await LoadOrder(orderId);
            if (order.UserId != userId)
            {
                throw ShopException.NotFound("Order");
            }

            var cart = await LoadCart(userId);
            var added = 0;
            var skipped = new List<string>();
            foreach (var item in order.Items)
            {
                var product = item.Product;
                // Is this product already in the cart? (null if not)
                var existing = cart.FirstOrDefault(c => c.ProductId == product.Id);
                // What is already in the cart plus what was in the old order, but at most 100.
                var wanted = Math.Min((existing?.Quantity ?? 0) + item.Quantity, 100);
                if (!product.IsActive || product.Stock == 0)
                {
                    skipped.Add(product.Name);
                    continue; // go on with the next item
                }
                // Never more than there is in stock.
                wanted = Math.Min(wanted, product.Stock);
                if (existing == null)
                {
                    _db.CartItems.Add(new CartItem { UserId = userId, ProductId = product.Id, Quantity = wanted, Price = product.Price });
                }
                else
                {
                    existing.Quantity = wanted;
                    existing.Price = product.Price;
                }
                added++;
            }
            await _db.SaveChangesAsync();
            return (added, skipped);
        }

        /// <summary>Shop staff start packing an order: Placed → Preparing.</summary>
        public async Task Prepare(int orderId)
        {
            var order = await LoadOrder(orderId);
            if (order.Status != OrderStatus.Placed)
            {
                throw new ShopException(Text.F("Only placed orders can be prepared (this one is {0}).", StatusName(order.Status)), StatusCodes.Status409Conflict);
            }
            order.Status = OrderStatus.Preparing;
            await _db.SaveChangesAsync();
        }

        /// <summary>Shop staff give a prepared order to a driver (or switch to another driver before pick-up).</summary>
        public async Task<Delivery> AssignDriver(int orderId, int driverId)
        {
            var order = await LoadOrder(orderId);
            if (order.Status != OrderStatus.Preparing)
            {
                throw new ShopException(Text.T("Prepare the order before handing it to a driver."), StatusCodes.Status409Conflict);
            }
            // The chosen user must exist and be a driver.
            var driver = await _db.Users.FindAsync(driverId);
            if (driver == null || driver.Role != Roles.Driver)
            {
                throw new ShopException(Text.T("Pick a user with the Driver role."));
            }

            if (order.Delivery == null)
            {
                // First time: create the delivery.
                order.Delivery = new Delivery { OrderId = order.Id, DriverId = driverId, Status = DeliveryStatus.Assigned };
            }
            else if (order.Delivery.Status == DeliveryStatus.Assigned)
            {
                order.Delivery.DriverId = driverId; // hand it to another driver before pick-up
            }
            else
            {
                throw new ShopException(Text.T("The driver has already picked this order up."), StatusCodes.Status409Conflict);
            }
            await _db.SaveChangesAsync();
            return order.Delivery;
        }

        // Loads a delivery with its order and products, but only if it belongs to this driver.
        private async Task<Delivery> LoadDriversDelivery(int driverId, int deliveryId)
        {
            var delivery = await _db.Deliveries.Include(d => d.Order).ThenInclude(o => o.Items).ThenInclude(i => i.Product)
                .FirstOrDefaultAsync(d => d.Id == deliveryId);
            if (delivery == null || delivery.DriverId != driverId)
            {
                throw ShopException.NotFound("Delivery");
            }
            return delivery;
        }

        /// <summary>The driver collects the order from the shop: the order is now out for delivery.</summary>
        public async Task PickUp(int driverId, int deliveryId)
        {
            var delivery = await LoadDriversDelivery(driverId, deliveryId);
            if (delivery.Status != DeliveryStatus.Assigned)
            {
                throw new ShopException(Text.T("This delivery has already been picked up."), StatusCodes.Status409Conflict);
            }
            delivery.Status = DeliveryStatus.PickedUp;
            delivery.PickedUpAt = Now;
            delivery.Order.Status = OrderStatus.OutForDelivery;
            await _db.SaveChangesAsync();
        }

        /// <summary>Handing over alcohol requires a checked ID. Without one the driver must refuse.</summary>
        public async Task Deliver(int driverId, int deliveryId, bool idChecked)
        {
            var delivery = await LoadDriversDelivery(driverId, deliveryId);
            if (delivery.Status != DeliveryStatus.PickedUp)
            {
                throw new ShopException(Text.T("Pick the order up before marking it delivered."), StatusCodes.Status409Conflict);
            }
            if (!idChecked)
            {
                throw new ShopException(Text.T("Check the customer's ID before handing over the order. If you can't, refuse the delivery."));
            }
            delivery.IdChecked = true;
            delivery.Status = DeliveryStatus.Delivered;
            delivery.DeliveredAt = Now;
            delivery.Order.Status = OrderStatus.Delivered;
            await _db.SaveChangesAsync();
        }

        /// <summary>Under-age, no ID or visibly drunk: the order goes back to the shop and is cancelled.</summary>
        public async Task Refuse(int driverId, int deliveryId, string reason)
        {
            var delivery = await LoadDriversDelivery(driverId, deliveryId);
            // "is A or B" checks if the value equals either A or B.
            if (delivery.Status is DeliveryStatus.Delivered or DeliveryStatus.Refused)
            {
                throw new ShopException(Text.T("This delivery is already finished."), StatusCodes.Status409Conflict);
            }
            delivery.Status = DeliveryStatus.Refused;
            delivery.Notes = reason.Trim();
            delivery.IdChecked = false;
            delivery.Order.Status = OrderStatus.Cancelled;
            // The bottles come back to the shop, so they can be sold again.
            Restock(delivery.Order);
            await _db.SaveChangesAsync();
        }

        /// <summary>Admin override. Cancelling an order that hasn't been delivered puts its stock back.</summary>
        public async Task SetStatus(int orderId, string status)
        {
            var order = await LoadOrder(orderId);
            // Nothing to change.
            if (order.Status == status)
            {
                return;
            }
            if (order.Status == OrderStatus.Cancelled)
            {
                throw new ShopException(Text.T("A cancelled order can't be reopened; its stock has been returned."), StatusCodes.Status409Conflict);
            }
            if (status == OrderStatus.Cancelled && order.Status != OrderStatus.Delivered)
            {
                Restock(order);
            }
            order.Status = status;
            await _db.SaveChangesAsync();
        }
    }
}
