# 2. SQL Server Express

## What it is

**SQL Server** is Microsoft's relational database. **Express** is its free edition: the same engine and the same
T-SQL language as the paid editions, with limits (a database can be at most 10 GB, and it uses a limited amount of
CPU and memory). It runs as a Windows service; we manage it with **SSMS** (SQL Server Management Studio).

## Why we used it

- **Free**, and the same product companies run in production, so what we learn carries over to work.
- **Best support in EF Core:** the SQL Server provider is Microsoft's own, and the most tested.
- **Windows sign-in** (`Trusted_Connection=True`): no database password in our files at all.
- **Real database rules:** foreign keys, unique indexes, `decimal` precision and concurrency checks are enforced
  by the database, not only by our code.
- Our template and the course used it.

Alternatives: **SQLite** (one file, no server; great for small apps and tests, weaker types and concurrency),
**PostgreSQL** or **MySQL/MariaDB** (free, open source, run on Linux; lundqwist.se uses MariaDB), or **LocalDB**
(a lighter SQL Server for development only).

## How we use it

**The connection string** in [`server/appsettings.json`](../../server/appsettings.json):

```json
"DefaultConnection": "Server=.\\SQLEXPRESS;Database=BacchusShipping;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True"
```

| Part | Meaning |
|---|---|
| `Server=.\SQLEXPRESS` | This computer (`.`), instance named `SQLEXPRESS` |
| `Database=BacchusShipping` | Created by EF Core migrations if missing |
| `Trusted_Connection=True` | Sign in as the Windows user running the API |
| `MultipleActiveResultSets=true` | Allows more than one open query on one connection |
| `TrustServerCertificate=True` | Accept the local server's self-made certificate (fine locally, not for a real server) |

In production the connection string comes from the environment variable `ConnectionStrings__DefaultConnection`
instead (the `__` means "inside the section"), so the server's password never goes into git.

**The tables** are described in [`docs/schema.dbml`](../schema.dbml) (paste into dbdiagram.io to see the diagram):
Users, Categories, Products, Campaigns, CartItems, DeliveryZones, Addresses, Orders, OrderItems, Deliveries,
PageViews. We never write `CREATE TABLE` by hand: EF Core creates them from C# classes (topic 3).

**Column types worth knowing:**

| Column | SQL type | Why |
|---|---|---|
| Prices | `decimal(18,2)` | Exact numbers. Never `float` for money: 0.1 + 0.2 isn't exactly 0.3 in floating point |
| `AlcoholPercent` | `decimal(4,1)` | 0.0–999.9, one decimal |
| Dates | `datetime2`, `date` | `date` for date of birth (no time needed) |
| Texts | `nvarchar(n)` | `n` = Unicode, so å, ä, ö work |
