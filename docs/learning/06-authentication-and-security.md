# 6. Authentication and security

## What it is

- **Authentication:** *who are you?* (signing in).
- **Authorization:** *what may you do?* (roles: Customer, Distributor, Driver, Admin).
- **Hardening:** everything else that makes attacks harder: password hashing, HTTPS, rate limiting, security
  headers, spam checks, secrets kept out of the repository.

## Why we used it (the way we did)

- **Cookie authentication** fits a website where the API and the pages come from the same origin: the browser
  sends the cookie by itself, and an `HttpOnly` cookie can't be read by JavaScript, so a script injected into the
  page can't steal it.
- **`PasswordHasher` without ASP.NET Identity:** Identity brings many tables and pages (email confirmation, 2FA,
  lockout) we didn't need. `PasswordHasher<User>` is the same secure hashing (PBKDF2 with a salt) on its own.
- **Role-based `[Authorize]`** keeps access rules on the server, next to the endpoints.

Alternatives: **JWT** bearer tokens (common for mobile apps and APIs on another domain; the client must store the
token itself), **ASP.NET Core Identity** (full user system), or an external provider (Google/Microsoft sign-in,
Auth0, Entra ID).

## How we use it

### Passwords

Only a hash is stored ([`UserService.cs`](../../server/Services/UserService.cs#L55-L57)):

```csharp
// Never store the password itself, only a "hash": a scrambled version that cannot be turned back.
user.PasswordHash = _passwordHasher.HashPassword(user, request.Password);
```

and `PasswordHash` has `[JsonIgnore]` in [`Entities.cs`](../../server/Models/Entities.cs#L29-L31), so it is never
sent to the browser. Checking a login ([`UserService.cs`](../../server/Services/UserService.cs#L65-L90)):

```csharp
var user = await _context.Users.FirstOrDefaultAsync(u => u.Username == username);
if (user == null)
{
    // Hash anyway so a wrong username takes as long as a wrong password.
    _passwordHasher.HashPassword(new User(), password);
    return null;
}

var result = _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, password);
if (result == PasswordVerificationResult.Failed)
{
    return null;
}
```

The controller then answers the *same* message for a wrong username and a wrong password, so an attacker can't
tell which one was wrong.

### Signing in: claims and a cookie

[`AccountController.cs`](../../server/Controllers/AccountController.cs#L180-L197):

```csharp
private Task SignIn(User user)
{
    // "Claims" are facts about the user that are stored (encrypted) in the cookie.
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
```

### The cookie

[`Startup.cs`](../../server/Startup.cs#L104-L132):

```csharp
services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = "bacchus.auth";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = Microsoft.AspNetCore.Http.SameSiteMode.Lax;
        options.Cookie.SecurePolicy = Environment.IsDevelopment()
            ? CookieSecurePolicy.SameAsRequest
            : CookieSecurePolicy.Always;
        options.ExpireTimeSpan = TimeSpan.FromDays(7);
        options.SlidingExpiration = true;
        // This is an API: answer with status codes instead of redirecting to a login page.
        options.Events.OnRedirectToLogin = context =>
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
        };
        options.Events.OnRedirectToAccessDenied = context =>
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        };
    });
```

### Authorization: roles

The role names are constants ([`Rules.cs`](../../server/Services/Rules.cs#L11-L23)):

```csharp
public static class Roles
{
    public const string Customer = "Customer";
    public const string Distributor = "Distributor";
    public const string Driver = "Driver";
    public const string Admin = "Admin";

    // A comma-separated list means "any of these roles": "Admin,Distributor".
    public const string Staff = Admin + "," + Distributor;
}
```

and are used on whole controllers or single methods:

| Where | Attribute | Who gets in |
|---|---|---|
| `CartController`, `AddressesController`, `OrdersController` | `[Authorize]` | Any signed-in user |
| `StaffController`; create/edit products and stock | `[Authorize(Roles = Roles.Staff)]` | Admin or Distributor |
| `DriverController` | `[Authorize(Roles = Roles.Driver)]` | Drivers |
| `AdminController`; campaigns, zones, deleting products, **`SetFeatured`** | `[Authorize(Roles = Roles.Admin)]` | Admins |

The test `Only_admins_may_change_the_favourites` reads the attribute on `SetFeatured` to make sure it stays there.

### Account status

Every `User` has an `IsActive` value ([`Entities.cs`](../../server/Models/Entities.cs)). EF Core migrations add the
database column with a default of `true`, and a follow-up migration reactivates existing rows. The separate
`IsActive` status is therefore a displayed account state managed by admins; it does not replace role-based
authorization or password validation.

Only an admin can change it through `PUT /api/admin/users/{id}/status`. The endpoint prevents an admin from
deactivating their own account. The React auth provider reads `isActive` when restoring a session or signing in and
shows an “Account inactive” notice when needed. The admin user list also calculates `IsUnderage` from the user's date
of birth and counts completed/refused deliveries to help staff review an account.

**Only your own data.** `User.GetUserId()` reads the id claim
([`Rules.cs`](../../server/Services/Rules.cs#L34-L35)), and every customer query filters on it:

```csharp
public static int GetUserId(this ClaimsPrincipal principal) =>
    int.Parse(principal.FindFirstValue(ClaimTypes.NameIdentifier));
```

```csharp
// CartController: only this user's cart lines. Every method starts from this.
private IQueryable<CartItem> MyItems => _context.CartItems.Where(c => c.UserId == CurrentUserId);
```

The test `Someone_elses_address_is_not_found` checks it.

**The client side** (topic 7): `auth.tsx` asks `GET /api/account/me` when the page loads; `Guards.tsx` hides pages
from the wrong role. That's only for a nice user experience: the server check is the real one.

### Rate limiting

[`Startup.cs`](../../server/Startup.cs#L145-L162):

```csharp
// "forms": at most 10 requests per minute from the same IP address (used on login, register, etc.).
options.AddPolicy("forms", context => RateLimitPartition.GetFixedWindowLimiter(
    context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
    _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1) }));
```

used with `[EnableRateLimiting("forms")]` on register, login, profile, addresses and checkout. Too many requests get
**429** with a JSON message. Page-view counting has its own, looser `"analytics"` policy (120 per minute).

### Spam checks

Every public form has a hidden **honeypot** field and the time the form was shown
([`Rules.cs`](../../server/Services/Rules.cs#L211-L228)):

```csharp
public static bool LooksLikeSpam(SpamCheckedRequest request, DateTimeOffset now)
{
    // The hidden "Website" field (the honeypot) should always be empty for real people.
    if (!string.IsNullOrEmpty(request.Website)) return true;
    // No start time at all: the form was not sent from our page.
    if (request.FormStartedAt <= 0) return true;
    var elapsed = now - DateTimeOffset.FromUnixTimeMilliseconds(request.FormStartedAt);
    // Too fast for a person, or a timestamp from the future / more than a day old.
    return elapsed < MinimumFillTime || elapsed > TimeSpan.FromDays(1);
}
```

The React side is `useSpamFields()` in [`ui.tsx`](../../client/src/components/ui.tsx#L35-L52).

### Security headers

[`SecurityHeadersMiddleware`](../../server/Services/WebInfrastructure.cs#L47-L81) adds these to every answer:

```csharp
private const string ContentSecurityPolicy =
    "default-src 'self'; script-src 'self'; style-src 'self' 'unsafe-inline'; img-src 'self' data:; " +
    "font-src 'self'; connect-src 'self'; frame-ancestors 'none'; base-uri 'self'; form-action 'self'; object-src 'none'";
...
headers["Content-Security-Policy"] = ContentSecurityPolicy;
headers["X-Content-Type-Options"] = "nosniff";
headers["X-Frame-Options"] = "DENY";
headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
headers["Permissions-Policy"] = "camera=(), microphone=(), geolocation=(), payment=()";
headers["Cross-Origin-Opener-Policy"] = "same-origin";
```

`script-src 'self'` forbids inline scripts. That only works because the React build puts all its code in files:
`INLINE_RUNTIME_CHUNK=false` in [`client/.env`](../../client/.env).

### Summary

| What | Where | Protects against |
|---|---|---|
| Password hashing (PBKDF2 + salt), same answer for wrong name or password | `UserService`, `AccountController` | Stolen database, guessing usernames |
| `HttpOnly`, `SameSite=Lax`, `Secure` cookie | `Startup.cs` | Stolen cookies, cross-site requests |
| `[Authorize]` with roles, queries filtered on `GetUserId()` | Controllers | Seeing or changing other people's data |
| Rate limiting | `Startup.cs`, `[EnableRateLimiting]` | Password guessing, spam |
| Honeypot + minimum fill time | `SpamGuard`, `useSpamFields` | Bots filling forms |
| Security headers (CSP and others) | `SecurityHeadersMiddleware` | Injected scripts, clickjacking, leaking URLs |
| HTTPS redirect + HSTS (outside Development) | `Startup.Configure` | Eavesdropping |
| Parameters in SQL | EF Core, everywhere | SQL injection |
| Prices and age checked on the server | `OrderService` | A changed client |
| Connection string in user secrets / environment variables | `appsettings.json` is empty | Database password leaking via Git |
