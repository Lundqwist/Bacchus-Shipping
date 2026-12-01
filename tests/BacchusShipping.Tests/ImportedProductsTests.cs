using BacchusShipping.Models;

namespace BacchusShipping.Tests;

/// <summary>The real drinks imported from Open Food Facts (server/Data/openfoodfacts-products.json).</summary>
public class ImportedProductsTests
{
    private static readonly Product[] Imported = SeedData.ImportedProducts;

    [Fact]
    public void Every_category_has_imported_drinks()
    {
        Assert.True(Imported.Length >= 50, $"only {Imported.Length} imported drinks");
        foreach (var category in SeedData.Categories)
        {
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
            Assert.StartsWith("https://world.openfoodfacts.org/product/", p.SourceUrl);
            Assert.True(p.Price > 0 && p.VolumeMl > 0, $"{p.Name}: price or volume missing");
            Assert.True(p.IsActive);
        }
    }

    [Fact]
    public void Alcohol_matches_the_category()
    {
        const int nonAlcoholic = 5, spirits = 4;
        foreach (var p in Imported)
        {
            if (p.CategoryId == nonAlcoholic) Assert.True(p.AlcoholPercent <= 0.5m, $"{p.Name} is not alcohol-free");
            else Assert.True(p.AlcoholPercent > 0.5m, $"{p.Name} has no alcohol");
            if (p.CategoryId == spirits) Assert.True(p.AlcoholPercent >= 15m, $"{p.Name} is too weak for spirits");
        }
    }

    [Fact]
    public void Ids_and_barcodes_are_unique()
    {
        Assert.Equal(Imported.Length, Imported.Select(p => p.Id).Distinct().Count());
        Assert.Equal(Imported.Length, Imported.Select(p => p.Barcode).Distinct().Count());
    }

    [Fact]
    public void Every_imported_photo_exists()
    {
        var root = AppContext.BaseDirectory;
        while (root != null && !File.Exists(Path.Combine(root, "BacchusShipping.slnx"))) root = Path.GetDirectoryName(root);
        Assert.NotNull(root);
        foreach (var p in Imported)
        {
            var file = Path.Combine(root, "client", "public", p.ImageUrl.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
            Assert.True(File.Exists(file), $"missing photo for {p.Name}: {file}");
        }
    }
}
