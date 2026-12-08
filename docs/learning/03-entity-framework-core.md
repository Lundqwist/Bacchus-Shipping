# 3. Entity Framework Core

## What it is

**EF Core** is an **ORM** (object-relational mapper): you work with C# classes and LINQ, and EF Core writes the SQL.
We use it **code-first**: the C# classes are the truth, and EF Core generates **migrations** that change the
database to match them.

## Why we used it

- **No hand-written SQL** for everyday work: `db.Products.Where(p => p.IsActive)` is checked by the compiler, SQL
  strings aren't.
- **Migrations** keep every developer's database (and the production one) in step with the code, with history.
- **Switching database is cheap:** moving from SQL Server to MySQL meant a new provider package, one line in
  `Startup.cs`, a `DateOnly` converter and a regenerated migration. No query changed.
- **Built-in protection** against SQL injection (parameters), plus concurrency checks and transactions.
- **Easy to test:** the tests swap MySQL for an in-memory database (topic 10).

Alternatives: **Dapper** (you write the SQL, it maps results to objects: faster and more control, more code),
plain **ADO.NET** (`MySqlConnection`, `MySqlCommand`), or **database-first** EF (generate classes from an existing
database).

## How we use it

### Entities: one class per table

Plain classes in [`Entities.cs`](../../server/Models/Entities.cs). One property per column; attributes add rules;
a pair like `CategoryId` + `Category` is a foreign key plus a **navigation property**
([`Entities.cs`](../../server/Models/Entities.cs#L63-L119), shortened):

```csharp
public class Product
{
    [Key]
    public int Id { get; set; }

    // Which category the drink belongs to.
    public int CategoryId { get; set; }
    public Category Category { get; set; }

    [Required, StringLength(200)]
    public string Name { get; set; }

    public decimal Price { get; set; }

    [ConcurrencyCheck]
    public int Stock { get; set; }

    // Hidden products (false) are not shown in the shop, but stay in the database for old orders.
    public bool IsActive { get; set; } = true;

    /// <summary>Shown under "Christmas favourites" on the shop's home page. Only admins can change it.</summary>
    public bool IsFeatured { get; set; }
    ...
}
```

### The `DbContext`: one `DbSet` per table

[`ApplicationDbContext.cs`](../../server/Models/ApplicationDbContext.cs#L21-L32):

```csharp
public DbSet<User> Users { get; set; }
public DbSet<Category> Categories { get; set; }
public DbSet<Product> Products { get; set; }
...
public DbSet<PageView> PageViews { get; set; }
```

`OnModelCreating` configures what attributes can't say: decimal precision, indexes and what happens on delete
([`ApplicationDbContext.cs`](../../server/Models/ApplicationDbContext.cs#L59-L104)):

```csharp
modelBuilder.Entity<Product>().Property(p => p.Price).HasPrecision(18, 2);
modelBuilder.Entity<User>().HasIndex(u => u.Username).IsUnique();
modelBuilder.Entity<PageView>().HasIndex(p => new { p.Day, p.Path }).IsUnique();

modelBuilder.Entity<Order>().HasOne(o => o.Campaign).WithMany().HasForeignKey(o => o.CampaignId).OnDelete(DeleteBehavior.SetNull);
modelBuilder.Entity<Order>().HasMany(o => o.Items).WithOne(i => i.Order).HasForeignKey(i => i.OrderId).OnDelete(DeleteBehavior.Cascade);
modelBuilder.Entity<OrderItem>().HasOne(i => i.Product).WithMany().HasForeignKey(i => i.ProductId).OnDelete(DeleteBehavior.Restrict);
```

- `Cascade`: deleting an order deletes its items.
- `Restrict`: a product that is in an order can't be deleted. That's why old products are hidden with
  `IsActive = false` instead of deleted.
- `SetNull`: deleting a campaign keeps its orders but clears the link.

`ConfigureConventions` adds the `DateOnly` → `date` converter that MySQL needs (topic 2).

### Registration: one `DbContext` per request

In [`Startup.ConfigureServices`](../../server/Startup.cs#L73-L94):

```csharp
services.AddDbContext<ApplicationDbContext>(options =>
    options.UseMySQL(connectionString));
```

With `Database:Provider` set to `SqlServer` (the Azure demo), the same spot registers `SqlServerDbContext` instead:
`AddDbContext<ApplicationDbContext, SqlServerDbContext>` means code that asks for `ApplicationDbContext` gets the
SQL Server subclass, which uses `UseSqlServer` with retries for a database that is waking up.

`AddDbContext` registers it as **scoped**: one `DbContext` per web request, handed to controllers and services
through their constructors (topic 4).

### Migrations

[`server/Migrations`](../../server/Migrations) holds one migration, `InitialCreate`, generated for MySQL, plus the
`ApplicationDbContextModelSnapshot` that EF Core compares against next time. The Azure demo runs on SQL Server, which
needs its own migrations: they are in `server/Migrations/SqlServer`, owned by `SqlServerDbContext`
([docs/azure.md](../azure.md#two-sets-of-migrations)). In Development, and on a server with
`Database:MigrateOnStartup` on, [`Program.cs`](../../server/Program.cs#L26-L45) applies any missing migrations at
start, so the database is always up to date:

```csharp
if (env.IsDevelopment() || config.GetValue<bool>("Database:MigrateOnStartup"))
{
    using (var scope = host.Services.CreateScope())
    {
        await scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().Database.MigrateAsync();
    }
}
if (env.IsDevelopment() || config.GetValue<bool>("Shop:DemoAccounts"))
{
    await DemoAccounts.SeedAsync(host.Services);
}
```

When you change an entity or `OnModelCreating`, make a new migration from the `server` folder. There are two
contexts now, so name the MySQL one, and add the SQL Server migration too (command in
[docs/azure.md](../azure.md#two-sets-of-migrations)):

```bash
dotnet ef migrations add AddSomething --context ApplicationDbContext
dotnet ef database update --context ApplicationDbContext      # or just dotnet run in Development
```

### Seed data

[`SeedData.cs`](../../server/Models/SeedData.cs#L217-L224) puts categories, drinks, campaigns and delivery zones into
the migration with `HasData`:

```csharp
public static void Apply(ModelBuilder modelBuilder)
{
    modelBuilder.Entity<Category>().HasData(Categories);
    modelBuilder.Entity<Product>().HasData(Products);
    modelBuilder.Entity<Product>().HasData(ImportedProducts);
    modelBuilder.Entity<Campaign>().HasData(Campaigns);
    modelBuilder.Entity<DeliveryZone>().HasData(DeliveryZones);
}
```

`ImportedProducts` are the real drinks from Open Food Facts, read from a JSON file **embedded** in the program
(topic 11). Four of them start on the *Christmas favourites* list:

```csharp
public static readonly int[] DefaultFavourites = { 6005, 6028, 6039, 6053 };
```

### Querying with LINQ

`Include` loads linked rows; nothing runs until `ToListAsync()`
([`OrderService.cs`](../../server/Services/OrderService.cs#L78-L79)):

```csharp
private Task<List<CartItem>> LoadCart(int userId) =>
    _db.CartItems.Include(c => c.Product).Where(c => c.UserId == userId).OrderBy(c => c.Id).ToListAsync();
```

When an order page needs many tables at once, `AsSplitQuery()` asks for several small SQL queries instead of one
huge join ([`CustomerControllers.cs`](../../server/Controllers/CustomerControllers.cs#L23-L29)):

```csharp
public static IQueryable<Order> WithDetails(this IQueryable<Order> orders) =>
    orders.Include(o => o.Items).ThenInclude(i => i.Product)
          .Include(o => o.Address).ThenInclude(a => a.DeliveryZone)
          .Include(o => o.Campaign)
          .Include(o => o.Delivery).ThenInclude(d => d.Driver)
          .Include(o => o.User)
          .AsSplitQuery();
```

### Optimistic concurrency on stock

`[ConcurrencyCheck]` on `Product.Stock` makes EF Core add `WHERE Stock = <the value I read>` to the `UPDATE`. If
someone else bought the bottle in between, no row matches, EF throws `DbUpdateConcurrencyException`, and
[`OrderService.PlaceOrder`](../../server/Services/OrderService.cs#L211-L221) turns it into a message the customer
can read:

```csharp
// All the changes above are saved together in one go: either everything is saved or nothing is.
try
{
    await _db.SaveChangesAsync();
}
catch (DbUpdateConcurrencyException)
{
    // Someone else bought the same product in the meantime (Stock is a concurrency token).
    throw new ShopException(Text.T("Stock changed while you were checking out. Please review your cart and try again."), StatusCodes.Status409Conflict);
}
```

### Snapshots

`OrderItems.UnitPrice` and `Orders.Total` copy the price at checkout, so a later price change doesn't change old
receipts ([`OrderService.cs`](../../server/Services/OrderService.cs#L200-L201)):

```csharp
// Prices come from the product table at checkout, never from the client.
Items = cart.Select(c => new OrderItem { ProductId = c.ProductId, Quantity = c.Quantity, UnitPrice = c.Product.Price }).ToList(),
```
