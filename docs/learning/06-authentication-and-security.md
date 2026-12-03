# 6. Authentication and security

## What it is

- **Authentication:** *who are you?* (signing in).
- **Authorization:** *what may you do?* (roles: Customer, Distributor, Driver, Admin).
- **Hardening:** everything else that makes attacks harder: password hashing, HTTPS, rate limiting, security
  headers, spam checks.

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

**Sign-in** ([`AccountController.cs`](../../server/Controllers/AccountController.cs)): check the password with the
hasher, then create **claims** and a cookie:

```csharp
new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
new Claim(ClaimTypes.Name, user.Username),
new Claim(ClaimTypes.Role, user.Role),
...
return HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity), ...);
```

**The cookie** ([`Startup.cs`](../../server/Startup.cs)): name `bacchus.auth`, `HttpOnly`, `SameSite=Lax`,
`Secure` outside Development, 7 days sliding. Instead of redirecting to a login page (that's for websites),
it answers **401** (not signed in) or **403** (wrong role), which React handles.

**Authorization:** `[Authorize]` on a controller or method, with roles:
`[Authorize(Roles = Roles.Staff)]` on `StaffController` (Admin or Distributor), `Roles.Driver` on
`DriverController`, `Roles.Admin` on `AdminController`. `User.GetUserId()` (in `Rules.cs`) reads the id claim, so
a customer only ever sees *their own* cart and orders (test: `Someone_elses_address_is_not_found`).

**The client side** (topic 7): `auth.tsx` asks `GET /api/account/me` when the page loads; `Guards.tsx` hides pages
from the wrong role. That's only for a nice user experience: the server check is the real one.

**Other protection:**

| What | Where | Protects against |
|---|---|---|
| Rate limiting: 10 form posts/min per IP (`"forms"` policy) | `Startup.cs`, `[EnableRateLimiting("forms")]` | Password guessing, spam |
| Honeypot field + minimum fill time | `SpamGuard.LooksLikeSpam` in `Rules.cs` | Bots filling forms |
| Security headers (CSP, `X-Content-Type-Options`, `Referrer-Policy`…) | `SecurityHeadersMiddleware` | Injected scripts, sniffing, leaking URLs |
| HTTPS redirect + HSTS (outside Development) | `Startup.Configure` | Eavesdropping |
| Parameters in SQL (EF Core) | everywhere | SQL injection |
| Prices and age checked on the server | `OrderService` | A changed client |
