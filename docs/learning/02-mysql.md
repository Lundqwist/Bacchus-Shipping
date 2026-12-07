# 2. MySQL

## What it is

**MySQL** is an open-source relational database. It runs locally on macOS, Windows, and Linux. On a Mac, install it
with [Homebrew](https://formulae.brew.sh/formula/mysql) and manage the service with `brew services`.

## Why we used it

- It runs locally on a Mac without a Windows SQL Server installation.
- The MySQL EF Core provider lets the app keep using its existing C# entities and LINQ queries.
- MySQL enforces foreign keys, unique indexes and decimal precision in the database.

## How we use it

Install and start MySQL on macOS:

```bash
brew install mysql
brew services start mysql
mysql -u root
```

Or on Windows, in PowerShell. The installer asks for a `root` password and runs MySQL as the `MySQL80` service
(start it in *Services* if it is stopped):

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

These MySQL migrations create a fresh schema; they do not copy existing data from a SQL Server database. Back up and
plan a separate data migration first if you need to keep data from an existing SQL Server database.

Give the API its connection string with .NET **user secrets**. They are saved per computer outside the repository
(`~/.microsoft/usersecrets` on macOS, `%APPDATA%\Microsoft\UserSecrets` on Windows) and read automatically in
Development. Run this once, from the `server` folder; it is the same command on macOS and Windows:

```bash
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=127.0.0.1;Port=3306;Database=bacchus_shipping;User ID=bacchus_app;Password=YOUR_LOCAL_PASSWORD;"
```

An environment variable works too and overrides the secret. The double underscore maps to the `ConnectionStrings`
section in configuration (macOS: `export ConnectionStrings__DefaultConnection='...'`, PowerShell:
`$env:ConnectionStrings__DefaultConnection = '...'`). Production servers use the environment variable.

The connection string is intentionally not stored in `appsettings.json`; never commit database passwords.

**The tables** are described in [`docs/schema.dbml`](../schema.dbml) (paste into dbdiagram.io to see the diagram):
Users, Categories, Products, Campaigns, CartItems, DeliveryZones, Addresses, Orders, OrderItems, Deliveries,
PageViews. We never write `CREATE TABLE` by hand: EF Core creates them from C# classes (topic 3).

**Column types worth knowing:**

| Column | SQL type | Why |
|---|---|---|
| Prices | `decimal(18,2)` | Exact numbers. Never `float` for money: 0.1 + 0.2 isn't exactly 0.3 in floating point |
| `AlcoholPercent` | `decimal(4,1)` | One decimal place |
| Dates | `datetime(6)`, `date` | `date` for date of birth (no time needed) |
| Texts | `varchar` / `text` with `utf8mb4` | Supports Swedish characters such as å, ä and ö |
