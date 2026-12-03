// The "catalogue" part of the API: categories, products, campaigns and delivery zones.
// Anyone may read them; only staff or admins may change them.
//
// Common answers used below:
//   Ok(x)        200 OK, with x as JSON
//   NoContent()  204, it worked and there is nothing to send back
//   BadRequest   400, the request was wrong
//   NotFound     404, no such thing
//   Conflict     409, it clashes with the current data
using BacchusShipping.Models;
using BacchusShipping.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BacchusShipping.Controllers
{
    // "internal" = only code in this project can use it.
    internal static class SwedishField
    {
        /// <summary>An optional Swedish text: trimmed, or null when left empty (the English one is shown then).</summary>
        public static string Clean(string value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    /// <summary>The drink categories. GET /api/categories</summary>
    [Route("api/[controller]")]
    [ApiController]
    public class CategoriesController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public CategoriesController(ApplicationDbContext context)
        {
            _context = context;
        }

        // [HttpGet] with no text: answers GET /api/categories itself.
        [HttpGet]
        public async Task<ActionResult<IEnumerable<Category>>> GetCategories() =>
            await _context.Categories.OrderBy(c => c.Id).ToListAsync();
    }

    /// <summary>The drinks: listing, searching, and (for staff) adding, changing and removing them. /api/products</summary>
    [Route("api/[controller]")]
    [ApiController]
    public class ProductsController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public ProductsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // True if the signed-in user is shop staff. "User" is the signed-in user, read from the login cookie.
        private bool IsStaff => User.IsInRole(Roles.Admin) || User.IsInRole(Roles.Distributor);

        /// <summary>
        /// Catalogue with search and filters. Hidden (inactive) products are only listed for staff with all=true.
        /// sort: name (default), price-asc, price-desc, abv-asc, abv-desc.
        /// </summary>
        /// <remarks>
        /// The parameters come from the address's query string, for example
        /// <c>/api/products?search=gin&amp;maxPrice=400&amp;sort=price-asc</c>. Each one has a default, so all are optional.
        /// </remarks>
        [HttpGet]
        public async Task<ActionResult<IEnumerable<Product>>> GetProducts(
            string search = null, int? categoryId = null,
            decimal? minPrice = null, decimal? maxPrice = null,
            decimal? minAbv = null, decimal? maxAbv = null,
            bool inStockOnly = false, string sort = "name", bool all = false)
        {
            // Build the database query step by step. Nothing is sent to the database
            // until ToListAsync() at the end, so all the filters become one SQL query.
            var query = _context.Products.Include(p => p.Category).AsQueryable();
            if (!(all && IsStaff))
            {
                query = query.Where(p => p.IsActive);
            }
            if (!string.IsNullOrWhiteSpace(search))
            {
                // Look for the search word in the name, brand or descriptions.
                var term = search.Trim();
                query = query.Where(p => p.Name.Contains(term) || (p.Brand != null && p.Brand.Contains(term)) || p.Description.Contains(term)
                    || (p.DescriptionSv != null && p.DescriptionSv.Contains(term)));
            }
            // Each filter is only added if it was given.
            if (categoryId != null) query = query.Where(p => p.CategoryId == categoryId);
            if (minPrice != null) query = query.Where(p => p.Price >= minPrice);
            if (maxPrice != null) query = query.Where(p => p.Price <= maxPrice);
            if (minAbv != null) query = query.Where(p => p.AlcoholPercent >= minAbv);
            if (maxAbv != null) query = query.Where(p => p.AlcoholPercent <= maxAbv);
            if (inStockOnly) query = query.Where(p => p.Stock > 0);

            // A "switch expression": picks the sort order matching the "sort" text. "_" means "anything else".
            query = sort switch
            {
                "price-asc" => query.OrderBy(p => p.Price).ThenBy(p => p.Name),
                "price-desc" => query.OrderByDescending(p => p.Price).ThenBy(p => p.Name),
                "abv-asc" => query.OrderBy(p => p.AlcoholPercent).ThenBy(p => p.Name),
                "abv-desc" => query.OrderByDescending(p => p.AlcoholPercent).ThenBy(p => p.Name),
                _ => query.OrderBy(p => p.Name),
            };

            return await query.ToListAsync();
        }

        /// <summary>One product. GET /api/products/5</summary>
        // "{id:int}" takes the number from the address and passes it in as the "id" parameter.
        [HttpGet("{id:int}")]
        public async Task<ActionResult<Product>> GetProduct(int id)
        {
            var product = await _context.Products.Include(p => p.Category).FirstOrDefaultAsync(p => p.Id == id);
            // Hidden products are "not found" for customers.
            if (product == null || (!product.IsActive && !IsStaff))
            {
                return NotFound(new { message = Text.T("Product not found.") });
            }

            return product;
        }

        // Copies the form fields onto a product (used both when adding and when changing one).
        private static void Copy(ProductRequest request, Product product)
        {
            product.CategoryId = request.CategoryId;
            product.Name = request.Name.Trim();
            product.Brand = string.IsNullOrWhiteSpace(request.Brand) ? null : request.Brand.Trim();
            product.Description = request.Description.Trim();
            product.DescriptionSv = SwedishField.Clean(request.DescriptionSv);
            product.Price = request.Price;
            product.ImageUrl = request.ImageUrl.Trim();
            product.AlcoholPercent = request.AlcoholPercent;
            product.VolumeMl = request.VolumeMl;
            product.Stock = request.Stock;
            product.IsActive = request.IsActive;
        }

        /// <summary>Adds a new product (staff only). POST /api/products</summary>
        [Authorize(Roles = Roles.Staff)]
        [HttpPost]
        public async Task<ActionResult<Product>> PostProduct(ProductRequest request)
        {
            if (!await _context.Categories.AnyAsync(c => c.Id == request.CategoryId))
            {
                return BadRequest(new { message = Text.T("Pick a category.") });
            }

            var product = new Product();
            Copy(request, product);
            _context.Products.Add(product);
            await _context.SaveChangesAsync();
            // 201 Created, with the address of the new product and the product itself.
            return CreatedAtAction(nameof(GetProduct), new { id = product.Id }, product);
        }

        /// <summary>Changes a product (staff only). PUT /api/products/5</summary>
        [Authorize(Roles = Roles.Staff)]
        [HttpPut("{id:int}")]
        public async Task<IActionResult> PutProduct(int id, ProductRequest request)
        {
            var product = await _context.Products.FindAsync(id);
            if (product == null)
            {
                return NotFound(new { message = Text.T("Product not found.") });
            }
            if (!await _context.Categories.AnyAsync(c => c.Id == request.CategoryId))
            {
                return BadRequest(new { message = Text.T("Pick a category.") });
            }

            Copy(request, product);
            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                // A customer placed an order (and changed the stock) while staff were editing.
                return Conflict(new { message = Text.T("Stock changed because of a new order. Reload and try again.") });
            }
            return NoContent();
        }

        /// <summary>Quick stock update from the staff page.</summary>
        [Authorize(Roles = Roles.Staff)]
        [HttpPut("{id:int}/stock")]
        public async Task<IActionResult> SetStock(int id, StockRequest request)
        {
            var product = await _context.Products.FindAsync(id);
            if (product == null)
            {
                return NotFound(new { message = Text.T("Product not found.") });
            }

            product.Stock = request.Stock;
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

        /// <summary>
        /// Puts a product on or takes it off the "Christmas favourites" list on the shop's home page (admins only).
        /// PUT /api/products/5/featured with { "featured": true }. Kept apart from PutProduct so distributors,
        /// who may edit products, can't change the list.
        /// </summary>
        [Authorize(Roles = Roles.Admin)]
        [HttpPut("{id:int}/featured")]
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
                // Stock is checked on every save of a product, so an order placed at the same moment stops this one.
                return Conflict(new { message = Text.T("Stock changed because of a new order. Reload and try again.") });
            }
            return NoContent();
        }

        /// <summary>Products that were ordered are kept for the order history and hidden instead.</summary>
        [Authorize(Roles = Roles.Admin)]
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> DeleteProduct(int id)
        {
            var product = await _context.Products.FindAsync(id);
            if (product == null)
            {
                return NotFound(new { message = Text.T("Product not found.") });
            }

            if (await _context.OrderItems.AnyAsync(i => i.ProductId == id))
            {
                product.IsActive = false;
                await _context.SaveChangesAsync();
                return Ok(new { message = Text.T("This product is in earlier orders, so it was hidden instead of deleted.") });
            }

            _context.Products.Remove(product);
            await _context.SaveChangesAsync();
            return NoContent();
        }
    }

    /// <summary>Campaigns (offers): anyone can see them, only admins can change them. /api/campaigns</summary>
    [Route("api/[controller]")]
    [ApiController]
    public class CampaignsController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly TimeProvider _clock;

        public CampaignsController(ApplicationDbContext context, TimeProvider clock)
        {
            _context = context;
            _clock = clock;
        }

        /// <summary>Running and upcoming campaigns by default; all=true (admin) includes past ones.</summary>
        [HttpGet]
        public async Task<ActionResult<IEnumerable<Campaign>>> GetCampaigns(bool all = false)
        {
            var now = _clock.GetLocalNow().DateTime;
            var query = _context.Campaigns.AsQueryable();
            if (!(all && User.IsInRole(Roles.Admin)))
            {
                // Leave out campaigns that have already ended.
                query = query.Where(c => c.EndDate >= now);
            }
            return await query.OrderBy(c => c.StartDate).ToListAsync();
        }

        /// <summary>One campaign. GET /api/campaigns/2</summary>
        [HttpGet("{id:int}")]
        public async Task<ActionResult<Campaign>> GetCampaign(int id)
        {
            var campaign = await _context.Campaigns.FindAsync(id);
            return campaign == null ? NotFound(new { message = Text.T("Campaign not found.") }) : campaign;
        }

        // A check the [attributes] can't do: the end date must come after the start date. Null = no problem.
        private static string Problem(CampaignRequest request) =>
            request.EndDate <= request.StartDate ? Text.T("The campaign must end after it starts.") : null;

        /// <summary>Adds a campaign (admin only). POST /api/campaigns</summary>
        [Authorize(Roles = Roles.Admin)]
        [HttpPost]
        public async Task<ActionResult<Campaign>> PostCampaign(CampaignRequest request)
        {
            // "is string problem": true if Problem(...) returned some text, which is then put in "problem".
            if (Problem(request) is string problem)
            {
                return BadRequest(new { message = problem });
            }

            var campaign = new Campaign
            {
                Name = request.Name.Trim(),
                NameSv = SwedishField.Clean(request.NameSv),
                Description = request.Description.Trim(),
                DescriptionSv = SwedishField.Clean(request.DescriptionSv),
                Discount = request.Discount,
                StartDate = request.StartDate,
                EndDate = request.EndDate,
            };
            _context.Campaigns.Add(campaign);
            await _context.SaveChangesAsync();
            return CreatedAtAction(nameof(GetCampaign), new { id = campaign.Id }, campaign);
        }

        /// <summary>Changes a campaign (admin only). PUT /api/campaigns/2</summary>
        [Authorize(Roles = Roles.Admin)]
        [HttpPut("{id:int}")]
        public async Task<IActionResult> PutCampaign(int id, CampaignRequest request)
        {
            if (Problem(request) is string problem)
            {
                return BadRequest(new { message = problem });
            }
            var campaign = await _context.Campaigns.FindAsync(id);
            if (campaign == null)
            {
                return NotFound(new { message = Text.T("Campaign not found.") });
            }

            campaign.Name = request.Name.Trim();
            campaign.NameSv = SwedishField.Clean(request.NameSv);
            campaign.Description = request.Description.Trim();
            campaign.DescriptionSv = SwedishField.Clean(request.DescriptionSv);
            campaign.Discount = request.Discount;
            campaign.StartDate = request.StartDate;
            campaign.EndDate = request.EndDate;
            await _context.SaveChangesAsync();
            return NoContent();
        }

        /// <summary>Deletes a campaign (admin only). DELETE /api/campaigns/2</summary>
        [Authorize(Roles = Roles.Admin)]
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> DeleteCampaign(int id)
        {
            var campaign = await _context.Campaigns.FindAsync(id);
            if (campaign == null)
            {
                return NotFound(new { message = Text.T("Campaign not found.") });
            }

            _context.Campaigns.Remove(campaign); // orders keep their totals; CampaignId becomes null
            await _context.SaveChangesAsync();
            return NoContent();
        }
    }

    /// <summary>Delivery zones: anyone can see them and look up a postal code; only admins can change them. /api/deliveryzones</summary>
    [Route("api/[controller]")]
    [ApiController]
    public class DeliveryZonesController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public DeliveryZonesController(ApplicationDbContext context)
        {
            _context = context;
        }

        /// <summary>Every zone. GET /api/deliveryzones</summary>
        [HttpGet]
        public async Task<ActionResult<IEnumerable<DeliveryZone>>> GetZones() =>
            await _context.DeliveryZones.OrderBy(z => z.PostalCodePrefix).ToListAsync();

        /// <summary>Which zone (fee, minimum order) a postal code belongs to, if any.</summary>
        /// <remarks>GET /api/deliveryzones/lookup?postalCode=11435</remarks>
        [HttpGet("lookup")]
        public async Task<IActionResult> Lookup(string postalCode)
        {
            var zone = ZoneRules.FindZone(await _context.DeliveryZones.ToListAsync(), postalCode);
            return zone == null
                ? NotFound(new { message = Text.T("Sorry, we don't deliver to that postal code yet.") })
                : Ok(zone);
        }

        // Copies the form fields onto a zone.
        private static void Copy(DeliveryZoneRequest request, DeliveryZone zone)
        {
            zone.Name = request.Name.Trim();
            zone.NameSv = SwedishField.Clean(request.NameSv);
            zone.PostalCodePrefix = request.PostalCodePrefix.Trim();
            zone.DeliveryFee = request.DeliveryFee;
            zone.MinOrderAmount = request.MinOrderAmount;
        }

        /// <summary>Adds a zone (admin only). POST /api/deliveryzones</summary>
        [Authorize(Roles = Roles.Admin)]
        [HttpPost]
        public async Task<ActionResult<DeliveryZone>> PostZone(DeliveryZoneRequest request)
        {
            var zone = new DeliveryZone();
            Copy(request, zone);
            _context.DeliveryZones.Add(zone);
            await _context.SaveChangesAsync();
            return Ok(zone);
        }

        /// <summary>Changes a zone (admin only). PUT /api/deliveryzones/1</summary>
        [Authorize(Roles = Roles.Admin)]
        [HttpPut("{id:int}")]
        public async Task<IActionResult> PutZone(int id, DeliveryZoneRequest request)
        {
            var zone = await _context.DeliveryZones.FindAsync(id);
            if (zone == null)
            {
                return NotFound(new { message = Text.T("Zone not found.") });
            }
            Copy(request, zone);
            await _context.SaveChangesAsync();
            return NoContent();
        }

        /// <summary>Deletes a zone (admin only), unless customers have addresses in it. DELETE /api/deliveryzones/1</summary>
        [Authorize(Roles = Roles.Admin)]
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> DeleteZone(int id)
        {
            var zone = await _context.DeliveryZones.FindAsync(id);
            if (zone == null)
            {
                return NotFound(new { message = Text.T("Zone not found.") });
            }
            if (await _context.Addresses.AnyAsync(a => a.DeliveryZoneId == id))
            {
                return Conflict(new { message = Text.T("Customers have addresses in this zone, so it can't be deleted. Change its fee or minimum instead.") });
            }
            _context.DeliveryZones.Remove(zone);
            await _context.SaveChangesAsync();
            return NoContent();
        }
    }
}
