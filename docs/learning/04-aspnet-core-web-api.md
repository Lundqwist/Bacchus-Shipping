# 4. ASP.NET Core Web API

## What it is

**ASP.NET Core** is .NET's web framework. A **Web API** answers HTTP requests with data (JSON) instead of HTML
pages. The pieces:

- **Host and startup:** `Program.cs` starts the server; `Startup.cs` registers services and builds the pipeline.
- **Dependency injection (DI):** classes ask for what they need in their constructor, and the framework provides it.
- **Middleware pipeline:** steps every request passes through, in order.
- **Controllers:** classes whose methods answer specific URLs.
- **Model binding and validation:** JSON in the request becomes a C# object, checked against attributes.

## Why we used it

- Fast, free, cross-platform, and the backend half of the course.
- **Everything is built in:** DI, authentication, rate limiting, compression, HTTPS, configuration.
- **Attribute routing** puts the URL right next to the code that answers it.

Alternatives: **Minimal APIs** (`app.MapGet(...)` without controllers; we use one for `GET /api`), MVC with Razor
views (server-rendered HTML), or Node.js/Express.

## How we use it

**Start-up** ([`Program.cs`](../../server/Program.cs)): build the host, migrate the database and add demo accounts
in Development, then run.

**Services** ([`Startup.cs`](../../server/Startup.cs) → `ConfigureServices`):

```csharp
services.AddDbContext<ApplicationDbContext>(...);                    // scoped: one per request
services.AddSingleton<IPasswordHasher<User>, PasswordHasher<User>>(); // one for the whole app
services.AddScoped<UserService>();
services.AddScoped<OrderService>();
services.AddSingleton(TimeProvider.System);                          // the clock (tests use a fake one)
services.Configure<ShopOptions>(Configuration.GetSection("Shop"));   // appsettings "Shop" → a C# object
```

**The pipeline** (`Configure`), in order. Order matters: authentication must come before authorization, and
compression before the files it compresses.

```
LanguageMiddleware → error handling (+ HSTS, HTTPS redirect outside Development) → ResponseCompression
→ SecurityHeaders → StaticFiles → Routing → CORS → RateLimiter → Authentication → Authorization → Endpoints
```

**Controllers** ([`server/Controllers`](../../server/Controllers)), grouped by who uses them:
`AccountController`, `CatalogControllers.cs` (categories, products, campaigns, zones), `CustomerControllers.cs`
(cart, addresses, orders), `StaffControllers.cs` (staff, driver, admin, analytics, SEO). A typical class:

```csharp
[Authorize]                     // signed-in users only
[Route("api/[controller]")]     // CartController → /api/cart
[ApiController]                 // automatic 400 answers when validation fails
public class CartController : ControllerBase
{
    public CartController(ApplicationDbContext db, ...) { ... }  // DI

    [HttpPost]                   // POST /api/cart
    public async Task<ActionResult<CartItem>> AddToCart(AddToCartRequest request) { ... }
}
```

**Request classes** ([`Requests.cs`](../../server/Models/Requests.cs)) describe what the client may send, with
validation attributes such as `[Required, StringLength(50)]` and `[Range(1, 100)]`. Using separate request classes
instead of the entities stops a client from setting fields it shouldn't (like `Role` or `Price`).

**Errors:** services throw `ShopException` for expected problems ("out of stock"); `ShopExceptionFilter`
([`WebInfrastructure.cs`](../../server/Services/WebInfrastructure.cs)) turns it into a JSON answer with the right
status code. Unexpected errors become a short 500 message in production, never a stack trace.

**Status codes we use:** 200 OK, 201 Created, 204 No Content, 400 validation, 401 not signed in, 403 wrong role,
404 not found, 409 conflict, 429 too many requests.

**Configuration:** `appsettings.json`, then `appsettings.Development.json`, then environment variables: later ones win.
