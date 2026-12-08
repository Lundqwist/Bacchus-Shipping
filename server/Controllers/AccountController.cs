using System.Security.Claims;
using BacchusShipping.Models;
using BacchusShipping.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;

// Controllers receive HTTP requests from the browser and send back answers (usually JSON).
namespace BacchusShipping.Controllers
{
    /// <summary>
    /// Accounts: register, log in, log out, "who am I?" and profile changes.
    /// </summary>
    /// <remarks>
    /// [Route("api/[controller]")] puts every method under /api/account ("[controller]" is the class name without "Controller").
    /// [ApiController] turns on handy API behaviour, such as checking the request's [attributes] automatically
    /// and answering 400 Bad Request when they fail.
    /// ": ControllerBase" gives us helpers like Ok(...), NotFound(), BadRequest(...) and the signed-in User.
    /// </remarks>
    [Route("api/[controller]")]
    [ApiController]
    public class AccountController : ControllerBase
    {
        private const string SpamMessage = "Your form couldn't be sent. Please wait a moment and try again.";

        private readonly UserService _users;
        private readonly IWebHostEnvironment _env;
        private readonly ShopOptions _shop;
        private readonly TimeProvider _clock;

        // Dependency injection gives the controller everything it needs. A new controller is made for each request.
        public AccountController(UserService users, IWebHostEnvironment env, IOptions<ShopOptions> shop, TimeProvider clock)
        {
            _users = users;
            _env = env;
            _shop = shop.Value;
            _clock = clock;
        }

        /// <summary>Demo logins shown on the login page. Only available in Development.</summary>
        // [HttpGet("demo-accounts")] = answers GET requests to /api/account/demo-accounts.
        [HttpGet("demo-accounts")]
        public ActionResult<IEnumerable<DemoAccount>> GetDemoAccounts()
        {
            // On a real server, pretend this address does not exist (unless it is the public demo).
            if (!_env.IsDevelopment() && !_shop.DemoAccounts)
            {
                return NotFound();
            }

            // Make a copy of each demo account with the description translated.
            return Ok(DemoAccounts.All.Select(a => new DemoAccount
            {
                Username = a.Username,
                Password = a.Password,
                Role = a.Role,
                Description = Text.T(a.Description),
            }));
        }

        /// <summary>Public shop settings the client needs (no secrets).</summary>
        // GET /api/account/settings. "new { ... }" creates an anonymous object, sent as { "minimumAge": 20 }.
        [HttpGet("settings")]
        public IActionResult Settings() => Ok(new { minimumAge = _shop.MinimumAge });

        /// <summary>Creates a new customer account and signs the new user in. POST /api/account/register</summary>
        // [EnableRateLimiting("forms")]: at most 10 tries per minute (set up in Startup).
        [EnableRateLimiting("forms")]
        [HttpPost("register")]
        public async Task<ActionResult<UserInfo>> Register(RegisterRequest request)
        {
            if (SpamGuard.LooksLikeSpam(request, _clock.GetUtcNow()))
            {
                return BadRequest(new { message = Text.T(SpamMessage) });
            }
            if (!request.AcceptTerms)
            {
                return BadRequest(new { message = Text.T("Please accept the terms and the privacy policy.") });
            }

            // Check the date of birth: not in the future, believable, and old enough to buy alcohol.
            var today = DateOnly.FromDateTime(_clock.GetLocalNow().DateTime);
            var ageError = AgeRules.Validate(request.DateOfBirth!.Value, today, _shop.MinimumAge);
            if (ageError != null)
            {
                return BadRequest(new { message = ageError });
            }
            // 409 Conflict: the username or email is already in use.
            if (await _users.UsernameExists(request.Username.Trim()))
            {
                return Conflict(new { message = Text.T("That username is already taken.") });
            }
            if (await _users.EmailExists(request.Email.Trim().ToLowerInvariant()))
            {
                return Conflict(new { message = Text.T("There is already an account with that email address.") });
            }

            var user = await _users.RegisterUser(request);
            await SignIn(user);
            return UserInfo.From(user);
        }

        /// <summary>Checks the username and password and signs the user in. POST /api/account/login</summary>
        [EnableRateLimiting("forms")]
        [HttpPost("login")]
        public async Task<ActionResult<UserInfo>> Login(LoginRequest request)
        {
            // The hidden honeypot field was filled in: a bot.
            if (!string.IsNullOrEmpty(request.Website))
            {
                return BadRequest(new { message = Text.T(SpamMessage) });
            }

            var user = await _users.ValidateCredentials(request.Username.Trim(), request.Password);
            if (user == null)
            {
                // The same message for a wrong username and a wrong password, so attackers can't tell which was wrong.
                return Unauthorized(new { message = Text.T("Wrong username or password.") });
            }

            await SignIn(user);
            return UserInfo.From(user);
        }

        /// <summary>Signs the user out by removing the login cookie. POST /api/account/logout</summary>
        [HttpPost("logout")]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            // 204 No Content: it worked, and there is nothing to send back.
            return NoContent();
        }

        /// <summary>The signed-in user's details. GET /api/account/me</summary>
        // [Authorize]: only signed-in users may call this; others get 401.
        [Authorize]
        [HttpGet("me")]
        public async Task<ActionResult<UserInfo>> Me()
        {
            var user = await _users.GetUserById(User.GetUserId());
            if (user == null)
            {
                // Account was deleted while the cookie was still valid.
                await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                return Unauthorized();
            }

            return UserInfo.From(user);
        }

        /// <summary>Changes the signed-in user's email and phone number. PUT /api/account/profile</summary>
        // [FromServices] asks dependency injection for the database just for this one method.
        [Authorize]
        [EnableRateLimiting("forms")]
        [HttpPut("profile")]
        public async Task<ActionResult<UserInfo>> UpdateProfile(UpdateProfileRequest request, [FromServices] ApplicationDbContext db)
        {
            var user = await db.Users.FindAsync(User.GetUserId());
            if (user == null)
            {
                return Unauthorized();
            }

            var email = request.Email.Trim().ToLowerInvariant();
            if (await _users.EmailExists(email, user.Id))
            {
                return Conflict(new { message = Text.T("Another account already uses that email address.") });
            }

            user.Email = email;
            user.Phone = string.IsNullOrWhiteSpace(request.Phone) ? null : request.Phone.Trim();
            await db.SaveChangesAsync();
            return UserInfo.From(user);
        }

        /// <summary>Creates the login cookie for the user.</summary>
        private Task SignIn(User user)
        {
            // "Claims" are facts about the user that are stored (encrypted) in the cookie.
            // Later requests read them back: the id for User.GetUserId(), the role for [Authorize(Roles = ...)].
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Name, user.Username),
                new Claim(ClaimTypes.Role, user.Role),
            };

            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            return HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(identity),
                // IsPersistent: keep the cookie after the browser is closed ("remember me").
                new AuthenticationProperties { IsPersistent = true });
        }
    }
}
