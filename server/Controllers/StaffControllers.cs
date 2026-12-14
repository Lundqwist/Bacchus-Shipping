// The parts of the API for people who work at the shop (staff, drivers, admins),
// plus page-view counting and the sitemap.xml / robots.txt files for search engines.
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
    // [Authorize(Roles = Roles.Staff)] on the class applies to every method: only Admin or Distributor users get in.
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
        /// <remarks>GET /api/staff/orders</remarks>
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

        /// <summary>Every user with the Driver role (id and name only), for the "hand to driver" list. GET /api/staff/drivers</summary>
        [HttpGet("drivers")]
        public async Task<IActionResult> Drivers() =>
            Ok(await _context.Users.Where(u => u.Role == Roles.Driver)
                .OrderBy(u => u.Username)
                .Select(u => new { u.Id, u.Username })
                .ToListAsync());

        /// <summary>Starts packing an order. POST /api/staff/orders/12/prepare</summary>
        [HttpPost("orders/{id:int}/prepare")]
        public async Task<IActionResult> Prepare(int id)
        {
            await _orders.Prepare(id);
            return NoContent();
        }

        /// <summary>Gives a prepared order to a driver. POST /api/staff/orders/12/assign</summary>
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
        /// <remarks>GET /api/driver/deliveries</remarks>
        [HttpGet("deliveries")]
        public async Task<IActionResult> MyDeliveries()
        {
            // Every order given to this driver.
            var orders = await _context.Orders.WithDetails()
                .Where(o => o.Delivery.DriverId == CurrentUserId)
                .OrderBy(o => o.RequestedDeliveryTime)
                .ToListAsync();
            // Split them in two: still to do, and finished.
            var open = orders.Where(o => o.Delivery.Status is DeliveryStatus.Assigned or DeliveryStatus.PickedUp);
            // Except = every order that is not in "open". Take(20) keeps only the 20 most recent.
            var done = orders.Except(open).OrderByDescending(o => o.Delivery.DeliveredAt ?? o.RequestedDeliveryTime).Take(20);
            return Ok(new
            {
                open = open.Select(o => OrderView.From(o, forStaff: true)),
                done = done.Select(o => OrderView.From(o, forStaff: true)),
            });
        }

        /// <summary>The driver has collected the order. POST /api/driver/deliveries/4/pickup</summary>
        [HttpPost("deliveries/{id:int}/pickup")]
        public async Task<IActionResult> PickUp(int id)
        {
            await _orders.PickUp(CurrentUserId, id);
            return NoContent();
        }

        /// <summary>Handed over after checking ID. POST /api/driver/deliveries/4/deliver</summary>
        [HttpPost("deliveries/{id:int}/deliver")]
        public async Task<IActionResult> Deliver(int id, DeliverRequest request)
        {
            await _orders.Deliver(CurrentUserId, id, request.IdChecked);
            return NoContent();
        }

        /// <summary>Not handed over (no ID, under age, ...). POST /api/driver/deliveries/4/refuse</summary>
        [HttpPost("deliveries/{id:int}/refuse")]
        public async Task<IActionResult> Refuse(int id, RefuseRequest request)
        {
            await _orders.Refuse(CurrentUserId, id, request.Reason);
            return NoContent();
        }
    }

    /// <summary>Admins only: users and their roles, all orders, and visitor statistics.</summary>
    [Authorize(Roles = Roles.Admin)]
    [Route("api/[controller]")]
    [ApiController]
    public class AdminController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly OrderService _orders;
        private readonly TimeProvider _clock;
        private readonly ShopOptions _shop;

        public AdminController(ApplicationDbContext context, OrderService orders, TimeProvider clock, IOptions<ShopOptions> shop)
        {
            _context = context;
            _orders = orders;
            _clock = clock;
            _shop = shop.Value;
        }

        /// <summary>Every user and their account-status indicators, sorted by name. GET /api/admin/users</summary>
        [HttpGet("users")]
        public async Task<ActionResult<IEnumerable<AdminUserInfo>>> GetUsers()
        {
            var users = await _context.Users.OrderBy(u => u.Username).ToListAsync();
            var failedDeliveries = await _context.Deliveries
                .Where(d => d.Status == DeliveryStatus.Refused)
                .GroupBy(d => d.Order.UserId)
                .Select(group => new { UserId = group.Key, Count = group.Count() })
                .ToDictionaryAsync(group => group.UserId, group => group.Count);
            var today = DateOnly.FromDateTime(_clock.GetLocalNow().DateTime);

            return users.Select(user => AdminUserInfo.From(
                user,
                failedDeliveries.GetValueOrDefault(user.Id),
                !AgeRules.IsOldEnough(user.DateOfBirth, today, _shop.MinimumAge))).ToList();
        }

        /// <summary>Takes effect at the user's next login.</summary>
        /// <remarks>PUT /api/admin/users/5/role. The role is stored in the login cookie, which is why it only changes at the next login.</remarks>
        [HttpPut("users/{id:int}/role")]
        public async Task<IActionResult> SetRole(int id, SetRoleRequest request)
        {
            var user = await _context.Users.FindAsync(id);
            if (user == null)
            {
                return NotFound(new { message = Text.T("User not found.") });
            }
            // Stop admins from locking themselves out by accident.
            if (user.Id == User.GetUserId() && request.Role != Roles.Admin)
            {
                return BadRequest(new { message = Text.T("You can't remove your own admin role.") });
            }

            user.Role = request.Role;
            await _context.SaveChangesAsync();
            return NoContent();
        }

        /// <summary>Updates a user's displayed active status without changing their login access.</summary>
        /// <remarks>PUT /api/admin/users/5/status.</remarks>
        [HttpPut("users/{id:int}/status")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> SetUserStatus(int id, SetUserStatusRequest request, CancellationToken cancellationToken)
        {
            var user = await _context.Users.FindAsync(new object[] { id }, cancellationToken);
            if (user == null)
            {
                return NotFound(new { message = Text.T("User not found.") });
            }

            if (user.Id == User.GetUserId() && request.IsActive == false)
            {
                return BadRequest(new { message = Text.T("You can't deactivate your own account.") });
            }

            user.IsActive = request.IsActive.Value;
            await _context.SaveChangesAsync(cancellationToken);
            return NoContent();
        }

        /// <summary>The newest 200 orders, optionally only those with one status. GET /api/admin/orders?status=Placed</summary>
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

        /// <summary>Changes an order's status by hand. PUT /api/admin/orders/12/status</summary>
        [HttpPut("orders/{id:int}/status")]
        public async Task<IActionResult> SetOrderStatus(int id, SetOrderStatusRequest request)
        {
            await _orders.SetStatus(id, request.Status);
            return NoContent();
        }

        /// <summary>Page views per path for the last 30 days, plus order numbers.</summary>
        /// <remarks>GET /api/admin/analytics</remarks>
        [HttpGet("analytics")]
        public async Task<IActionResult> Analytics()
        {
            // The 30 days are today and the 29 days before it.
            var today = DateOnly.FromDateTime(_clock.GetLocalNow().DateTime);
            var from = today.AddDays(-29);
            var views = await _context.PageViews.Where(v => v.Day >= from).ToListAsync();
            var orders = await _context.Orders.Where(o => o.OrderDate >= from.ToDateTime(TimeOnly.MinValue)).ToListAsync();

            return Ok(new
            {
                from,
                to = today,
                totalViews = views.Sum(v => v.Views),
                // One entry per day: Enumerable.Range(0, 30) gives the numbers 0..29, which become the 30 dates.
                byDay = Enumerable.Range(0, 30).Select(i => from.AddDays(i)).Select(day => new
                {
                    day,
                    views = views.Where(v => v.Day == day).Sum(v => v.Views),
                    orders = orders.Count(o => DateOnly.FromDateTime(o.OrderDate) == day),
                }),
                // GroupBy puts the rows with the same Path together, so we can add up each page's views.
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

        /// <summary>Adds one view to today's counter for a page. POST /api/analytics/pageview</summary>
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
            // Is there already a counter row for this page today? Then add one; otherwise start a new row at 1.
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
    /// <remarks>
    /// Search engines (like Google) read these two files:
    /// sitemap.xml lists the pages worth indexing, robots.txt lists the pages they should stay out of.
    /// </remarks>
    [ApiController]
    public class SeoController : ControllerBase
    {
        // Pages anyone can see without logging in.
        private static readonly string[] PublicPages =
            { "/", "/shop", "/products", "/campaigns", "/register", "/login", "/privacy", "/terms" };

        private readonly ApplicationDbContext _context;
        private readonly ShopOptions _shop;

        public SeoController(ApplicationDbContext context, IOptions<ShopOptions> shop)
        {
            _context = context;
            _shop = shop.Value;
        }

        // The site's address without a "/" at the end, so we can add paths like "/shop".
        private string BaseUrl => _shop.BaseUrl.TrimEnd('/');

        /// <summary>The sitemap: every public page and every product page.</summary>
        // A route starting with "/" ignores the controller's own route, so this answers /sitemap.xml directly.
        // [ResponseCache(Duration = 3600)]: browsers and caches may keep the answer for an hour.
        [HttpGet("/sitemap.xml")]
        [ResponseCache(Duration = 3600)]
        public async Task<IActionResult> Sitemap()
        {
            var products = await _context.Products.Where(p => p.IsActive).OrderBy(p => p.Id).Select(p => p.Id).ToListAsync();
            // StringBuilder builds a long text piece by piece, faster than joining many strings with "+".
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

        /// <summary>robots.txt: allow everything except the API and the private pages.</summary>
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
