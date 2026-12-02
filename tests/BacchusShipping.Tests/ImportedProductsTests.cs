// Tests that check the imported drink data is complete and sensible.
// They read the same list as the database seed (SeedData.ImportedProducts), so a bad import fails here
// before it ever reaches the database.
using BacchusShipping.Models;

namespace BacchusShipping.Tests;

/// <summary>The real drinks imported from Open Food Facts (server/Data/openfoodfacts-products.json).</summary>
public class ImportedProductsTests
{
    private static readonly Product[] Imported = SeedData.ImportedProducts;

    [Fact]
    public void Every_category_has_imported_drinks()
    {
        // The second argument is the message shown if the test fails.
        Assert.True(Imported.Length >= 50, $"only {Imported.Length} imported drinks");
        foreach (var category in SeedData.Categories)
        {
            // At least one imported drink is in this category.
            Assert.Contains(Imported, p => p.CategoryId == category.Id);
        }
    }

    [Fact]
    public void Imported_drinks_are_complete_and_credited()
    {
        foreach (var p in Imported)
        {
            Assert.True(p.Id > 6000, $"{p.Name}: id {p.Id} clashes with the made-up drinks");
            Assert.False(string.IsNullOrWhiteSpace(p.Name));
            Assert.False(string.IsNullOrWhiteSpace(p.Description));
            Assert.False(string.IsNullOrWhiteSpace(p.DescriptionSv));
            Assert.StartsWith("/images/products/off/", p.ImageUrl);
            // The source link is needed for the licence credit on the product page.
            Assert.StartsWith("https://world.openfoodfacts.org/product/", p.SourceUrl);
            Assert.True(p.Price > 0 && p.VolumeMl > 0, $"{p.Name}: price or volume missing");
            Assert.True(p.IsActive);
        }
    }

    [Fact]
    public void Alcohol_matches_the_category()
    {
        // Category ids from SeedData.Categories.
        const int nonAlcoholic = 5, spirits = 4;
        foreach (var p in Imported)
        {
            // Alcohol-free drinks may have at most 0.5%; everything else must have more.
            if (p.CategoryId == nonAlcoholic) Assert.True(p.AlcoholPercent <= 0.5m, $"{p.Name} is not alcohol-free");
            else Assert.True(p.AlcoholPercent > 0.5m, $"{p.Name} has no alcohol");
            if (p.CategoryId == spirits) Assert.True(p.AlcoholPercent >= 15m, $"{p.Name} is too weak for spirits");
        }
    }

    [Fact]
    public void Ids_and_barcodes_are_unique()
    {
        // Distinct() removes duplicates; if the count stays the same, there were none.
        Assert.Equal(Imported.Length, Imported.Select(p => p.Id).Distinct().Count());
        Assert.Equal(Imported.Length, Imported.Select(p => p.Barcode).Distinct().Count());
    }

    [Fact]
    public void Every_imported_photo_exists()
    {
        // Find the repository's root folder: start where the test runs and go up
        // one folder at a time until we find the solution file.
        var root = AppContext.BaseDirectory;
        while (root != null && !File.Exists(Path.Combine(root, "BacchusShipping.slnx"))) root = Path.GetDirectoryName(root);
        Assert.NotNull(root);
        foreach (var p in Imported)
        {
            // "/images/products/off/123.jpg" → "<root>/client/public/images/products/off/123.jpg"
            var file = Path.Combine(root, "client", "public", p.ImageUrl.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
            Assert.True(File.Exists(file), $"missing photo for {p.Name}: {file}");
        }
    }
}
