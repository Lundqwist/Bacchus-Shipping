# 10. Testing with xUnit

## What it is

**xUnit** is a test framework for .NET. A test is a method that **arranges** some data, **acts** (calls the code)
and **asserts** the result. `dotnet test` runs them all.

- `[Fact]`: one test.
- `[Theory]` + `[InlineData(...)]`: the same test run once per data line.
- **Unit test:** one function, no database.
- **Integration test:** several parts together, here services with a database.

## Why we used it

- The rules of an alcohol shop (age, prices, stock) must never break silently; tests check them in seconds after
  every change.
- xUnit is the default in .NET templates and what Microsoft's own projects use.
- Test names written as sentences document the rules better than comments.

Alternatives: **NUnit** or **MSTest** (same idea, different attributes), **Jest/Vitest + React Testing Library** for
the client (CRA already includes Jest, but we haven't written client tests), and **Playwright** or **Cypress** for
end-to-end tests in a real browser.

## How we use it

Tests are in [`tests/BacchusShipping.Tests`](../../tests/BacchusShipping.Tests): 42 test methods, 51 test cases
with the theory rows.

| File | Kind | Tests |
|---|---|---|
| [`RulesTests.cs`](../../tests/BacchusShipping.Tests/RulesTests.cs) | Unit | Age (leap days, exactly 20), totals and discounts (öre rounding), campaigns, zones, time slots, spam, languages |
| [`OrderServiceTests.cs`](../../tests/BacchusShipping.Tests/OrderServiceTests.cs) | Integration | Placing, cancelling and reordering orders, stock, the delivery flow and the ID check |
| [`ImportedProductsTests.cs`](../../tests/BacchusShipping.Tests/ImportedProductsTests.cs) | Data | The imported drinks: complete, credited, sensible alcohol, every photo present |

**A theory** (`RulesTests.cs`):

```csharp
[Theory]
[InlineData(2006, 12, 1, 20)] // birthday today counts
[InlineData(2006, 12, 2, 19)] // birthday tomorrow
public void AgeOn_counts_whole_years(int year, int month, int day, int expected) { ... }
```

**A fresh database per test** (`OrderServiceTests.cs`):

```csharp
var options = new DbContextOptionsBuilder<ApplicationDbContext>()
    .UseInMemoryDatabase(Guid.NewGuid().ToString())   // a new, empty database for every test
    .Options;
_db = new ApplicationDbContext(options);
_db.Database.EnsureCreated();                         // adds the seed data
_orders = new OrderService(_db, new FixedClock(Now)); // a clock that always says the same time
```

**Know the limits of InMemory:** it isn't MySQL. It doesn't enforce foreign keys, and database-specific behaviour
isn't tested. A test against a real MySQL server (or SQLite in-memory, which does enforce constraints) catches more.

**Not tested yet:** the controllers over HTTP (`WebApplicationFactory` does that), the React client, and full
browser flows.
