# 12. Azure: hosting the live demo

## What it is

**Microsoft Azure** is Microsoft's cloud: you rent computers, databases and networks by the minute instead of
running your own server. The live demo, **https://bacchus-shipping.azurewebsites.net**, uses two Azure services:

- **Azure App Service** runs web apps without you managing a server. You upload the published app, and Azure runs
  it, gives it an `azurewebsites.net` address with HTTPS, and restarts it if it crashes.
- **Azure SQL Database** is Microsoft SQL Server run by Azure: backups, updates and security patches are Azure's
  job.

On top of that, **GitHub Actions** builds, tests and deploys the site every time something is pushed to `main`.

The facts for running it (names, settings, commands) are in [docs/azure.md](../azure.md). This topic explains
what was done and why, so you can do the same in your own projects.

## Why we used it

- **A link people can click.** A live demo shows the project to teachers and employers far better than a
  repository they would have to install.
- **Free.** Both services have free tiers that are enough for a demo (see *What it costs* below).
- **The .NET world uses Azure.** App Service, Azure SQL, managed identities and GitHub Actions are what many
  Swedish .NET jobs ask for.

Alternatives: a virtual machine (you install and patch everything yourself), a container service (Azure Container
Apps, or Docker on a home server), or another cloud (AWS, Google Cloud). Azure has a free MySQL service too, but
only for 12 months, so we moved the demo to Azure SQL, which is free with no end date, and kept MySQL locally.

## How we use it

### The pieces

```
GitHub (push to main) ──► GitHub Actions ──► App Service "bacchus-shipping" (F1, Linux, .NET 10)
                                                  │  managed identity, no password
                                                  ▼
                                             Azure SQL "bacchus" (free offer, serverless)
```

Everything lives in one **resource group**, `rg-bacchus-shipping` in Sweden Central. A resource group is a folder
for Azure resources: deleting it deletes everything in it.

| Resource | What it is |
|---|---|
| `plan-bacchus-free` | The **App Service plan**: the computer the app runs on. F1 is the free size. |
| `bacchus-shipping` | The **web app** on that plan. HTTPS only, FTP off, TLS 1.2 or newer. |
| `bacchus-sql-lq` | The **SQL server**: a login endpoint, `bacchus-sql-lq.database.windows.net`. |
| `bacchus` | The **database** on that server. |

### What it costs: nothing, on purpose

| Service | Free tier | When the free part runs out |
|---|---|---|
| App Service F1 | 60 CPU minutes a day, 1 GB memory, sleeps when idle | The app stops until the next day |
| Azure SQL free offer | 100,000 vCore seconds, 32 GB data and 32 GB backups a month | The database **pauses** until next month (`AutoPause`), it does not bill |

Other guards: no paid extras (Application Insights, Defender, deployment slots, custom domains), and a budget
alert that emails the owner on any cost above zero. Lesson: in the cloud, **choose what happens when the free
limit runs out**. The default for some services is to start billing.

The free tiers sleep, so the first visit after a quiet spell takes up to a minute.

### One code base, two databases

