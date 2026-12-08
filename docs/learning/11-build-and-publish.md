# 11. Build and publish

## What it is

During development, two servers run: React on 3110 (`npm start` in `client`) and the API on 5110 (`dotnet run` in
`server`). For a real server we **build** the React app into static files, **publish** the API, and let **one**
ASP.NET Core server serve both from one address.

## Why we used it

- **One origin:** the cookie works without CORS, and there is only one thing to host and secure.
- **Static files are fast:** the React build is plain HTML, JS and CSS that the API serves with compression and
  long caching.
- **One script** ([`scripts/publish.ps1`](../../scripts/publish.ps1)) makes the build repeatable.

Alternatives: host the React build separately (Azure Static Web Apps, Netlify, a CDN) and the API elsewhere (needs
CORS and cookie settings across domains), or Docker containers.

## How we use it

### The publish script

[`publish.ps1`](../../scripts/publish.ps1) has three steps: build the client, copy it into `server/wwwroot`, publish
the server:

```powershell
# Step 1: build the React app.
Push-Location $client
try {
    if (-not (Test-Path node_modules)) { npm ci --no-audit --no-fund }
    npm run build
    if ($LASTEXITCODE -ne 0) { throw 'Client build failed.' }
} finally {
    Pop-Location
}

# Step 2: replace server\wwwroot with the freshly built app, so the API server can serve it.
if (Test-Path $wwwroot) { Remove-Item $wwwroot -Recurse -Force }
Copy-Item (Join-Path $client 'build') $wwwroot -Recurse

# Step 3 (unless -ClientOnly): build the server in Release mode into the output folder.
if (-not $ClientOnly) {
    dotnet publish $server -c Release -o $Output
    if ($LASTEXITCODE -ne 0) { throw 'Server publish failed.' }
}
```

```powershell
.\scripts\publish.ps1                 # -> publish\ (run with: dotnet publish\BacchusShipping.dll)
.\scripts\publish.ps1 -ClientOnly     # only rebuild the client into server\wwwroot (for `dotnet run`)
```

`server/wwwroot/`, `client/build/` and `publish/` are in [`.gitignore`](../../.gitignore): build output never goes
into Git.

The production client build reads [`client/.env.production`](../../client/.env.production) for its public address
(`REACT_APP_SITE_URL`). Everything named `REACT_APP_*` ends up in the JavaScript every visitor downloads, so no
secrets ever go there.

### Serving the React app from the API

