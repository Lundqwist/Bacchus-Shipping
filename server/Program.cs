// "using" lines import code from other namespaces (folders of code) so we can use it here
// without writing the full name every time.
using BacchusShipping.Services;
using Microsoft.EntityFrameworkCore;

// A namespace groups related classes together, like a folder for code.
namespace BacchusShipping
{
    /// <summary>
    /// The starting point of the server (the web API). When you run the project,
    /// .NET looks for a method called <c>Main</c> and runs it first.
    /// </summary>
    public class Program
    {
        // "async Task" means this method can wait for slow work (like talking to the database)
        // without blocking. "args" holds any command-line arguments given when starting the app.
        public static async Task Main(string[] args)
        {
            // Build the web server (the "host") using the settings in CreateHostBuilder below.
            // Nothing runs yet; we only prepare it.
            var host = CreateHostBuilder(args).Build();

            // Find out which environment we run in: "Development" on a programmer's own computer,
            // "Production" on a real server. The value comes from the ASPNETCORE_ENVIRONMENT setting.
            var env = host.Services.GetRequiredService<IWebHostEnvironment>();
            var config = host.Services.GetRequiredService<IConfiguration>();
            // In Development the database is always brought up to date. On a server only when asked to
            // (Database__MigrateOnStartup=true), as on the Azure demo, which has no other step that runs migrations.
            if (env.IsDevelopment() || config.GetValue<bool>("Database:MigrateOnStartup"))
            {
                // A "scope" is a short-lived container for services such as the database connection;
                // "using" makes sure it is cleaned up when the block ends.
                using (var scope = host.Services.CreateScope())
                {
                    // MigrateAsync applies every database migration (see the Migrations folder) that
                    // has not been applied yet, so the tables match the C# classes.
                    await scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().Database.MigrateAsync();
                }
            }
            // Demo accounts: always in Development; on a server only for a public demo (Shop__DemoAccounts=true).
            if (env.IsDevelopment() || config.GetValue<bool>("Shop:DemoAccounts"))
            {
                await DemoAccounts.SeedAsync(host.Services);
            }

            // Start the web server and keep it running until the app is stopped (for example with Ctrl+C).
            await host.RunAsync();
        }

        /// <summary>
        /// Sets up the web server with sensible defaults (logging, reading appsettings.json, and so on)
        /// and tells it to use the <see cref="Startup"/> class for the rest of the configuration.
        /// </summary>
        // "=>" is a short way to write a method that just returns one expression.
        public static IHostBuilder CreateHostBuilder(string[] args) =>
            Host.CreateDefaultBuilder(args)
                .ConfigureWebHostDefaults(webBuilder =>
                {
                    webBuilder.UseStartup<Startup>();
                });
    }
}