Locally we use MySQL; on Azure, SQL Server. EF Core supports both, so the C# code stays the same, and only the
**provider** differs. A setting picks it, in [`Startup.ConfigureServices`](../../server/Startup.cs#L73-L94):

```csharp
var provider = Configuration["Database:Provider"] ?? "MySql";
if (provider.Equals("SqlServer", StringComparison.OrdinalIgnoreCase))
{
    services.AddDbContext<ApplicationDbContext, SqlServerDbContext>(options =>
        options.UseSqlServer(connectionString, sql =>
        {
            sql.EnableRetryOnFailure(maxRetryCount: 6, maxRetryDelay: TimeSpan.FromSeconds(15), errorNumbersToAdd: null);
            sql.CommandTimeout(60);
        }));
}
else if (provider.Equals("MySql", StringComparison.OrdinalIgnoreCase))
{
    services.AddDbContext<ApplicationDbContext>(options =>
        options.UseMySQL(connectionString));
}
```

- `AddDbContext<ApplicationDbContext, SqlServerDbContext>` means "when someone asks for an `ApplicationDbContext`,
  give them a `SqlServerDbContext`". Controllers and services don't know which database they talk to.
- `EnableRetryOnFailure` tries again when a connection fails. The free database pauses when idle and takes a few
  seconds to wake, so the first query would otherwise fail.

**Why a second context class?** Migrations are SQL for one database: MySQL's `longtext` and `datetime(6)` are
SQL Server's `nvarchar(max)` and `datetime2`. EF Core keeps one set of migrations per `DbContext` class, so
[`SqlServerDbContext`](../../server/Models/SqlServerDbContext.cs) is an empty subclass that only exists to own the
SQL Server set in `server/Migrations/SqlServer`:

```csharp
public class SqlServerDbContext : ApplicationDbContext
{
    public SqlServerDbContext(DbContextOptions<SqlServerDbContext> options)
        : base(options)
    {
    }
}
```

`ApplicationDbContext` got a `protected` constructor that takes plain `DbContextOptions`, so the subclass can pass
its own options type on. **When you change the model, add the migration to both sets** (commands in
[docs/azure.md](../azure.md#two-sets-of-migrations)), and check both with
`dotnet ef migrations has-pending-model-changes --context ...`.

### Settings live in Azure, not in Git

App Service turns its settings into **environment variables** for the app. ASP.NET Core reads them like
`appsettings.json`, with `__` (two underscores) for each level: `Database__Provider` is `Database:Provider`.

| Setting | Value | Why |
|---|---|---|
| `Database__Provider` | `SqlServer` | Use Azure SQL |
| `Database__MigrateOnStartup` | `true` | Production never migrates on its own; the demo has no other step that could |
| `Shop__DemoAccounts` | `true` | Create the demo logins and show them on the login page |
| `Shop__BaseUrl` | the azurewebsites.net address | Sitemap and robots.txt |
| Connection string `DefaultConnection` | see below | |

The two new switches are read in [`Program.Main`](../../server/Program.cs#L26-L45), and both are off unless set:

```csharp
if (env.IsDevelopment() || config.GetValue<bool>("Database:MigrateOnStartup"))
{
    ... Database.MigrateAsync();
}
if (env.IsDevelopment() || config.GetValue<bool>("Shop:DemoAccounts"))
{
    await DemoAccounts.SeedAsync(host.Services);
}
```

Demo accounts with known passwords are fine here only because all the data is made up. A real shop would leave
`Shop:DemoAccounts` off.

### No database password: managed identity

The connection string on Azure has no user name and no password:

```
Server=tcp:bacchus-sql-lq.database.windows.net,1433;Database=bacchus;Authentication=Active Directory Managed Identity;Encrypt=True;Connect Timeout=90;
```

- The web app has a **managed identity**: an account in Microsoft Entra ID (Azure's user directory) that belongs
  to the app itself. Azure hands the app short-lived tokens; nobody ever sees a password.
- The SQL server accepts **Entra sign-ins only**, so there are no SQL passwords to leak or guess.
- The identity was made a database user once, with only the rights it needs (read, write, and change tables for
  migrations):

```sql
CREATE USER [bacchus-shipping] FROM EXTERNAL PROVIDER;
ALTER ROLE db_datareader ADD MEMBER [bacchus-shipping];
ALTER ROLE db_datawriter ADD MEMBER [bacchus-shipping];
ALTER ROLE db_ddladmin ADD MEMBER [bacchus-shipping];
```

The `Microsoft.Data.SqlClient` driver (pulled in by `Microsoft.EntityFrameworkCore.SqlServer`) does the token
handling itself. It also pulled in a version of `System.Security.Cryptography.Pkcs` with known vulnerabilities, so
[`BacchusShipping.csproj`](../../server/BacchusShipping.csproj) pins a patched one. Lesson: `dotnet build` warns
about vulnerable packages (NU1902/NU1903); fix the warning instead of ignoring it.

### Deploying: automatic from GitHub

[`.github/workflows/deploy-azure.yml`](../../.github/workflows/deploy-azure.yml) runs on every push to `main`
(and from the Actions tab with **Run workflow**). On a fresh Ubuntu machine it:

1. checks out the code and installs .NET 10 and Node.js 22,
2. runs `dotnet test`, and stops if a test fails,
3. builds the React app into `server/wwwroot`, like `scripts/publish.ps1`,
4. publishes the API for Linux (`-r linux-x64`, which leaves out the Windows and macOS native files),
5. signs in to Azure and uploads the result. App Service restarts the app, which migrates the database.

**How GitHub signs in without a secret.** The workflow asks GitHub for a short-lived **OpenID Connect token**
(`permissions: id-token: write`) that says "this is the repository Lundqwist/Bacchus-Shipping, branch `main`".
GitHub writes that as the token's *subject*, `repo:Lundqwist@5858467/Bacchus-Shipping@1479360580:ref:refs/heads/main`:
the numbers are the account's and the repository's IDs, so a repository that is deleted and made again under the
same name is a different repository, and can't deploy.
In Entra ID, the app registration `github-bacchus-shipping-deploy` has a **federated credential** that trusts
exactly that statement. So:

- no password or secret is stored in GitHub; the three IDs in the repository variables are not secret,
- a workflow on another branch, a fork or a pull request **cannot** deploy, because its token says something else,
- the registration has the **Website Contributor** role on the web app only: it can deploy, but not touch the
  database, other resources or the subscription. That is *least privilege*: give each identity only what its job
  needs.

```yaml
permissions:
  id-token: write
  contents: read
...
      - uses: azure/login@v2
        with:
          client-id: ${{ vars.AZURE_CLIENT_ID }}
          tenant-id: ${{ vars.AZURE_TENANT_ID }}
          subscription-id: ${{ vars.AZURE_SUBSCRIPTION_ID }}

      - uses: azure/webapps-deploy@v3
        with:
          app-name: bacchus-shipping
          package: publish
```

Merging into `main` **is** deploying, so review pull requests with that in mind. Watch a deploy under the
repository's **Actions** tab; a red run means the live site kept its previous version.

### Deploying by hand

[`scripts/deploy-azure.ps1`](../../scripts/deploy-azure.ps1) does the same from your own computer, with the Azure
CLI signed in (`az login`). It deploys your working folder as it is, uncommitted changes included, so it is for
trying something out; `main` is what should be live. One thing we learned on the way: Windows PowerShell's
`Compress-Archive` writes `\` in the zip's paths, and App Service on Linux rejects such a zip, so the script uses
`tar` instead.

### Things that went wrong, and why

| Problem | Cause | Fix |
|---|---|---|
| `az` refused to create resources (AADSTS50076) | The Entra tenant requires multi-factor sign-in for changes | `az login` again with the `--claims-challenge` it prints |
| Deploy failed with HTTP 400 | `Compress-Archive` zip with `\` in paths | Zip with `tar` |
| Package was 92 MB | Published for every operating system | Publish with `-r linux-x64` |
| `sqlcmd` from home: "Client with IP address … is not allowed" | The SQL server's firewall only allows listed addresses | Add your IP under the SQL server's **Networking** page |
| GitHub's Azure login failed (AADSTS700213, "No matching federated identity record") | The credential trusted `repo:Lundqwist/Bacchus-Shipping:…`, but GitHub sends the subject with IDs, `repo:Lundqwist@5858467/Bacchus-Shipping@1479360580:…` | Copy the exact subject from the error into the federated credential |
| `npm ci` failed in GitHub Actions ("package.json and package-lock.json … not in sync") | The lock file was made by npm on Node 24; Node 22's npm reads it differently | Use the same Node.js major version in the workflow as on our computers |
| First page load takes a minute | The free tiers sleep when idle | Expected; the retries in `Startup.cs` cover the database waking up |

### Try it yourself

- Open the demo and sign in with each demo account. Then open the Azure Portal (if you have access), find
  `bacchus-shipping` → **Log stream**, and watch the requests arrive.
- Push a small text change to a branch, open a pull request, merge it, and follow the run under **Actions** until
  the change is live.
- Read [docs/azure.md](../azure.md) and find each setting from the table above in the Portal, under the web app's
  **Settings → Environment variables**.

### What could come next

- **Staging:** a second web app that deploys from a `develop` branch, so changes can be tried before `main`.
- **Monitoring:** Application Insights shows errors and slow requests (it costs money beyond a small free amount).
- **Custom domain:** e.g. `bacchus.lundqwist.se`; App Service needs a paid plan for HTTPS on its own domain.
- **Integration tests against SQL Server** in GitHub Actions (a SQL Server container), so both providers are
  tested, not only the in-memory one (topic 10).
