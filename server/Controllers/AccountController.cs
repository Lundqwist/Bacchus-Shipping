using System.Security.Claims;
using BacchusShipping.Models;
using BacchusShipping.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;

namespace BacchusShipping.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AccountController : ControllerBase
    {
        private const string SpamMessage = "Your form couldn't be sent. Please wait a moment and try again.";

        private readonly UserService _users;
        private readonly IWebHostEnvironment _env;
        private readonly ShopOptions _shop;
        private readonly TimeProvider _clock;

        public AccountController(UserService users, IWebHostEnvironment env, IOptions<ShopOptions> shop, TimeProvider clock)
        {
            _users = users;
            _env = env;
            _shop = shop.Value;
            _clock = clock;
        }

        /// <summary>Demo logins shown on the login page. Only available in Development.</summary>
        [HttpGet("demo-accounts")]
        public ActionResult<IEnumerable<DemoAccount>> GetDemoAccounts()
        {
            if (!_env.IsDevelopment())
            {
                return NotFound();
            }

            return Ok(DemoAccounts.All.Select(a => new DemoAccount
            {
                Username = a.Username,
                Password = a.Password,
                Role = a.Role,
                Description = Text.T(a.Description),
            }));
        }

        /// <summary>Public shop settings the client needs (no secrets).</summary>
        [HttpGet("settings")]
        public IActionResult Settings() => Ok(new { minimumAge = _shop.MinimumAge });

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

            var today = DateOnly.FromDateTime(_clock.GetLocalNow().DateTime);
            var ageError = AgeRules.Validate(request.DateOfBirth!.Value, today, _shop.MinimumAge);
            if (ageError != null)
            {
                return BadRequest(new { message = ageError });
            }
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

        [EnableRateLimiting("forms")]
        [HttpPost("login")]
        public async Task<ActionResult<UserInfo>> Login(LoginRequest request)
        {
            if (!string.IsNullOrEmpty(request.Website))
            {
                return BadRequest(new { message = Text.T(SpamMessage) });
            }

            var user = await _users.ValidateCredentials(request.Username.Trim(), request.Password);
            if (user == null)
            {
                return Unauthorized(new { message = Text.T("Wrong username or password.") });
            }

            await SignIn(user);
            return UserInfo.From(user);
        }

        [HttpPost("logout")]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return NoContent();
        }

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

        private Task SignIn(User user)
        {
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
                new AuthenticationProperties { IsPersistent = true });
        }
    }
}
