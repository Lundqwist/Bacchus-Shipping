# 2. MySQL

## What it is

**MySQL** is an open-source relational database. It runs locally on macOS, Windows and Linux. The API talks to it
through Oracle's EF Core provider, **`MySql.EntityFrameworkCore`**
([`BacchusShipping.csproj`](../../server/BacchusShipping.csproj)):

```xml
<PackageReference Include="MySql.EntityFrameworkCore" Version="10.0.12" />
<PackageReference Include="Microsoft.EntityFrameworkCore.Design" Version="10.0.12">
```

## Why we used it

- It runs on both Mac and Windows, so every team member can run the whole shop locally (SQL Server Express, which
  we used first, doesn't run on a Mac).
- The MySQL EF Core provider let us keep our C# entities and LINQ queries unchanged; only the provider and the
  migration changed.
- MySQL enforces foreign keys, unique indexes and decimal precision in the database.

Alternatives: SQL Server (Express or in Docker), PostgreSQL (with the Npgsql provider), or SQLite for a
single-file database.

## How we use it

### Install and start MySQL

macOS, with [Homebrew](https://formulae.brew.sh/formula/mysql):

```bash
brew install mysql
brew services start mysql
mysql -u root
```

Windows, in PowerShell. The installer asks for a `root` password and runs MySQL as the `MySQL80` service (start it
in *Services* if it is stopped):

```powershell
winget install Oracle.MySQL
& "C:\Program Files\MySQL\MySQL Server 8.0\bin\mysql.exe" -u root -p
```

At the MySQL prompt, create a database and an app user. Replace the example password with your own:

```sql
CREATE DATABASE bacchus_shipping CHARACTER SET utf8mb4;
CREATE USER 'bacchus_app'@'localhost' IDENTIFIED BY 'YOUR_LOCAL_PASSWORD';
GRANT ALL PRIVILEGES ON bacchus_shipping.* TO 'bacchus_app'@'localhost';
EXIT;
```

### Give the API the connection string

The connection string is **not** in `appsettings.json`
([`appsettings.json`](../../server/appsettings.json)):

```jsonc
// Set ConnectionStrings__DefaultConnection in your environment; do not commit database credentials.
"ConnectionStrings": {
  "DefaultConnection": ""
},
```

Instead each computer keeps its own in .NET **user secrets**, stored outside the repository
(`~/.microsoft/usersecrets` on macOS, `%APPDATA%\Microsoft\UserSecrets` on Windows) and read automatically in
Development. The project file names the secrets store with `<UserSecretsId>bacchus-shipping-server</UserSecretsId>`.
Run this once, from the `server` folder; it is the same command on macOS and Windows:

```bash
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=127.0.0.1;Port=3306;Database=bacchus_shipping;User ID=bacchus_app;Password=YOUR_LOCAL_PASSWORD;"
```

An environment variable works too and wins over the secret. The double underscore maps to the `ConnectionStrings`
section (macOS: `export ConnectionStrings__DefaultConnection='...'`, PowerShell:
`$env:ConnectionStrings__DefaultConnection = '...'`). Production servers use the environment variable.

If neither is set, the API refuses to start and tells you what to run
([`Startup.cs`](../../server/Startup.cs#L65-L90)):

```csharp
var connectionString = Configuration.GetConnectionString("DefaultConnection");
if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException(
        "No database connection string. For local MySQL, in the server folder run: dotnet user-secrets set " +
        "\"ConnectionStrings:DefaultConnection\" \"Server=127.0.0.1;Port=3306;Database=bacchus_shipping;" +
        "User ID=bacchus_app;Password=...;\" (or set the ConnectionStrings__DefaultConnection environment variable).");
}
services.AddDbContext<ApplicationDbContext>(options =>
    options.UseMySQL(connectionString));
```

### The tables

The tables are described in [`docs/schema.dbml`](../schema.dbml) (paste into dbdiagram.io to see the diagram):
Users, Categories, Products, Campaigns, CartItems, DeliveryZones, Addresses, Orders, OrderItems, Deliveries,
PageViews. We never write `CREATE TABLE` by hand: EF Core creates them from C# classes when `dotnet run` starts in
Development (topic 3). The one migration,
[`20261204124346_InitialCreate.cs`](../../server/Migrations/20261204124346_InitialCreate.cs), creates a fresh
schema; it does not copy data from an older SQL Server database.

**Column types worth knowing:**

| Column | MySQL type | Why |
|---|---|---|
| Prices | `decimal(18,2)` | Exact numbers. Never `float` for money: 0.1 + 0.2 isn't exactly 0.3 in floating point |
| `AlcoholPercent` | `decimal(4,1)` | One decimal place |
| Dates and times | `datetime(6)` | Order date, delivery window, campaign start and end |
| `DateOfBirth`, `PageViews.Day` | `date` | No time needed (see the converter below) |
| `IsActive`, `IsFeatured`, `IdChecked` | `tinyint(1)` | MySQL has no real boolean type: 0 = false, 1 = true |
| Texts | `varchar(n)` / `longtext`, `utf8mb4` | `[StringLength(n)]` gives `varchar(n)`, no length gives `longtext`. `utf8mb4` supports å, ä and ö |

**A MySQL detail: `DateOnly`.** The MySQL driver returns a `date` column as a `DateTime` and can't read it as a C#
`DateOnly`. So the `DbContext` tells EF Core to convert every `DateOnly` itself, while keeping the column `date`
([`ApplicationDbContext.cs`](../../server/Models/ApplicationDbContext.cs#L39-L53)):

```csharp
protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
{
    configurationBuilder.Properties<DateOnly>()
        .HaveConversion<DateOnlyToDateTimeConverter>()
        .HaveColumnType("date");
}

/// <summary>Turns a DateOnly into a DateTime at midnight for MySQL, and back again when reading.</summary>
private sealed class DateOnlyToDateTimeConverter : ValueConverter<DateOnly, DateTime>
{
    public DateOnlyToDateTimeConverter()
        : base(d => d.ToDateTime(TimeOnly.MinValue), d => DateOnly.FromDateTime(d))
    {
    }
}
```

**Looking inside the database** while the shop runs:

```sql
USE bacchus_shipping;
SHOW TABLES;
SELECT Id, Name, Price, Stock FROM Products WHERE IsFeatured = 1;
SELECT * FROM __EFMigrationsHistory;   -- which migrations EF Core has applied
```
