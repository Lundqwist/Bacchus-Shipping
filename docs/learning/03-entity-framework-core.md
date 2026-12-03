# 3. Entity Framework Core

## What it is

**EF Core** is an **ORM** (object-relational mapper): you work with C# classes and LINQ, and EF Core writes the SQL.
We use it **code-first**: the C# classes are the truth, and EF Core generates **migrations** that change the
database to match them.

## Why we used it

- **No hand-written SQL** for everyday work: `db.Products.Where(p => p.IsActive)` is checked by the compiler, SQL
  strings aren't.
- **Migrations** keep every developer's database (and the production one) in step with the code, with history.
- **Built-in protection** against SQL injection (parameters), plus concurrency checks and transactions.
- **Easy to test:** the tests swap SQL Server for an in-memory database (topic 10).

Alternatives: **Dapper** (you write the SQL, it maps results to objects: faster and more control, more code),
plain **ADO.NET** (`SqlConnection`, `SqlCommand`), or **database-first** EF (generate classes from an existing
database).

## How we use it

**Entities** are plain classes in [`server/Models/Entities.cs`](../../server/Models/Entities.cs): one class per
table, one property per column. Navigation properties (`Order.Items`, `Product.Category`) are the relationships.

**The `DbContext`** ([`ApplicationDbContext.cs`](../../server/Models/ApplicationDbContext.cs)) has one `DbSet` per
table and configures what attributes can't say, in `OnModelCreating`:

```csharp
modelBuilder.Entity<Product>().Property(p => p.Price).HasPrecision(18, 2);
modelBuilder.Entity<User>().HasIndex(u => u.Username).IsUnique();
modelBuilder.Entity<Order>().HasMany(o => o.Items).WithOne(i => i.Order)
    .HasForeignKey(i => i.OrderId).OnDelete(DeleteBehavior.Cascade);
modelBuilder.Entity<OrderItem>().HasOne(i => i.Product).WithMany()
    .HasForeignKey(i => i.ProductId).OnDelete(DeleteBehavior.Restrict);
```

`Cascade`: deleting an order deletes its items. `Restrict`: a product that is in an order can't be deleted.
That's why old products are hidden with `IsActive = false` instead of deleted.

**Registered** in `Startup.ConfigureServices` with `services.AddDbContext<ApplicationDbContext>(o => o.UseSqlServer(...))`.
It's **scoped**: one `DbContext` per web request, handed to controllers and services through their constructors.

**Migrations** in [`server/Migrations`](../../server/Migrations): `InitialCreate` → `SwedishTexts` (the `NameSv`,
`DescriptionSv` columns) → `OpenFoodFactsProducts` (the imported drinks). In Development, `Program.cs` runs
`Database.MigrateAsync()` at start, so the database is always up to date.

**Seed data** ([`SeedData.cs`](../../server/Models/SeedData.cs)): `HasData(...)` puts categories, products,
campaigns and delivery zones into the migrations. The imported drinks are read from an embedded JSON file.

**Optimistic concurrency** on stock ([`Entities.cs`](../../server/Models/Entities.cs)):

```csharp
[ConcurrencyCheck]
public int Stock { get; set; }
```

EF Core adds `WHERE Stock = <the value I read>` to the `UPDATE`. If someone else bought the bottle in between, no
row matches, EF throws `DbUpdateConcurrencyException`, and [`OrderService.cs`](../../server/Services/OrderService.cs)
turns that into "someone just bought the last one".

**Snapshots:** `OrderItems.UnitPrice` and `Orders.Total` copy the price at checkout, so a later price change
doesn't change old receipts.
