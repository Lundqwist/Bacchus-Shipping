# 10. Testing with xUnit

## What it is

**xUnit** is a test framework for .NET. A test is a method that **arranges** some data, **acts** (calls the code)
and **asserts** the result. `dotnet test` from the repository root runs them all.

- `[Fact]`: one test.
- `[Theory]` + `[InlineData(...)]`: the same test run once per data line.
- **Unit test:** one function, no database.
- **Integration test:** several parts together, here services and controllers with a database.

The test project ([`BacchusShipping.Tests.csproj`](../../tests/BacchusShipping.Tests/BacchusShipping.Tests.csproj))
references the server project and adds xUnit and EF Core's in-memory provider:

```xml
<PackageReference Include="Microsoft.EntityFrameworkCore.InMemory" Version="10.0.12" />
<PackageReference Include="xunit" Version="2.9.3" />
...
<ProjectReference Include="..\..\server\BacchusShipping.csproj" />
```

## Why we used it

- The rules of an alcohol shop (age, prices, stock) must never break silently; tests check them in seconds after
  every change.
- xUnit is the default in .NET templates and what Microsoft's own projects use.
- Test names written as sentences document the rules better than comments.

Alternatives: **NUnit** or **MSTest** (same idea, different attributes), **Jest/Vitest + React Testing Library** for
the client (CRA already includes Jest, but we haven't written client tests), and **Playwright** or **Cypress** for
end-to-end tests in a real browser.

## How we use it

Tests are in [`tests/BacchusShipping.Tests`](../../tests/BacchusShipping.Tests): **57 test cases**, all passing
(`Passed: 57`).

| File | Kind | Test classes and what they check |
|---|---|---|
| [`RulesTests.cs`](../../tests/BacchusShipping.Tests/RulesTests.cs) | Unit | `AgeRulesTests` (leap days, exactly 20), `PricingRulesTests` (öre rounding), `CampaignRulesTests`, `ZoneRulesTests`, `TimeSlotsTests`, `SpamGuardTests`, `LanguageTests` |
| [`OrderServiceTests.cs`](../../tests/BacchusShipping.Tests/OrderServiceTests.cs) | Integration | Placing, cancelling and reordering orders, stock, the delivery flow and the ID check |
| [`FavouritesTests.cs`](../../tests/BacchusShipping.Tests/FavouritesTests.cs) | Integration | The *Christmas favourites* list: the starting four, admin add/remove, edits keep it, admin-only |
| [`ImportedProductsTests.cs`](../../tests/BacchusShipping.Tests/ImportedProductsTests.cs) | Data | The imported drinks: complete, credited, sensible alcohol, every photo present |
| [`AdminAccountStatusTests.cs`](../../tests/BacchusShipping.Tests/AdminAccountStatusTests.cs) | Integration | Underage and refused-delivery account information; account status remains unchanged |

### A theory

[`RulesTests.cs`](../../tests/BacchusShipping.Tests/RulesTests.cs#L17-L29):

```csharp
public class AgeRulesTests
{
    // A fixed "today", so the tests give the same result whatever day they are run.
    private static readonly DateOnly Today = new(2026, 12, 1);

    // Each InlineData is: year, month, day of birth, and the age we expect on Today.
    [Theory]
    [InlineData(2006, 12, 1, 20)] // birthday today counts
    [InlineData(2006, 12, 2, 19)] // birthday tomorrow
    [InlineData(2006, 11, 30, 20)]
    [InlineData(1990, 6, 15, 36)]
    public void AgeOn_counts_whole_years(int y, int m, int d, int expected) =>
        Assert.Equal(expected, AgeRules.AgeOn(new DateOnly(y, m, d), Today));
```

### A fake clock

`OrderService` asks for a `TimeProvider` (topic 5), so the tests can choose "now"
([`OrderServiceTests.cs`](../../tests/BacchusShipping.Tests/OrderServiceTests.cs#L15-L22)):

```csharp
internal sealed class FixedClock : TimeProvider
{
    private readonly DateTimeOffset _now;
    public FixedClock(DateTime now) => _now = new DateTimeOffset(now, TimeSpan.Zero);
    public override DateTimeOffset GetUtcNow() => _now;
    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
}
```

### A fresh database per test

xUnit creates a new instance of the test class for every test, so the constructor runs before each one
([`OrderServiceTests.cs`](../../tests/BacchusShipping.Tests/OrderServiceTests.cs#L38-L62), shortened):

```csharp
// 1 Dec 2026 08:00: "Christmas Cheer" (10 %) is running; the first slot is 10:00.
private static readonly DateTime Now = new(2026, 12, 1, 8, 0, 0);

public OrderServiceTests()
{
    // A new database name (a random Guid) for every test, so tests never see each other's data.
    var options = new DbContextOptionsBuilder<ApplicationDbContext>()
        .UseInMemoryDatabase(Guid.NewGuid().ToString())
        .Options;
    _db = new ApplicationDbContext(options);
    _db.Database.EnsureCreated(); // adds the seeded drinks, campaigns and zones
    ...
    _orders = new OrderService(_db, new FixedClock(Now));
}
```

### An integration test

([`OrderServiceTests.cs`](../../tests/BacchusShipping.Tests/OrderServiceTests.cs#L104-L114)):

```csharp
[Fact]
public async Task Prices_come_from_the_product_not_the_cart()
{
    AddToCart(2001, 2);
    _db.CartItems.Single().Price = 1m; // stale or tampered cart price
    _db.SaveChanges();

    var order = await _orders.PlaceOrder(_customer.Id, Checkout(), MinimumAge);

    Assert.Equal(159m, order.Items.Single().UnitPrice);
}
```

Expected errors are checked with `Assert.ThrowsAsync`:

```csharp
var error = await Assert.ThrowsAsync<ShopException>(() => _orders.PlaceOrder(_customer.Id, Checkout(), MinimumAge));
Assert.Contains("minimum", error.Message);
```

### Testing a controller and its attributes

[`FavouritesTests.cs`](../../tests/BacchusShipping.Tests/FavouritesTests.cs) creates a `ProductsController` directly
and calls its methods; `[Authorize]` isn't run that way, so a separate test reads the attribute with reflection:

```csharp
[Fact]
public async Task An_admin_can_add_and_remove_a_favourite()
{
    const int absolut = 6054;
    Assert.IsType<NoContentResult>(await _products.SetFeatured(absolut, new FeaturedRequest { Featured = true }));
    Assert.True((await _db.Products.FindAsync(absolut))!.IsFeatured);
    ...
}

[Fact]
public void Only_admins_may_change_the_favourites()
{
    var method = typeof(ProductsController).GetMethod(nameof(ProductsController.SetFeatured))!;
    var authorize = method.GetCustomAttribute<AuthorizeAttribute>();
    Assert.NotNull(authorize);
    Assert.Equal(Roles.Admin, authorize.Roles);
}
```

### Know the limits of InMemory

The in-memory provider isn't MySQL. It doesn't enforce foreign keys or column lengths, never runs real SQL, and
doesn't store anything in a MySQL `date` or `decimal(18,2)` column. A test against a real MySQL server (for example in Docker with Testcontainers) or SQLite in-memory (which does enforce constraints)
catches more.

**Not tested yet:** the controllers over real HTTP (`WebApplicationFactory` does that), the React client, and full
browser flows.

### Running the tests

```bash
dotnet test                                   # everything
dotnet test --filter "FullyQualifiedName~AgeRulesTests"   # one class
```

The tests need no MySQL server and no user secrets.
