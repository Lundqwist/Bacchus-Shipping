# 11. Build and publish

## What it is

During development, two servers run (React on 3110, the API on 5110). For a real server we **build** the React app
into static files, **publish** the API, and let **one** ASP.NET Core server serve both from one address.

## Why we used it

- **One origin:** the cookie works without CORS, and there is only one thing to host and secure.
- **Static files are fast:** the React build is plain HTML, JS and CSS that the API serves with compression and
  long caching.
- **One script** ([`scripts/publish.ps1`](../../scripts/publish.ps1)) makes the build repeatable.

Alternatives: host the React build separately (Azure Static Web Apps, Netlify, a CDN) and the API elsewhere (needs
CORS and cookie settings across domains), or Docker containers (how lundqwist.se runs on the NAS).

## How we use it

**`publish.ps1`:** `npm run build` in `client` → copy `client/build` into `server/wwwroot` → `dotnet publish` to
`publish/`.

**Serving the React app from the API** ([`Startup.cs`](../../server/Startup.cs)):

- `UseStaticFiles` sends files from `wwwroot`, with caching: files under `/static/` (their names contain a hash)
  for a year, `index.html` never cached, everything else a week.
- `MapFallback` answers every other path with `index.html`, so React Router can show the page. Unknown paths get
  status **404** (checked with `ClientRoutes.IsKnown`), so search engines don't index "page not found".
- `/api/...` paths that don't exist answer with JSON 404, never the React page.

**Environments:** `ASPNETCORE_ENVIRONMENT` is `Development` locally and `Production` on a server. Production:
no automatic migrations, no demo accounts, no detailed error pages, HTTPS forced, `Secure` cookie. Settings come
from environment variables (`ConnectionStrings__DefaultConnection`, `Shop__BaseUrl`). It can be run locally with the
`production-like` launch profile (https://localhost:5111).

**Database in production:** `dotnet ef database update` as a separate, deliberate step.

**Speed:** Brotli/gzip compression for text and SVG; images prepared by
[`design/make-assets.py`](../../design/make-assets.py) (WebP + JPEG, phone and desktop sizes).

**The drinks data:** [`scripts/import-openfoodfacts.py`](../../scripts/import-openfoodfacts.py) fetched real drinks
from the Open Food Facts API once, wrote `server/Data/openfoodfacts-products.json` and the photos, and the JSON is
**embedded** in the API (`EmbeddedResource` in `BacchusShipping.csproj`) and turned into seed data. The live site
never calls Open Food Facts.

**SEO endpoints:** `SeoController` builds `/sitemap.xml` and `/robots.txt` from the live catalogue.
