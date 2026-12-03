// Tests for the "Christmas favourites" list on the shop's home page: which drinks start on it,
// and that only an admin's own call (not the normal product edit) changes it.
using System.Reflection;
using BacchusShipping.Controllers;
using BacchusShipping.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BacchusShipping.Tests;

public class FavouritesTests
{
    private readonly ApplicationDbContext _db;
    private readonly ProductsController _products;

    // Runs before every test: a fresh in-memory database with the seeded drinks (see OrderServiceTests).
    public FavouritesTests()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        _db = new ApplicationDbContext(options);
        _db.Database.EnsureCreated();
        _products = new ProductsController(_db);
    }

    [Fact]
    public void A_new_database_starts_with_four_visible_favourites()
    {
        var favourites = _db.Products.Where(p => p.IsFeatured).ToList();
        Assert.Equal(SeedData.DefaultFavourites.OrderBy(id => id), favourites.Select(p => p.Id).OrderBy(id => id));
        // A hidden favourite would never reach the home page.
        Assert.All(favourites, p => Assert.True(p.IsActive, $"{p.Name} is a favourite but hidden"));
    }

    [Fact]
    public async Task An_admin_can_add_and_remove_a_favourite()
    {
        const int absolut = 6054;
        Assert.IsType<NoContentResult>(await _products.SetFeatured(absolut, new FeaturedRequest { Featured = true }));
        Assert.True((await _db.Products.FindAsync(absolut))!.IsFeatured);

        Assert.IsType<NoContentResult>(await _products.SetFeatured(absolut, new FeaturedRequest { Featured = false }));
        Assert.False((await _db.Products.FindAsync(absolut))!.IsFeatured);
    }

    [Fact]
    public async Task An_unknown_product_is_not_found()
    {
        Assert.IsType<NotFoundObjectResult>(await _products.SetFeatured(99999, new FeaturedRequest { Featured = true }));
    }

    [Fact]
    public async Task Editing_a_product_keeps_it_a_favourite()
    {
        // Distributors may edit products, but the edit form has no favourite field, so it must not change it.
        var p = (await _db.Products.FindAsync(SeedData.DefaultFavourites[0]))!;
        var request = new ProductRequest
        {
            CategoryId = p.CategoryId, Name = p.Name, Brand = p.Brand, Description = p.Description,
            DescriptionSv = p.DescriptionSv, Price = p.Price + 10, ImageUrl = p.ImageUrl,
            AlcoholPercent = p.AlcoholPercent, VolumeMl = p.VolumeMl, Stock = p.Stock, IsActive = p.IsActive,
        };

        Assert.IsType<NoContentResult>(await _products.PutProduct(p.Id, request));
        Assert.True((await _db.Products.FindAsync(p.Id))!.IsFeatured);
    }

    [Fact]
    public void Only_admins_may_change_the_favourites()
    {
        // The [Authorize(Roles = ...)] on the method is what stops distributors and customers; check it is there.
        var method = typeof(ProductsController).GetMethod(nameof(ProductsController.SetFeatured))!;
        var authorize = method.GetCustomAttribute<AuthorizeAttribute>();
        Assert.NotNull(authorize);
        Assert.Equal(Roles.Admin, authorize.Roles);
    }
}
