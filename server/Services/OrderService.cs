using BacchusShipping.Models;
using Microsoft.EntityFrameworkCore;

namespace BacchusShipping.Services
{
    /// <summary>A rule was broken; the message is safe to show to the user.</summary>
    public class ShopException : Exception
    {
        public ShopException(string message, int statusCode = StatusCodes.Status400BadRequest) : base(message)
        {
            StatusCode = statusCode;
        }

        public int StatusCode { get; }

        public static ShopException NotFound(string what) => new ShopException(Text.T($"{what} not found."), StatusCodes.Status404NotFound);
    }

    public class CheckoutQuote
    {
        public decimal Subtotal { get; set; }
        public decimal Discount { get; set; }
        public Campaign Campaign { get; set; }
        public decimal DeliveryFee { get; set; }
        public decimal Total { get; set; }
        public DeliveryZone Zone { get; set; }
        public bool MeetsMinimum { get; set; }
        public List<string> Problems { get; set; } = new();
        public IReadOnlyList<DateTime> TimeSlots { get; set; }
    }

    /// <summary>Checkout, order status and deliveries: everything that moves stock or an order along.</summary>
    public class OrderService
    {
        private readonly ApplicationDbContext _db;
        private readonly TimeProvider _clock;

        public OrderService(ApplicationDbContext db, TimeProvider clock)
        {
            _db = db;
            _clock = clock;
        }

        /// <summary>The shop's wall-clock time; time slots and campaigns are in local time.</summary>
        public DateTime Now => _clock.GetLocalNow().DateTime;

        private static string MinimumMessage(DeliveryZone zone) =>
            Text.F("The minimum order for {0} is {1:0} kr before discounts.", Text.Pick(zone.Name, zone.NameSv), zone.MinOrderAmount);

        /// <summary>"out for delivery" for OutForDelivery, in the request's language.</summary>
        private static string StatusName(string status) =>
            Text.T(status == OrderStatus.OutForDelivery ? "out for delivery" : status.ToLowerInvariant());

        private Task<List<CartItem>> LoadCart(int userId) =>
            _db.CartItems.Include(c => c.Product).Where(c => c.UserId == userId).OrderBy(c => c.Id).ToListAsync();

        private static List<string> StockProblems(IEnumerable<CartItem> cart) =>
            cart.Where(c => !c.Product.IsActive || c.Product.Stock < c.Quantity)
                .Select(c => !c.Product.IsActive || c.Product.Stock == 0
                    ? Text.F("{0} is out of stock.", c.Product.Name)
                    : Text.F("Only {0} of {1} left.", c.Product.Stock, c.Product.Name))
                .ToList();

        public async Task<CheckoutQuote> Quote(int userId, int? addressId)
        {
            var cart = await LoadCart(userId);
            var now = Now;
            DeliveryZone zone = null;
            if (addressId != null)
            {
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

        public async Task<Order> PlaceOrder(int userId, CheckoutRequest request, int minimumAge)
        {
            if (!request.ConfirmAge)
            {
                throw new ShopException(Text.T("Please confirm that you are of legal age and will show ID on delivery."));
            }

            var now = Now;
            var user = await _db.Users.FindAsync(userId) ?? throw ShopException.NotFound("User");
            if (!AgeRules.IsOldEnough(user.DateOfBirth, DateOnly.FromDateTime(now), minimumAge))
            {
                throw new ShopException(Text.F("You must be at least {0} years old to order.", minimumAge), StatusCodes.Status403Forbidden);
            }

            var address = await _db.Addresses.Include(a => a.DeliveryZone)
                .FirstOrDefaultAsync(a => a.Id == request.AddressId && a.UserId == userId)
                ?? throw ShopException.NotFound("Address");

            if (!TimeSlots.IsValid(request.RequestedDeliveryTime, now))
            {
                throw new ShopException(Text.T("That delivery time isn't available any more. Please pick another."));
            }

            var cart = await LoadCart(userId);
            if (cart.Count == 0)
            {
                throw new ShopException(Text.T("Your cart is empty."));
            }
            var problems = StockProblems(cart);
            if (problems.Count > 0)
            {
                throw new ShopException(string.Join(" ", problems), StatusCodes.Status409Conflict);
            }

            var zone = address.DeliveryZone;
            var campaign = CampaignRules.BestActive(await _db.Campaigns.ToListAsync(), now);
            var totals = PricingRules.Calculate(cart.Select(c => new OrderLine(c.Product.Price, c.Quantity)), zone, campaign);
            if (!PricingRules.MeetsMinimum(totals.Subtotal, zone))
            {
                throw new ShopException(MinimumMessage(zone));
            }

            var order = new Order
            {
                UserId = userId,
                AddressId = address.Id,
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

            foreach (var item in cart)
            {
                item.Product.Stock -= item.Quantity;
            }
            _db.Orders.Add(order);
            _db.CartItems.RemoveRange(cart);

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

        private async Task<Order> LoadOrder(int orderId) =>
            await _db.Orders.Include(o => o.Items).ThenInclude(i => i.Product)
                .Include(o => o.Delivery)
                .FirstOrDefaultAsync(o => o.Id == orderId)
            ?? throw ShopException.NotFound("Order");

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
                var existing = cart.FirstOrDefault(c => c.ProductId == product.Id);
                var wanted = Math.Min((existing?.Quantity ?? 0) + item.Quantity, 100);
                if (!product.IsActive || product.Stock == 0)
                {
                    skipped.Add(product.Name);
                    continue;
                }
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

        public async Task<Delivery> AssignDriver(int orderId, int driverId)
        {
            var order = await LoadOrder(orderId);
            if (order.Status != OrderStatus.Preparing)
            {
                throw new ShopException(Text.T("Prepare the order before handing it to a driver."), StatusCodes.Status409Conflict);
            }
            var driver = await _db.Users.FindAsync(driverId);
            if (driver == null || driver.Role != Roles.Driver)
            {
                throw new ShopException(Text.T("Pick a user with the Driver role."));
            }

            if (order.Delivery == null)
            {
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
            if (delivery.Status is DeliveryStatus.Delivered or DeliveryStatus.Refused)
            {
                throw new ShopException(Text.T("This delivery is already finished."), StatusCodes.Status409Conflict);
            }
            delivery.Status = DeliveryStatus.Refused;
            delivery.Notes = reason.Trim();
            delivery.IdChecked = false;
            delivery.Order.Status = OrderStatus.Cancelled;
            Restock(delivery.Order);
            await _db.SaveChangesAsync();
        }

        /// <summary>Admin override. Cancelling an order that hasn't been delivered puts its stock back.</summary>
        public async Task SetStatus(int orderId, string status)
        {
            var order = await LoadOrder(orderId);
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
