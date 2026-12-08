# The Azure demo

The live demo runs at **https://bacchus-shipping.azurewebsites.net** on Azure's free tiers: App Service (F1) for the
site and the API, Azure SQL Database (free offer) for the data. All data there is made up, and the demo accounts
are switched on so visitors can try every role.

## Links

| What | URL |
|---|---|
| Live site | https://bacchus-shipping.azurewebsites.net |
| Deploy runs (GitHub Actions) | https://github.com/Lundqwist/Bacchus-Shipping/actions |
| Web app in the Azure Portal (settings, log stream, restart) | https://portal.azure.com/#@521e7f4f-502a-4a3c-8917-f7b5a7d294ad/resource/subscriptions/d7f67b36-e2b2-41b0-809c-d3b720e2232b/resourceGroups/rg-bacchus-shipping/providers/Microsoft.Web/sites/bacchus-shipping |
| Resource group in the Azure Portal (everything) | https://portal.azure.com/#@521e7f4f-502a-4a3c-8917-f7b5a7d294ad/resource/subscriptions/d7f67b36-e2b2-41b0-809c-d3b720e2232b/resourceGroups/rg-bacchus-shipping |

The Portal pages open only for accounts that have been given access to the Azure subscription (ask Bjarne).

## What runs where

| Resource | Name | Tier | Cost |
|---|---|---|---|
| Resource group | `rg-bacchus-shipping` (Sweden Central) | | |
| App Service plan | `plan-bacchus-free` | F1 (Linux, free) | 0 |
| Web app | `bacchus-shipping` | .NET 10 on Linux, HTTPS only, FTP off, TLS 1.2+ | 0 |
| SQL server | `bacchus-sql-lq` | Microsoft Entra sign-in only (no SQL passwords) | 0 |
| SQL database | `bacchus` | Serverless GP Gen5 2 vCores, **free offer** | 0 |

**Why it stays free:**

- The database uses the Azure SQL free offer (100,000 vCore seconds, 32 GB data and 32 GB backups a month, for the
  life of the subscription) with `--free-limit-exhaustion-behavior AutoPause`: when the month's allowance runs out,
  the database **pauses until the next month** instead of billing. Backups are locally redundant.
- F1 is the free App Service tier: 60 CPU minutes a day, 1 GB of memory, no custom-domain TLS, no "always on". The app
  sleeps when nobody visits.
- No Application Insights, Log Analytics, Defender or deployment slots (all paid or metered).
- A subscription budget `any-cost-alert` (1 per month) emails the subscription owner on any actual or forecast cost.

**Side effects of the free tiers:** the first visit after a quiet spell is slow (up to a minute) while the app starts
and the database resumes. The API retries database connections while it wakes up (`EnableRetryOnFailure` in
`Startup.cs`).

## How the app is set up for Azure

The same code runs locally on MySQL and on Azure on SQL Server. The settings that differ live in the web app's
configuration in Azure (Portal → the web app → Settings → Environment variables), never in the repository:

| Setting | Value on Azure | Effect |
|---|---|---|
| `Database__Provider` | `SqlServer` | Use SQL Server and the migrations in `server/Migrations/SqlServer` (default is `MySql`) |
| `Database__MigrateOnStartup` | `true` | Apply new migrations when the app starts (Production otherwise never migrates) |
| `Shop__DemoAccounts` | `true` | Create the demo accounts and show them on the login page (otherwise Development only) |
| `Shop__BaseUrl` | `https://bacchus-shipping.azurewebsites.net` | Sitemap and robots.txt |
| Connection string `DefaultConnection` (type SQLAzure) | `Server=tcp:bacchus-sql-lq.database.windows.net,1433;Database=bacchus;Authentication=Active Directory Managed Identity;Encrypt=True;Connect Timeout=90;` | No password: the web app signs in to the database with its own **managed identity** |

The managed identity is a database user made once with:

```sql
CREATE USER [bacchus-shipping] FROM EXTERNAL PROVIDER;
ALTER ROLE db_datareader ADD MEMBER [bacchus-shipping];
ALTER ROLE db_datawriter ADD MEMBER [bacchus-shipping];
ALTER ROLE db_ddladmin ADD MEMBER [bacchus-shipping];   -- so it can run the migrations
```

### Two sets of migrations

MySQL and SQL Server need different migrations, and EF Core keeps one set per `DbContext` class. So
`SqlServerDbContext` (an empty subclass of `ApplicationDbContext`) owns the SQL Server set in
`server/Migrations/SqlServer`; the rest of the code keeps asking for `ApplicationDbContext`. After a model change, add
the migration to **both** sets, from the `server` folder:

```powershell
dotnet ef migrations add AddSomething --context ApplicationDbContext

$env:Database__Provider = 'SqlServer'
$env:ConnectionStrings__DefaultConnection = 'Server=design-time;Database=x;'   # not used, but must not be empty
dotnet ef migrations add AddSomething --context SqlServerDbContext --output-dir Migrations/SqlServer --namespace BacchusShipping.Migrations.SqlServer
```

(EF may put the new `SqlServerDbContextModelSnapshot.cs` in `server/BacchusShipping/Migrations/SqlServer`; move it to
`server/Migrations/SqlServer`.)

## Deploying

### Automatically, from GitHub (the normal way)

Every push to `main` (a merged pull request, for example) runs
[`.github/workflows/deploy-azure.yml`](../.github/workflows/deploy-azure.yml): it runs the tests, builds the client,
publishes the API for `linux-x64` and deploys it. Follow it under the repository's **Actions** tab; it can also be
started there with **Run workflow** (from `main`). If a step fails, nothing is deployed and the site keeps its
previous version. The app migrates the database itself on start.

How GitHub gets in, without any secret stored in GitHub:

| Piece | Value |
|---|---|
| Entra app registration | `github-bacchus-shipping-deploy` (client ID in the repository variable `AZURE_CLIENT_ID`) |
| Federated credential | `github-main`: trusts tokens for `repo:Lundqwist@5858467/Bacchus-Shipping@1479360580:ref:refs/heads/main` only |
| Role | **Website Contributor** on the web app `bacchus-shipping` only |
| Repository variables | `AZURE_CLIENT_ID`, `AZURE_TENANT_ID`, `AZURE_SUBSCRIPTION_ID` (Settings → Secrets and variables → Actions → Variables; IDs, not secrets) |

Workflows on other branches, forks and pull requests can't deploy: their tokens name another ref. Don't add an
`environment:` to the job without adding a matching federated credential, since it changes the token's subject.

### By hand, from your own computer

Needs the Azure CLI (`winget install Microsoft.AzureCLI`), signed in with `az login`:

```powershell
.\scripts\deploy-azure.ps1
```

It deploys the working folder as it is (uncommitted changes too), so use it for trying something out; the next push
to `main` replaces it. It builds the client, publishes the API for `linux-x64`, zips it with `tar` (Windows
PowerShell's `Compress-Archive` writes `\` in paths, which App Service on Linux refuses) and uploads it with
`az webapp deploy`.

To look at the database, add your own IP under the SQL server's **Networking** page (the rule `HomePC` is the home
network) and sign in with your Microsoft Entra account, e.g. with `sqlcmd -S bacchus-sql-lq.database.windows.net -d
bacchus --authentication-method ActiveDirectoryAzCli`.

## Removing it

Deleting the resource group removes everything above at once and cannot be undone:
`az group delete -n rg-bacchus-shipping`. Then also delete the app registration `github-bacchus-shipping-deploy`
(Entra ID → App registrations) and the workflow file.

How it all works and why, for learning: [docs/learning/12-azure.md](learning/12-azure.md).
