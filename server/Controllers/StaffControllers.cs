using System.Globalization;
using System.Text;
using BacchusShipping.Models;
using BacchusShipping.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace BacchusShipping.Controllers
{
    /// <summary>Shop staff (Distributor) and admins: incoming orders and handing them to drivers.</summary>
    [Authorize(Roles = Roles.Staff)]
    [Route("api/[controller]")]
    [ApiController]
    public class StaffController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly OrderService _orders;

        public StaffController(ApplicationDbContext context, OrderService orders)
        {
            _context = context;
            _orders = orders;
        }

        /// <summary>Orders that still need work (placed, preparing, out for delivery), soonest delivery first.</summary>
        [HttpGet("orders")]
        public async Task<IActionResult> OpenOrders()
        {
            var open = new[] { OrderStatus.Placed, OrderStatus.Preparing, OrderStatus.OutForDelivery };
            var orders = await _context.Orders.WithDetails()
                .Where(o => open.Contains(o.Status))
                .OrderBy(o => o.RequestedDeliveryTime)
                .ToListAsync();
            return Ok(orders.Select(o => OrderView.From(o, forStaff: true)));
        }

        [HttpGet("drivers")]
        public async Task<IActionResult> Drivers() =>
            Ok(await _context.Users.Where(u => u.Role == Roles.Driver)
                .OrderBy(u => u.Username)
                .Select(u => new { u.Id, u.Username })
                .ToListAsync());

        [HttpPost("orders/{id:int}/prepare")]
        public async Task<IActionResult> Prepare(int id)
        {
            await _orders.Prepare(id);
            return NoContent();
        }

        [HttpPost("orders/{id:int}/assign")]
        public async Task<IActionResult> Assign(int id, AssignDriverRequest request)
        {
            await _orders.AssignDriver(id, request.DriverId);
            return NoContent();
        }
    }

    /// <summary>Drivers: their own deliveries.</summary>
    [Authorize(Roles = Roles.Driver)]
    [Route("api/[controller]")]
    [ApiController]
    public class DriverController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly OrderService _orders;

        public DriverController(ApplicationDbContext context, OrderService orders)
        {
            _context = context;
            _orders = orders;
        }

        private int CurrentUserId => User.GetUserId();

        /// <summary>Open deliveries first, then the last 20 finished ones.</summary>
        [HttpGet("deliveries")]
        public async Task<IActionResult> MyDeliveries()
        {
            var orders = await _context.Orders.WithDetails()
                .Where(o => o.Delivery.DriverId == CurrentUserId)
                .OrderBy(o => o.RequestedDeliveryTime)
                .ToListAsync();
            var open = orders.Where(o => o.Delivery.Status is DeliveryStatus.Assigned or DeliveryStatus.PickedUp);
            var done = orders.Except(open).OrderByDescending(o => o.Delivery.DeliveredAt ?? o.RequestedDeliveryTime).Take(20);
            return Ok(new
            {
                open = open.Select(o => OrderView.From(o, forStaff: true)),
                done = done.Select(o => OrderView.From(o, forStaff: true)),
            });
        }

        [HttpPost("deliveries/{id:int}/pickup")]
        public async Task<IActionResult> PickUp(int id)
        {
            await _orders.PickUp(CurrentUserId, id);
            return NoContent();
        }

        [HttpPost("deliveries/{id:int}/deliver")]
        public async Task<IActionResult> Deliver(int id, DeliverRequest request)
        {
            await _orders.Deliver(CurrentUserId, id, request.IdChecked);
            return NoContent();
        }

        [HttpPost("deliveries/{id:int}/refuse")]
        public async Task<IActionResult> Refuse(int id, RefuseRequest request)
        {
            await _orders.Refuse(CurrentUserId, id, request.Reason);
            return NoContent();
        }
    }

    [Authorize(Roles = Roles.Admin)]
    [Route("api/[controller]")]
    [ApiController]
    public class AdminController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly OrderService _orders;
        private readonly TimeProvider _clock;

        public AdminController(ApplicationDbContext context, OrderService orders, TimeProvider clock)
        {
            _context = context;
            _orders = orders;
            _clock = clock;
        }

        [HttpGet("users")]
        public async Task<ActionResult<IEnumerable<UserInfo>>> GetUsers() =>
            (await _context.Users.OrderBy(u => u.Username).ToListAsync()).Select(UserInfo.From).ToList();

        /// <summary>Takes effect at the user's next login.</summary>
        [HttpPut("users/{id:int}/role")]
        public async Task<IActionResult> SetRole(int id, SetRoleRequest request)
        {
            var user = await _context.Users.FindAsync(id);
            if (user == null)
            {
                return NotFound(new { message = Text.T("User not found.") });
            }
            if (user.Id == User.GetUserId() && request.Role != Roles.Admin)
            {
                return BadRequest(new { message = Text.T("You can't remove your own admin role.") });
            }

            user.Role = request.Role;
            await _context.SaveChangesAsync();
            return NoContent();
        }

        [HttpGet("orders")]
        public async Task<IActionResult> GetOrders(string status = null)
        {
            var query = _context.Orders.WithDetails();
            if (!string.IsNullOrEmpty(status))
            {
                query = query.Where(o => o.Status == status);
            }
            var orders = await query.OrderByDescending(o => o.OrderDate).Take(200).ToListAsync();
            return Ok(orders.Select(o => OrderView.From(o, forStaff: true)));
        }

        [HttpPut("orders/{id:int}/status")]
        public async Task<IActionResult> SetOrderStatus(int id, SetOrderStatusRequest request)
        {
            await _orders.SetStatus(id, request.Status);
            return NoContent();
        }

        /// <summary>Page views per path for the last 30 days, plus order numbers.</summary>
        [HttpGet("analytics")]
        public async Task<IActionResult> Analytics()
        {
            var today = DateOnly.FromDateTime(_clock.GetLocalNow().DateTime);
            var from = today.AddDays(-29);
            var views = await _context.PageViews.Where(v => v.Day >= from).ToListAsync();
            var orders = await _context.Orders.Where(o => o.OrderDate >= from.ToDateTime(TimeOnly.MinValue)).ToListAsync();

            return Ok(new
            {
                from,
                to = today,
                totalViews = views.Sum(v => v.Views),
                byDay = Enumerable.Range(0, 30).Select(i => from.AddDays(i)).Select(day => new
                {
                    day,
                    views = views.Where(v => v.Day == day).Sum(v => v.Views),
                    orders = orders.Count(o => DateOnly.FromDateTime(o.OrderDate) == day),
                }),
                topPages = views.GroupBy(v => v.Path)
                    .Select(g => new { path = g.Key, views = g.Sum(v => v.Views) })
                    .OrderByDescending(p => p.views).Take(15),
                orderCount = orders.Count(o => o.Status != OrderStatus.Cancelled),
                revenue = orders.Where(o => o.Status != OrderStatus.Cancelled).Sum(o => o.Total),
            });
        }
    }

    /// <summary>Cookieless page-view counter: no IP addresses, user ids or cookies are stored.</summary>
    [Route("api/[controller]")]
    [ApiController]
    public class AnalyticsController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly TimeProvider _clock;

        public AnalyticsController(ApplicationDbContext context, TimeProvider clock)
        {
            _context = context;
            _clock = clock;
        }

        [EnableRateLimiting("analytics")]
        [HttpPost("pageview")]
        public async Task<IActionResult> PageView(PageViewRequest request)
        {
            // Respect "Do Not Track" / Global Privacy Control even though nothing personal is stored.
            if (Request.Headers["DNT"] == "1" || Request.Headers["Sec-GPC"] == "1")
            {
                return NoContent();
            }

            // Product pages are counted together with their id; anything longer is cut.
            var path = request.Path.Length > 200 ? request.Path[..200] : request.Path;
            var day = DateOnly.FromDateTime(_clock.GetLocalNow().DateTime);
            var row = await _context.PageViews.FirstOrDefaultAsync(v => v.Day == day && v.Path == path);
            if (row == null)
            {
                _context.PageViews.Add(new PageView { Day = day, Path = path, Views = 1 });
            }
            else
            {
                row.Views++;
            }

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                // Two first views of the same page at once: losing one count is fine.
            }
            return NoContent();
        }
    }

    /// <summary>sitemap.xml and robots.txt, built from the live catalogue and the configured site address.</summary>
    [ApiController]
    public class SeoController : ControllerBase
    {
        private static readonly string[] PublicPages =
            { "/", "/shop", "/products", "/campaigns", "/register", "/login", "/privacy", "/terms" };

        private readonly ApplicationDbContext _context;
        private readonly ShopOptions _shop;

        public SeoController(ApplicationDbContext context, IOptions<ShopOptions> shop)
        {
            _context = context;
            _shop = shop.Value;
        }

        private string BaseUrl => _shop.BaseUrl.TrimEnd('/');

        [HttpGet("/sitemap.xml")]
        [ResponseCache(Duration = 3600)]
        public async Task<IActionResult> Sitemap()
        {
            var products = await _context.Products.Where(p => p.IsActive).OrderBy(p => p.Id).Select(p => p.Id).ToListAsync();
            var xml = new StringBuilder();
            xml.AppendLine("<?xml version=\"1.0\" encoding=\"UTF-8\"?>");
            xml.AppendLine("<urlset xmlns=\"http://www.sitemaps.org/schemas/sitemap/0.9\">");
            foreach (var page in PublicPages)
            {
                xml.AppendLine($"  <url><loc>{BaseUrl}{page}</loc></url>");
            }
            foreach (var id in products)
            {
                xml.AppendLine($"  <url><loc>{BaseUrl}/products/{id.ToString(CultureInfo.InvariantCulture)}</loc></url>");
            }
            xml.AppendLine("</urlset>");
            return Content(xml.ToString(), "application/xml", Encoding.UTF8);
        }

        [HttpGet("/robots.txt")]
        [ResponseCache(Duration = 3600)]
        public IActionResult Robots()
        {
            var text = new StringBuilder();
            text.AppendLine("User-agent: *");
            text.AppendLine("Allow: /");
            foreach (var path in new[] { "/api/", "/age-check", "/cart", "/checkout", "/orders", "/profile", "/staff", "/driver", "/admin" })
            {
                text.AppendLine($"Disallow: {path}");
            }
            text.AppendLine();
            text.AppendLine($"Sitemap: {BaseUrl}/sitemap.xml");
            return Content(text.ToString(), "text/plain", Encoding.UTF8);
        }
    }
}
