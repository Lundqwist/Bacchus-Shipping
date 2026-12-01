using BacchusShipping.Services;
using Microsoft.EntityFrameworkCore;

namespace BacchusShipping
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            var host = CreateHostBuilder(args).Build();

            var env = host.Services.GetRequiredService<IWebHostEnvironment>();
            if (env.IsDevelopment())
            {
                // Create or update the local database, then add the demo accounts.
                using (var scope = host.Services.CreateScope())
                {
                    await scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().Database.MigrateAsync();
                }
                await DemoAccounts.SeedAsync(host.Services);
            }

            await host.RunAsync();
        }

        public static IHostBuilder CreateHostBuilder(string[] args) =>
            Host.CreateDefaultBuilder(args)
                .ConfigureWebHostDefaults(webBuilder =>
                {
                    webBuilder.UseStartup<Startup>();
                });
    }
}