**Static files with caching** ([`Startup.cs`](../../server/Startup.cs#L228-L243)):

```csharp
app.UseStaticFiles(new StaticFileOptions
{
    ContentTypeProvider = contentTypes,
    OnPrepareResponse = context =>
    {
        var path = context.Context.Request.Path.Value ?? "";
        context.Context.Response.Headers[HeaderNames.CacheControl] =
            path.StartsWith("/static/") ? "public, max-age=31536000, immutable" // file names contain a hash
            : path.EndsWith(".html") ? "no-cache"                               // always check for a new version
            : "public, max-age=604800";                                         // everything else: one week
    },
});
```

**Every other path gets `index.html`**, so React Router can show the page
([`Startup.cs`](../../server/Startup.cs#L266-L279)):

```csharp
var index = Path.Combine(env.WebRootPath ?? Path.Combine(env.ContentRootPath, "wwwroot"), "index.html");
// Only when the React app has been built and copied in (not during normal development).
if (File.Exists(index))
{
    endpoints.MapFallback(async context =>
    {
        context.Response.StatusCode = ClientRoutes.IsKnown(context.Request.Path)
            ? StatusCodes.Status200OK
            : StatusCodes.Status404NotFound;
        context.Response.ContentType = "text/html; charset=utf-8";
        context.Response.Headers[HeaderNames.CacheControl] = "no-cache";
        await context.Response.SendFileAsync(index);
    });
}
```

Unknown paths still get the React "page not found" page, but with status **404**, so search engines don't index it.
`ClientRoutes` ([`WebInfrastructure.cs`](../../server/Services/WebInfrastructure.cs#L29-L40)) lists the React
routes and must be kept in step with `App.tsx`:

```csharp
private static readonly Regex Known = new(
    @"^/(|age-check|shop|products|products/\d+|campaigns|login|register|cart|checkout|orders|orders/\d+/confirmation|profile|staff|driver|admin|privacy|terms)/?$",
    RegexOptions.Compiled | RegexOptions.IgnoreCase);
```

`/api/...` paths that don't exist answer with JSON 404, never the React page (topic 4).

### Environments

`ASPNETCORE_ENVIRONMENT` is `Development` locally and `Production` on a server. The launch profiles are in
[`launchSettings.json`](../../server/Properties/launchSettings.json):

```json
"production-like": {
  "commandName": "Project",
  "applicationUrl": "https://localhost:5111;http://localhost:5110",
  "environmentVariables": {
    "ASPNETCORE_ENVIRONMENT": "Production",
    "Shop__BaseUrl": "https://localhost:5111"
  }
}
```

Run it with `dotnet run --launch-profile production-like` (after `publish.ps1 -ClientOnly`) to try the real setup
locally on https://localhost:5111. User secrets are only read in Development, so set
`ConnectionStrings__DefaultConnection` in the terminal first, and make sure the database has already been migrated.

| | Development | Production |
|---|---|---|
| Database migrations | Applied at start (`MigrateAsync`) | `dotnet ef database update` as a separate, deliberate step, or at start with `Database__MigrateOnStartup=true` (the Azure demo) |
| Demo accounts (admin, distributor, driver, user) | Created at start | Only with `Shop__DemoAccounts=true` (the Azure demo, all data made up) |
| Connection string | User secrets | `ConnectionStrings__DefaultConnection` environment variable |
| Errors | Developer exception page | Short JSON message |
| HTTPS | Optional | Forced (redirect + HSTS), `Secure` cookie |

### Speed

- Brotli/gzip **compression** for text and SVG (`AddResponseCompression` in `Startup.cs`).
- **Lazy-loaded pages** (topic 7) keep the first download small.
- **Images** prepared by [`design/make-assets.py`](../../design/make-assets.py) (Python + Pillow): WebP + JPEG in
  phone and desktop sizes, the social preview, the favicons and one drawn bottle per made-up product.

### The drinks data

[`scripts/import-openfoodfacts.py`](../../scripts/import-openfoodfacts.py) fetched real drinks sold in Sweden from the
Open Food Facts API **once**, wrote `server/Data/openfoodfacts-products.json` and downloaded the photos into
`client/public/images/products/off/`. The JSON is **embedded** in the API
([`BacchusShipping.csproj`](../../server/BacchusShipping.csproj)):

```xml
<EmbeddedResource Include="Data\openfoodfacts-products.json" LogicalName="BacchusShipping.Data.openfoodfacts-products.json" />
<Content Remove="Data\openfoodfacts-products.json" />
```

and [`SeedData.LoadImported`](../../server/Models/SeedData.cs) reads it into seed data, so migrations and tests see
the same list. The live site never calls Open Food Facts. Product data is ODbL and the photos are CC BY-SA, so the
product page credits Open Food Facts and the photographer.

### SEO endpoints

`SeoController` ([`StaffControllers.cs`](../../server/Controllers/StaffControllers.cs#L281-L345)) builds
`/sitemap.xml` and `/robots.txt` from the live catalogue and `Shop:BaseUrl`:

```csharp
[HttpGet("/sitemap.xml")]
[ResponseCache(Duration = 3600)]
public async Task<IActionResult> Sitemap()
{
    var products = await _context.Products.Where(p => p.IsActive).OrderBy(p => p.Id).Select(p => p.Id).ToListAsync();
    var xml = new StringBuilder();
    ...
    foreach (var id in products)
    {
        xml.AppendLine($"  <url><loc>{BaseUrl}/products/{id.ToString(CultureInfo.InvariantCulture)}</loc></url>");
    }
```

A route starting with `/` ignores the controller's own route, so it answers `/sitemap.xml` directly.

### Where it runs

The same build runs as the live demo on Azure App Service, built and deployed by GitHub Actions on every push to
`main`. That is topic 12, [Azure: hosting the live demo](12-azure.md).
