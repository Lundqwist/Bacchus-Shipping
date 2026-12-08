# Bacchus Shipping

An online drinks shop with home delivery: wine, beer, cider, spirits and alcohol-free drinks, delivered in a two-hour
window, with the customer's age checked three times (age gate, date of birth at registration, ID check by the driver).

**Live demo:** https://bacchus-shipping.azurewebsites.net (Azure App Service + Azure SQL, free tiers; the first visit
after a quiet spell takes up to a minute while it wakes up). The login page has one-click demo accounts for every role.
It updates itself from `main`; see [The live demo on Azure](#the-live-demo-on-azure).

Group project (full-stack web application) by Kim Lindberg, Bjarne Lundqwist and John Young, working as equals:
all three plan, design, code and test.
Built from our ECommerceWebsite template (ASP.NET Core Web API + React + MySQL).

The landing page is the shop front picture and nothing else. Every other page has the shop interior as its background,
with the page content on a see-through cream panel (60%, blurred behind) so the text never sits directly on the picture.

| Click on | Goes to |
|---|---|
| The **door** | the shop, as a customer (after the age question) |
| The **Christmas tree** | the current campaigns |

On tall phone screens the two ways in are also shown as buttons under the picture. Staff sign in with the normal
**Log in** link in the shop and land in the staff room.

## Screenshots

| | |
|---|---|
| ![Landing page: the shop front picture](docs/screenshots/landing.jpg) | ![Shop home page](docs/screenshots/shop.jpg) |
| **Landing page:** click the door or the tree | **Shop:** offers, categories and featured drinks |
| ![All drinks with filters](docs/screenshots/drinks.jpg) | ![A product page](docs/screenshots/product.jpg) |
| **Drinks:** categories, search, price and alcohol filters | **Product:** real photo and facts from Open Food Facts |
| ![Current and coming offers](docs/screenshots/offers.jpg) | ![Staff room with incoming orders](docs/screenshots/staff.jpg) |
| **Offers:** current and upcoming campaigns | **Staff room:** prepare orders and keep stock (distributor) |
| ![The shop in Swedish](docs/screenshots/shop-swedish.jpg) | ![Phone views](docs/screenshots/phone-landing.jpg) ![](docs/screenshots/phone-drinks.jpg) |
| **Svenska:** the whole site switches language | **Phone:** landing buttons and the drinks list |

Screenshots in `docs/screenshots/` (1280×800 and 390×844), taken against the development database with the demo data.

## English and Swedish

The **Svenska / English** button in the top bar (top-right corner on the landing page) switches the whole site. The choice
is saved in the browser; the first visit follows the browser's language.

- **Page text:** the English text in the code is the key, `client/src/sv.ts` holds the Swedish (`t('Only {n} left', { n })`
  in `client/src/i18n.tsx`). The privacy policy and terms are written out in full in both languages.
- **API messages** (errors, validation, checkout problems): the client sends `Accept-Language`; the server's Swedish is in
  `server/Services/SwedishText.cs`.
- **Shop data:** categories, product descriptions, campaigns and delivery zones have Swedish columns (`NameSv`,
  `DescriptionSv`); staff fill them in next to the English ones. Empty means the English text is shown. Product names are
  brand names and are the same in both languages.

## Where the drinks come from

The catalogue is real drinks sold in Sweden, imported once from [Open Food Facts](https://world.openfoodfacts.org), an
open product database. Systembolaget has no open product API any more, and Vinmonopolet's open API only gives
product numbers and names.

- **Import:** `python scripts/import-openfoodfacts.py` (needs Pillow) searches Open Food Facts per kind of drink,
  keeps products with a name, front photo, volume and alcohol percentage, and writes
  `server/Data/openfoodfacts-products.json` and the photos in `client/public/images/products/off/<barcode>.jpg`
  (fitted onto a 300×400 card, ~15 KB each). Raw downloads are cached in `scripts/.openfoodfacts-cache` (not in git);
  `--refresh` fetches again. The site never calls Open Food Facts while it runs.
- **Database:** the JSON is embedded in the API, and `SeedData.ImportedProducts` adds it with the migrations
  (ids 6001 and up). After a new import, add a migration to both sets (MySQL and SQL Server, see
  [docs/azure.md](docs/azure.md#two-sets-of-migrations)) so the changes reach the database. The made-up drinks of the first version (ids 1001–5005) are still in the database, hidden, because old
  orders point at them; staff can show them again.
- **Real:** name, brand, barcode, volume, alcohol, ingredients (in the description) and photo.
  **Made up:** price (a demo price in SEK from category, volume and alcohol, see `demo_price` in the script) and stock.
- **Licences:** data under ODbL, photos under CC BY-SA. Every imported product's page credits Open Food Facts and
  the photographer and links to the product's page there; keep that credit.

## Tech

- **API** (`server/`): C#, ASP.NET Core Web API on .NET 10, Entity Framework Core 10 code-first migrations, MySQL
  locally and SQL Server on the Azure demo (`Database:Provider`, one migrations set each).
  Cookie authentication with ASP.NET Core's `PasswordHasher` (no ASP.NET Identity), role-based `[Authorize]`, rate limiting,
  response compression, security headers.
- **Client** (`client/`): React 18, TypeScript, React Router 6, Tailwind CSS 3, Create React App.
- **Tests** (`tests/`): xUnit, EF Core InMemory: 56 tests for age checks, order totals, discounts, delivery zones and fees,
  time slots, stock, spam checks, the whole order → delivery flow and the imported drinks (complete, credited, alcohol
  matching the category, every photo present) and the Christmas favourites (only admins change them).
- `docs/schema.dbml`: database diagram for dbdiagram.io. `docs/BacchusShipping.postman_collection.json`: every endpoint.

## Running it

Needs the .NET 10 SDK, Node.js 20+ and MySQL 8, on macOS or Windows. Each computer has its own
`bacchus_shipping` database and `bacchus_app` user (see [the MySQL setup guide](docs/learning/02-mysql.md)).

**1. Install and start MySQL** (once per computer).

macOS:

```bash
brew install mysql
brew services start mysql
mysql -u root
```

Windows (PowerShell). The installer sets a `root` password and runs MySQL as the `MySQL80` Windows service:

```powershell
winget install Oracle.MySQL
& "C:\Program Files\MySQL\MySQL Server 8.0\bin\mysql.exe" -u root -p
```

**2. Create the database and app user.** At the MySQL prompt (same on both), with your own password instead of
`YOUR_LOCAL_PASSWORD`:

```sql
CREATE DATABASE bacchus_shipping CHARACTER SET utf8mb4;
CREATE USER 'bacchus_app'@'localhost' IDENTIFIED BY 'YOUR_LOCAL_PASSWORD';
GRANT ALL PRIVILEGES ON bacchus_shipping.* TO 'bacchus_app'@'localhost';
EXIT;
```

**3. Give the API the connection string** (once per computer). It is stored with .NET user secrets, outside the
repository, so it never ends up in `appsettings.json` or Git. The command is the same in a macOS terminal and in
PowerShell:

```bash
cd server
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=127.0.0.1;Port=3306;Database=bacchus_shipping;User ID=bacchus_app;Password=YOUR_LOCAL_PASSWORD;"
```

(Setting the `ConnectionStrings__DefaultConnection` environment variable works too, and wins over the user secret.)

**4. Run it.** In the first VS Code terminal:

```bash
cd server
dotnet run              # http://localhost:5110 – applies migrations and creates the demo accounts
```

In a second terminal:

```bash
cd client
npm ci                  # first run only
npm start               # http://localhost:3110 – forwards /api, /sitemap.xml and /robots.txt to the API
```

```bash
dotnet test             # from the repository root
```

Demo accounts (Development, and the Azure demo through `Shop__DemoAccounts=true`; the login page shows one-click links):

| Username | Password | Role |
|---|---|---|
| `admin` | `admin123` | Admin |
| `distributor` | `distributor123` | Distributor (shop staff) |
| `driver` | `driver123` | Driver |
| `user` | `user123` | Customer, with a Stockholm address |

### Production build

`scripts\publish.ps1` builds the client into `server\wwwroot` and publishes the API to `publish\`, so one server serves
both from one origin. Set `ConnectionStrings__DefaultConnection` and `Shop__BaseUrl` (the public https address) as
environment variables, and `REACT_APP_SITE_URL` in `client\.env.production` before building (it holds the Azure
demo's address). Run the database migrations with `dotnet ef database update`, or set `Database__MigrateOnStartup=true`
(Production does not migrate automatically or create demo accounts unless told to).
To try it locally: `scripts\publish.ps1 -ClientOnly`, then `dotnet run --launch-profile production-like` in `server`
(https://localhost:5111).

### The live demo on Azure

The demo at https://bacchus-shipping.azurewebsites.net runs on Azure App Service (free F1, Linux) with Azure SQL
Database (free offer). It costs nothing: the database pauses instead of billing when the month's free allowance
runs out, and a budget alert warns on any cost.

- **Updating it:** merge into `main`. GitHub Actions
  ([`.github/workflows/deploy-azure.yml`](.github/workflows/deploy-azure.yml)) runs the tests, builds and deploys;
  follow it under the **Actions** tab. A failed run deploys nothing. **Merging into `main` is deploying**, so review
  pull requests with that in mind.
- **Model changes:** add the migration to both sets, MySQL and SQL Server
  ([how](docs/azure.md#two-sets-of-migrations)). The site applies new migrations itself when it starts.
- **No secrets anywhere:** GitHub signs in to Azure with a federated credential that only trusts `main`, and the
  app signs in to the database with its managed identity.
- **By hand:** `scripts\deploy-azure.ps1` deploys your working folder (needs the Azure CLI and `az login`).

Settings, resources and costs: [docs/azure.md](docs/azure.md). How and why it was done, for learning:
[docs/learning/12-azure.md](docs/learning/12-azure.md).

## Business rules

- **Age:** minimum age 20 (`Shop:MinimumAge` in `appsettings.json`). Checked at the age gate, at registration (date of
  birth), at checkout (the customer confirms, and the account's age is checked again), and by the driver, who can only
  mark an order delivered after ticking "ID checked". Otherwise the driver refuses the delivery, the order is cancelled
  and the stock goes back on the shelf.
- **Order flow:** Placed → Preparing (staff) → handed to a driver → Out for delivery (driver picked it up) → Delivered.
  Customers can cancel until the shop starts preparing.
- **Prices:** always taken from the product table at checkout, never from the client. Campaign `Discount` is a
  percentage of the subtotal; overlapping campaigns don't stack, the biggest applies.
- **Delivery zones:** a postal code belongs to the zone with the longest matching prefix. Each zone has a fee and a
  minimum order (before discounts).
- **Delivery windows:** two hours, starting 10, 12, 14, 16 or 18, at least 90 minutes ahead, up to three days ahead.
- **Stock:** checked when adding to the cart and again at checkout; `Products.Stock` is a concurrency token, so two
  customers can't both buy the last bottle.
- **Payment:** pay the driver on delivery. Stripe test mode is the stretch goal and is not built yet.

## Launch checklist

| # | Item | Where / how |
|---|---|---|
| 1 | Privacy policy page | `/privacy` (`client/src/pages/Privacy.tsx`): data, legal basis, cookies, retention, rights |
| 2 | Terms page | `/terms`: age, ID checks, delivery, prices, cancelling and returns |
| 3 | API keys off the front end | The client has no keys or third-party scripts; secrets only in server config/environment. `client/.env` says why nothing secret may go there |
| 4 | Force HTTPS | Outside Development: `UseHttpsRedirection` (308) + HSTS for a year; the auth cookie is `Secure` and `HttpOnly` |
| 5 | Cookie banner | Only strictly necessary storage is used (sign-in cookie, age answer), so no consent is needed; a one-time notice says so (`CookieNotice.tsx`) |
| 6 | Meta title and description on every page | `usePageMeta` in `client/src/site.ts` sets title, description, canonical, robots and social tags per page; private pages are `noindex` |
| 7 | Social preview image | `client/public/og-image.jpg` (1200×630) + Open Graph/Twitter tags in `index.html` |
| 8 | Favicon | `favicon.ico`, `favicon.svg`, `apple-touch-icon.png`, `logo192/512.png`, `manifest.webmanifest` |
| 9 | Sitemap and robots.txt | Served by the API from the live catalogue: `/sitemap.xml`, `/robots.txt` (`SeoController`) |
| 10 | Alt text on every image | Products: "Bottle of …, 750 ml, 13.5% alcohol"; landing picture described in full; decorative images use `alt=""` |
| 11 | Compress images | `design/make-assets.py`: landing picture → 115 KB WebP (53 KB for phones), interior background → 40 KB (16 KB for phones), with JPEG fallbacks; product photos are ~15 KB JPEGs on a 300×400 card (made-up drinks: ~1 KB SVGs); Brotli/gzip for text |
| 12 | Check load speed | Landing ≈ 215 KB on desktop, 150 KB on phones; other pages add the 40 KB background once; main script 70 KB gzipped, staff/admin pages loaded on demand; hashed files cached for a year |
| 13 | Fix color contrast | Navy/gold/cream palette; every public and signed-in page checked for WCAG AA (4.5:1, 3:1 for large text). The background picture sits under a 35% cream veil and the content on a 60% cream panel; over the panel's darkest spot navy headings (7.9:1), slate-700 body text (5.1:1) and wine red (5.0:1) pass, but slate-600 small text (3.8:1), gold-dark (2.4:1) and green-700 (2.5:1) do not yet. Text inside the white cards and boxes is unaffected |
| 14 | Test on mobile | Checked at 375×812: no sideways scrolling, menu button, filters fold away, landing switches to the whole picture + buttons |
| 15 | Custom 404 page | `NotFound.tsx`; the server answers unknown paths with HTTP 404 (and JSON 404 under `/api`) |
| 16 | Fix broken links | All sitemap pages, icons, social image and product images checked: 68 links, none broken |
| 17 | Form validation | Every form validates in the browser (messages linked to the fields) and again on the server (data annotations + business rules) |
| 18 | Spam protection on forms | Hidden honeypot field + minimum fill time on register and checkout, honeypot on login, rate limiting per IP (10 form posts a minute) |
| 19 | Analytics | Cookieless, first-party page-view counts (no IPs, no ids, respects Do Not Track/GPC); shown with orders and revenue in Admin → Analytics |
| 20 | One clear call to action per page | Each page has one filled button (e.g. "Browse all drinks", "Go to checkout", "Place order"); other actions are links or outlined buttons |

## Project structure

```
client/                 React app (pages in src/pages, shared UI in src/components)
server/                 ASP.NET Core API (Controllers, Models, Services, Migrations)
tests/                  xUnit tests
design/                 Original picture and the script that makes all site images
docs/                   DBML diagram, Postman collection, README screenshots, Azure demo notes (azure.md)
server/Migrations/SqlServer/   The same migrations for SQL Server (Azure SQL)
scripts/publish.ps1     Production build
scripts/deploy-azure.ps1  Build and deploy the Azure demo by hand
.github/workflows/      Deploys the Azure demo on every push to main
scripts/import-openfoodfacts.py   One-time import of the real drinks (see above)
server/Data/            The imported drinks as JSON (embedded in the API)
```

## License

The code is © 2026 Kim Lindberg, Bjarne Lundqwist and John Young, all rights reserved: it may not be copied,
changed, shared or used without written permission from all three of us (see [LICENSE](LICENSE)).

The imported drinks data and product photos are not ours: they come from Open Food Facts and keep their own licences
(data under ODbL, photos under CC BY-SA, see [Where the drinks come from](#where-the-drinks-come-from)).
