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

### Start-up

[`Program.cs`](../../server/Program.cs#L17-L54) builds the host, migrates the database and adds the demo accounts
in Development, then runs. The rest of the set-up is in the `Startup` class:

```csharp
public static IHostBuilder CreateHostBuilder(string[] args) =>
    Host.CreateDefaultBuilder(args)
        .ConfigureWebHostDefaults(webBuilder =>
        {
            webBuilder.UseStartup<Startup>();
        });
```

`CreateDefaultBuilder` reads `appsettings.json`, `appsettings.{Environment}.json`, user secrets (Development
only) and environment variables, in that order: later ones win.

### Services and dependency injection

[`Startup.ConfigureServices`](../../server/Startup.cs#L42-L173) registers everything a class can ask for:

```csharp
services.AddControllers(options => options.Filters.Add<ShopExceptionFilter>())
    .AddDataAnnotationsLocalization(options =>
        options.DataAnnotationLocalizerProvider = (_, _) => new ShopStringLocalizer())
    .AddJsonOptions(options =>
    {
        // If two objects point at each other (an Order has Items, an Item has its Order),
        // skip the loop instead of crashing.
        options.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles;
        options.JsonSerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.Never;
    });

services.AddDbContext<ApplicationDbContext>(options =>
    options.UseMySQL(connectionString));                              // scoped: one per request

services.Configure<ShopOptions>(Configuration.GetSection("Shop"));    // appsettings "Shop" → a C# object
services.AddSingleton(TimeProvider.System);                          // the clock (tests use a fake one)

services.AddSingleton<IPasswordHasher<User>, PasswordHasher<User>>(); // one for the whole app
services.AddScoped<UserService>();                                    // one per request
services.AddScoped<OrderService>();
```

A class then just asks for what it needs
([`StaffControllers.cs`](../../server/Controllers/StaffControllers.cs#L20-L29)):

```csharp
public class StaffController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly OrderService _orders;

    public StaffController(ApplicationDbContext context, OrderService orders)
    {
        _context = context;
        _orders = orders;
    }
```

**Lifetimes:** *singleton* = one object for the whole app (the password hasher, the clock); *scoped* = a new one
per request (the `DbContext` and the services that use it). A singleton must never hold a scoped service.

### The middleware pipeline

[`Startup.Configure`](../../server/Startup.cs#L179-L231) adds the steps in order. Order matters: authentication
must come before authorization, and the language must be known before any message is written.

```csharp
app.UseMiddleware<LanguageMiddleware>();          // first: every message in the right language

if (env.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
}
else
{
    app.UseExceptionHandler(errorApp => errorApp.Run(async context =>
    {
        context.Response.StatusCode = StatusCodes.Status500InternalServerError;
        await context.Response.WriteAsJsonAsync(new { message = Text.T("Something went wrong on our side.") });
    }));
    app.UseHsts();
    app.UseHttpsRedirection();
}

app.UseResponseCompression();
app.UseMiddleware<SecurityHeadersMiddleware>();
app.UseStaticFiles(/* the built React app, with cache headers: topic 11 */);
app.UseRouting();
app.UseCors(ClientCorsPolicy);
app.UseRateLimiter();
app.UseAuthentication();   // who is the user? (reads the cookie)
app.UseAuthorization();    // are they allowed to do this?
app.UseEndpoints(endpoints => { ... });
```

Our own middleware is a class with a `RequestDelegate _next` and an `Invoke` method that does its work and then
calls `_next(context)`, for example `LanguageMiddleware` (topic 9) and `SecurityHeadersMiddleware` (topic 6).

### Endpoints

[`Startup.cs`](../../server/Startup.cs#L234-L259): controllers, one minimal API, a JSON 404 for unknown `/api`
paths, and the React app for everything else:

```csharp
endpoints.MapControllers();
endpoints.MapGet("/api", () => Results.Ok(new { name = "Bacchus Shipping API" }));
endpoints.Map("/api/{**rest}", () => Results.NotFound(new { message = Text.T("No such API endpoint.") }));
```

### Controllers

[`server/Controllers`](../../server/Controllers), grouped by who uses them:

| File | Controllers |
|---|---|
| `AccountController.cs` | register, login, logout, me, profile, demo accounts, settings |
| `CatalogControllers.cs` | `CategoriesController`, `ProductsController`, `CampaignsController`, `DeliveryZonesController` |
| `CustomerControllers.cs` | `CartController`, `AddressesController`, `OrdersController` |
| `StaffControllers.cs` | `StaffController`, `DriverController`, `AdminController`, `AnalyticsController`, `SeoController` |

A typical action, with roles on the method and a route parameter
([`CatalogControllers.cs`](../../server/Controllers/CatalogControllers.cs#L208-L234)):

```csharp
[Authorize(Roles = Roles.Admin)]               // admins only
[HttpPut("{id:int}/featured")]                 // PUT /api/products/5/featured
public async Task<IActionResult> SetFeatured(int id, FeaturedRequest request)
{
    var product = await _context.Products.FindAsync(id);
    if (product == null)
    {
        return NotFound(new { message = Text.T("Product not found.") });
    }

    product.IsFeatured = request.Featured;
    try
    {
        await _context.SaveChangesAsync();
    }
    catch (DbUpdateConcurrencyException)
    {
        return Conflict(new { message = Text.T("Stock changed because of a new order. Reload and try again.") });
    }
    return NoContent();
}
```

On the class, `[Route("api/[controller]")]` gives `ProductsController` the prefix `/api/products`, and
`[ApiController]` answers **400** automatically when validation fails.

### Request classes and validation

[`Requests.cs`](../../server/Models/Requests.cs) describes what the client may send
([lines 36-59](../../server/Models/Requests.cs#L36-L59)):

```csharp
public class RegisterRequest : SpamCheckedRequest
{
    [Required]
    [StringLength(50, MinimumLength = 3, ErrorMessage = "Username must be 3–50 characters.")]
    [RegularExpression(@"^[a-zA-Z0-9_.-]+$", ErrorMessage = "Username may only contain letters, digits, '_', '.' and '-'.")]
    public string Username { get; set; }

    [Required, EmailAddress(ErrorMessage = "Enter a valid email address."), StringLength(256)]
    public string Email { get; set; }

    [Required]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "Password must be at least 8 characters.")]
    public string Password { get; set; }
    ...
}
```

Separate request classes instead of the entities stop a client from setting fields it shouldn't, like `Role`,
`Price` or `IsFeatured`.

### Errors

Services throw `ShopException` for expected problems ("out of stock"). `ShopExceptionFilter`
([`WebInfrastructure.cs`](../../server/Services/WebInfrastructure.cs#L14-L26)) turns it into JSON with the right
status code:

```csharp
public void OnException(ExceptionContext context)
{
    if (context.Exception is ShopException shop)
    {
        context.Result = new ObjectResult(new { message = shop.Message }) { StatusCode = shop.StatusCode };
        context.ExceptionHandled = true;
    }
}
```

Unexpected errors become a short 500 message in production, never a stack trace.

**Status codes we use:** 200 OK, 201 Created, 204 No Content, 400 validation, 401 not signed in, 403 wrong role,
404 not found, 409 conflict, 429 too many requests.

### Configuration

[`appsettings.json`](../../server/appsettings.json) holds the shop's own settings, read into `ShopOptions`:

```jsonc
"Shop": {
  "MinimumAge": 20,
  "BaseUrl": "http://localhost:3110"
},
```

A controller asks for `IOptions<ShopOptions>` and reads `shop.Value.MinimumAge`. Any value can be overridden with
an environment variable such as `Shop__BaseUrl`.
