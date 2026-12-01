using BacchusShipping.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace BacchusShipping.Services
{
    /// <summary>
    /// Demo accounts with simple passwords, for showing off the site.
    /// They are only created, and only offered on the login page, when the app runs
    /// in the Development environment. Never enable this on a public server.
    /// </summary>
    public static class DemoAccounts
    {
        public static readonly IReadOnlyList<DemoAccount> All = new[]
        {
            new DemoAccount { Username = "admin", Password = "admin123", Role = Roles.Admin,
                Description = "Manages users, orders, campaigns and delivery zones" },
            new DemoAccount { Username = "distributor", Password = "distributor123", Role = Roles.Distributor,
                Description = "Shop staff: products, stock, preparing orders" },
            new DemoAccount { Username = "driver", Password = "driver123", Role = Roles.Driver,
                Description = "Delivers orders and checks ID at the door" },
            new DemoAccount { Username = "user", Password = "user123", Role = Roles.Customer,
                Description = "Shops for drinks (has a Stockholm address)" },
        };

        /// <summary>Creates the demo accounts, or resets their password and role if they were changed.</summary>
        public static async Task SeedAsync(IServiceProvider services)
        {
            using var scope = services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<User>>();

            foreach (var demo in All)
            {
                var user = await db.Users.FirstOrDefaultAsync(u => u.Username == demo.Username);
                if (user == null)
                {
                    user = new User
                    {
                        Username = demo.Username,
                        Email = $"{demo.Username}@demo.bacchus.test",
                        DateOfBirth = new DateOnly(1990, 6, 15),
                        CreatedAt = DateTime.UtcNow,
                    };
                    db.Users.Add(user);
                }
                else if (user.Role == demo.Role &&
                         hasher.VerifyHashedPassword(user, user.PasswordHash, demo.Password) != PasswordVerificationResult.Failed)
                {
                    continue; // already correct
                }

                user.Role = demo.Role;
                user.PasswordHash = hasher.HashPassword(user, demo.Password);
            }

            await db.SaveChangesAsync();

            // Give the demo customer an address so checkout can be tried straight away.
            var customer = await db.Users.FirstAsync(u => u.Username == "user");
            if (!await db.Addresses.AnyAsync(a => a.UserId == customer.Id))
            {
                db.Addresses.Add(new Address
                {
                    UserId = customer.Id,
                    DeliveryZoneId = 1,
                    Street = "Lantern Lane 7",
                    PostalCode = "114 35",
                    City = "Stockholm",
                    Instructions = "Door code 1234, second floor",
                });
                await db.SaveChangesAsync();
            }
        }
    }
}
