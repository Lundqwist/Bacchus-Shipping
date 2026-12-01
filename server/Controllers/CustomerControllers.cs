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
        public static IQueryable<Order> WithDetails(this IQueryable<Order> orders) =>
            orders.Include(o => o.Items).ThenInclude(i => i.Product)
                  .Include(o => o.Address).ThenInclude(a => a.DeliveryZone)
                  .Include(o => o.Campaign)
                  .Include(o => o.Delivery).ThenInclude(d => d.Driver)
                  .Include(o => o.User)
                  .AsSplitQuery();

        public static object From(Order o, bool forStaff) => new
        {
            o.Id,
            o.OrderDate,
            o.RequestedDeliveryTime,
            o.Status,
            o.Subtotal,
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

        private int CurrentUserId => User.GetUserId();

        private IQueryable<CartItem> MyItems => _context.CartItems.Where(c => c.UserId == CurrentUserId);

        [HttpGet]
        public async Task<ActionResult<IEnumerable<CartItem>>> GetCartItems() =>
            await MyItems.Include(c => c.Product).OrderBy(c => c.Id).ToListAsync();

        [HttpPost]
        public async Task<ActionResult<CartItem>> AddToCart(AddToCartRequest request)
        {
            var product = await _context.Products.FindAsync(request.ProductId);
            if (product == null || !product.IsActive)
            {
                return NotFound(new { message = Text.T("Product not found.") });
            }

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
            cartItem.Product = product;
            return Ok(cartItem);
        }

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

        [HttpGet]
        public async Task<ActionResult<IEnumerable<Address>>> GetAddresses() =>
            await _context.Addresses.Include(a => a.DeliveryZone)
                .Where(a => a.UserId == CurrentUserId).OrderBy(a => a.Id).ToListAsync();

        private async Task<(DeliveryZone Zone, string Error)> ZoneFor(string postalCode)
        {
            var zone = ZoneRules.FindZone(await _context.DeliveryZones.ToListAsync(), postalCode);
            return zone == null ? (null, Text.T("Sorry, we don't deliver to that postal code yet.")) : (zone, null);
        }

        private static string FormatPostalCode(string postalCode)
        {
            var digits = ZoneRules.NormalizePostalCode(postalCode);
            return $"{digits[..3]} {digits[3..]}";
        }

        [EnableRateLimiting("forms")]
        [HttpPost]
        public async Task<ActionResult<Address>> AddAddress(AddressRequest request)
        {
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
        [HttpGet("quote")]
        public async Task<ActionResult<CheckoutQuote>> Quote(int? addressId) =>
            await _orders.Quote(CurrentUserId, addressId);

        [EnableRateLimiting("forms")]
        [HttpPost]
        public async Task<IActionResult> PlaceOrder(CheckoutRequest request)
        {
            if (SpamGuard.LooksLikeSpam(request, _clock.GetUtcNow()))
            {
                return BadRequest(new { message = Text.T("Your order couldn't be sent. Please wait a moment and try again.") });
            }

            var order = await _orders.PlaceOrder(CurrentUserId, request, _shop.MinimumAge);
            var saved = await _context.Orders.WithDetails().FirstAsync(o => o.Id == order.Id);
            return CreatedAtAction(nameof(GetOrder), new { id = order.Id }, OrderView.From(saved, forStaff: false));
        }

        [HttpGet]
        public async Task<IActionResult> GetMyOrders()
        {
            var orders = await _context.Orders.WithDetails()
                .Where(o => o.UserId == CurrentUserId)
                .OrderByDescending(o => o.OrderDate)
                .ToListAsync();
            return Ok(orders.Select(o => OrderView.From(o, forStaff: false)));
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetOrder(int id)
        {
            var order = await _context.Orders.WithDetails().FirstOrDefaultAsync(o => o.Id == id && o.UserId == CurrentUserId);
            return order == null
                ? NotFound(new { message = Text.T("Order not found.") })
                : Ok(OrderView.From(order, forStaff: false));
        }

        [HttpPost("{id:int}/cancel")]
        public async Task<IActionResult> Cancel(int id)
        {
            await _orders.Cancel(CurrentUserId, id);
            return NoContent();
        }

        [HttpPost("{id:int}/reorder")]
        public async Task<IActionResult> Reorder(int id)
        {
            var (added, skipped) = await _orders.Reorder(CurrentUserId, id);
            return Ok(new { added, skipped });
        }
    }
}
