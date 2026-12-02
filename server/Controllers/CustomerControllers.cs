// The parts of the API a signed-in customer uses: their cart, their addresses and their orders.
// Every controller here has [Authorize], so only signed-in users can call it, and every query
// filters on the signed-in user's id, so nobody can see or change another customer's things.
using BacchusShipping.Models;
using BacchusShipping.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace BacchusShipping.Controllers
{
    /// <summary>What the client sees of an order. Staff also see who ordered it.</summary>
    public static class OrderView
    {
        /// <summary>Loads everything an order page needs together with the orders: lines, products, address, campaign, delivery and customer.</summary>
        /// <remarks>
        /// An extension method on a query, used like <c>_context.Orders.WithDetails()</c>.
        /// AsSplitQuery() asks EF Core to use several smaller SQL queries instead of one huge one,
        /// which is faster when so many tables are joined.
        /// </remarks>
        public static IQueryable<Order> WithDetails(this IQueryable<Order> orders) =>
            orders.Include(o => o.Items).ThenInclude(i => i.Product)
                  .Include(o => o.Address).ThenInclude(a => a.DeliveryZone)
                  .Include(o => o.Campaign)
                  .Include(o => o.Delivery).ThenInclude(d => d.Driver)
                  .Include(o => o.User)
                  .AsSplitQuery();

        /// <summary>
        /// Builds the JSON for one order. Picking the fields by hand (an "anonymous object") means we send
        /// exactly what the page needs and nothing private, such as the driver's or customer's other details.
        /// </summary>
        /// <param name="forStaff">True to include the customer's name and phone (only staff should see them).</param>
        public static object From(Order o, bool forStaff) => new
        {
            // Writing just "o.Id" makes a property with the same name ("Id").
            o.Id,
            o.OrderDate,
            o.RequestedDeliveryTime,
            o.Status,
            o.Subtotal,
            // The discount isn't stored; it is what is missing between (subtotal + fee) and the total.
            Discount = o.Subtotal + o.DeliveryFee - o.Total,
            o.DeliveryFee,
            o.Total,
            CampaignName = o.Campaign == null ? null : Text.Pick(o.Campaign.Name, o.Campaign.NameSv),
            Address = new
            {
                o.Address.Street,
                o.Address.PostalCode,
                o.Address.City,
                o.Address.Instructions,
                Zone = o.Address.DeliveryZone == null ? null : Text.Pick(o.Address.DeliveryZone.Name, o.Address.DeliveryZone.NameSv),
            },
            Items = o.Items.OrderBy(i => i.Id).Select(i => new
            {
                i.ProductId,
                i.Product.Name,
                i.Product.ImageUrl,
                i.Quantity,
                i.UnitPrice,
            }),
            Delivery = o.Delivery == null ? null : new
            {
                o.Delivery.Id,
                o.Delivery.Status,
                DriverName = o.Delivery.Driver?.Username,
                o.Delivery.PickedUpAt,
                o.Delivery.DeliveredAt,
                o.Delivery.IdChecked,
                o.Delivery.Notes,
            },
            Customer = forStaff ? new { o.User.Id, o.User.Username, o.User.Phone } : null,
        };
    }

    /// <summary>The signed-in user's own shopping cart.</summary>
    /// <remarks>The cart is kept in the database (not the browser), so it is the same on every device.</remarks>
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class CartController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public CartController(ApplicationDbContext context)
        {
            _context = context;
        }

        // The id of the signed-in user.
        private int CurrentUserId => User.GetUserId();

        // Only this user's cart lines. Every method below starts from this, so it can never touch another user's cart.
        private IQueryable<CartItem> MyItems => _context.CartItems.Where(c => c.UserId == CurrentUserId);

        /// <summary>Everything in the cart. GET /api/cart</summary>
        [HttpGet]
        public async Task<ActionResult<IEnumerable<CartItem>>> GetCartItems() =>
            await MyItems.Include(c => c.Product).OrderBy(c => c.Id).ToListAsync();

        /// <summary>Puts a product in the cart. POST /api/cart</summary>
        [HttpPost]
        public async Task<ActionResult<CartItem>> AddToCart(AddToCartRequest request)
        {
            var product = await _context.Products.FindAsync(request.ProductId);
            if (product == null || !product.IsActive)
            {
                return NotFound(new { message = Text.T("Product not found.") });
            }

            // How many would be in the cart after adding these? Refuse if there aren't that many in stock.
            var cartItem = await MyItems.FirstOrDefaultAsync(c => c.ProductId == request.ProductId);
            var wanted = (cartItem?.Quantity ?? 0) + request.Quantity;
            if (product.Stock < wanted)
            {
                return Conflict(new
                {
                    message = product.Stock == 0
                        ? Text.F("{0} is out of stock.", product.Name)
                        : Text.F("Only {0} of {1} in stock.", product.Stock, product.Name),
                });
            }

            // Adding the same product again increases the quantity instead of adding a new row.
            if (cartItem == null)
            {
                cartItem = new CartItem
                {
                    ProductId = product.Id,
                    UserId = CurrentUserId,
                    Quantity = request.Quantity,
                    Price = product.Price, // price comes from the database, never from the client
                };
                _context.CartItems.Add(cartItem);
            }
            else
            {
                cartItem.Quantity = Math.Min(wanted, 100);
                cartItem.Price = product.Price;
            }

            await _context.SaveChangesAsync();
            // Attach the product so the answer includes its name, picture and so on.
            cartItem.Product = product;
            return Ok(cartItem);
        }

        /// <summary>Changes how many of a cart line the user wants. PUT /api/cart/7</summary>
        [HttpPut("{id:int}")]
        public async Task<IActionResult> UpdateQuantity(int id, UpdateCartItemRequest request)
        {
            var cartItem = await MyItems.Include(c => c.Product).FirstOrDefaultAsync(c => c.Id == id);
            if (cartItem == null)
            {
                return NotFound(new { message = Text.T("That item is no longer in your cart.") });
            }
            if (cartItem.Product.Stock < request.Quantity)
            {
                return Conflict(new { message = Text.F("Only {0} of {1} in stock.", cartItem.Product.Stock, cartItem.Product.Name) });
            }

            cartItem.Quantity = request.Quantity;
            await _context.SaveChangesAsync();
            return NoContent();
        }

        /// <summary>Removes a line from the cart. DELETE /api/cart/7</summary>
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> DeleteCartItem(int id)
        {
            var cartItem = await MyItems.FirstOrDefaultAsync(c => c.Id == id);
            if (cartItem == null)
            {
                return NotFound(new { message = Text.T("That item is no longer in your cart.") });
            }

            _context.CartItems.Remove(cartItem);
            await _context.SaveChangesAsync();
            return NoContent();
        }
    }

    /// <summary>The signed-in user's delivery addresses.</summary>
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class AddressesController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public AddressesController(ApplicationDbContext context)
        {
            _context = context;
        }

        private int CurrentUserId => User.GetUserId();

        /// <summary>The user's saved addresses. GET /api/addresses</summary>
        [HttpGet]
        public async Task<ActionResult<IEnumerable<Address>>> GetAddresses() =>
            await _context.Addresses.Include(a => a.DeliveryZone)
                .Where(a => a.UserId == CurrentUserId).OrderBy(a => a.Id).ToListAsync();

        // Finds the delivery zone for a postal code. Returns two values (a tuple):
        // the zone and no error, or no zone and an error message.
        private async Task<(DeliveryZone Zone, string Error)> ZoneFor(string postalCode)
        {
            var zone = ZoneRules.FindZone(await _context.DeliveryZones.ToListAsync(), postalCode);
            return zone == null ? (null, Text.T("Sorry, we don't deliver to that postal code yet.")) : (zone, null);
        }

        // "11435" → "114 35", the usual way to write Swedish postal codes.
        // digits[..3] = the first three characters, digits[3..] = the rest.
        private static string FormatPostalCode(string postalCode)
        {
            var digits = ZoneRules.NormalizePostalCode(postalCode);
            return $"{digits[..3]} {digits[3..]}";
        }

        /// <summary>Saves a new address (at most 10 per user). POST /api/addresses</summary>
        [EnableRateLimiting("forms")]
        [HttpPost]
        public async Task<ActionResult<Address>> AddAddress(AddressRequest request)
        {
            // "var (zone, error) = ..." unpacks the two values of the tuple into two variables.
            var (zone, error) = await ZoneFor(request.PostalCode);
            if (error != null)
            {
                return BadRequest(new { message = error });
            }
            if (await _context.Addresses.CountAsync(a => a.UserId == CurrentUserId) >= 10)
            {
                return BadRequest(new { message = Text.T("You can save up to 10 addresses.") });
            }

            var address = new Address
            {
                UserId = CurrentUserId,
                DeliveryZoneId = zone.Id,
                Street = request.Street.Trim(),
                PostalCode = FormatPostalCode(request.PostalCode),
                City = request.City.Trim(),
                Instructions = string.IsNullOrWhiteSpace(request.Instructions) ? null : request.Instructions.Trim(),
            };
            _context.Addresses.Add(address);
            await _context.SaveChangesAsync();
            address.DeliveryZone = zone;
            return Ok(address);
        }

        /// <summary>Changes a saved address. PUT /api/addresses/3</summary>
        [EnableRateLimiting("forms")]
        [HttpPut("{id:int}")]
        public async Task<IActionResult> UpdateAddress(int id, AddressRequest request)
        {
            var address = await _context.Addresses.FirstOrDefaultAsync(a => a.Id == id && a.UserId == CurrentUserId);
            if (address == null)
            {
                return NotFound(new { message = Text.T("Address not found.") });
            }
            var (zone, error) = await ZoneFor(request.PostalCode);
            if (error != null)
            {
                return BadRequest(new { message = error });
            }

            address.DeliveryZoneId = zone.Id;
            address.Street = request.Street.Trim();
            address.PostalCode = FormatPostalCode(request.PostalCode);
            address.City = request.City.Trim();
            address.Instructions = string.IsNullOrWhiteSpace(request.Instructions) ? null : request.Instructions.Trim();
            await _context.SaveChangesAsync();
            return NoContent();
        }

        /// <summary>Deletes a saved address, unless an order used it. DELETE /api/addresses/3</summary>
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> DeleteAddress(int id)
        {
            var address = await _context.Addresses.FirstOrDefaultAsync(a => a.Id == id && a.UserId == CurrentUserId);
            if (address == null)
            {
                return NotFound(new { message = Text.T("Address not found.") });
            }
            if (await _context.Orders.AnyAsync(o => o.AddressId == id))
            {
                return Conflict(new { message = Text.T("This address is used by an earlier order, so it is kept for the order history.") });
            }

            _context.Addresses.Remove(address);
            await _context.SaveChangesAsync();
            return NoContent();
        }
    }

    /// <summary>Checkout and the signed-in customer's own orders.</summary>
    /// <remarks>The real work is done by <see cref="OrderService"/>; this controller only handles the HTTP part.</remarks>
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class OrdersController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly OrderService _orders;
        private readonly ShopOptions _shop;
        private readonly TimeProvider _clock;

        public OrdersController(ApplicationDbContext context, OrderService orders, IOptions<ShopOptions> shop, TimeProvider clock)
        {
            _context = context;
            _orders = orders;
            _shop = shop.Value;
            _clock = clock;
        }

        private int CurrentUserId => User.GetUserId();

        /// <summary>Totals, discount, delivery fee, time slots and any problems, before placing the order.</summary>
        /// <remarks>GET /api/orders/quote?addressId=3</remarks>
        [HttpGet("quote")]
        public async Task<ActionResult<CheckoutQuote>> Quote(int? addressId) =>
            await _orders.Quote(CurrentUserId, addressId);

        /// <summary>Places the order (checkout). POST /api/orders</summary>
        [EnableRateLimiting("forms")]
        [HttpPost]
        public async Task<IActionResult> PlaceOrder(CheckoutRequest request)
        {
            if (SpamGuard.LooksLikeSpam(request, _clock.GetUtcNow()))
            {
                return BadRequest(new { message = Text.T("Your order couldn't be sent. Please wait a moment and try again.") });
            }

            // If a rule is broken, PlaceOrder throws a ShopException, which ShopExceptionFilter turns into an error answer.
            var order = await _orders.PlaceOrder(CurrentUserId, request, _shop.MinimumAge);
            // Load the saved order again with all its details, to send back to the browser.
            var saved = await _context.Orders.WithDetails().FirstAsync(o => o.Id == order.Id);
            return CreatedAtAction(nameof(GetOrder), new { id = order.Id }, OrderView.From(saved, forStaff: false));
        }

        /// <summary>The customer's orders, newest first. GET /api/orders</summary>
        [HttpGet]
        public async Task<IActionResult> GetMyOrders()
        {
            var orders = await _context.Orders.WithDetails()
                .Where(o => o.UserId == CurrentUserId)
                .OrderByDescending(o => o.OrderDate)
                .ToListAsync();
            return Ok(orders.Select(o => OrderView.From(o, forStaff: false)));
        }

        /// <summary>One of the customer's orders. GET /api/orders/12</summary>
        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetOrder(int id)
        {
            var order = await _context.Orders.WithDetails().FirstOrDefaultAsync(o => o.Id == id && o.UserId == CurrentUserId);
            return order == null
                ? NotFound(new { message = Text.T("Order not found.") })
                : Ok(OrderView.From(order, forStaff: false));
        }

        /// <summary>Cancels an order that the shop hasn't started on. POST /api/orders/12/cancel</summary>
        [HttpPost("{id:int}/cancel")]
        public async Task<IActionResult> Cancel(int id)
        {
            await _orders.Cancel(CurrentUserId, id);
            return NoContent();
        }

        /// <summary>Puts an old order's drinks back in the cart. POST /api/orders/12/reorder</summary>
        [HttpPost("{id:int}/reorder")]
        public async Task<IActionResult> Reorder(int id)
        {
            var (added, skipped) = await _orders.Reorder(CurrentUserId, id);
            return Ok(new { added, skipped });
        }
    }
}
