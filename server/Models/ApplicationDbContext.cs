using BacchusShipping.Models;
using Microsoft.EntityFrameworkCore;

namespace BacchusShipping
{
    /// <summary>
    /// The connection between the C# code and the database, using Entity Framework Core (EF Core).
    /// Each <see cref="DbSet{T}"/> property below is one table. You read and write rows with normal C#
    /// (for example <c>_context.Products.Where(p => p.IsActive)</c>), and EF Core writes the SQL for you.
    /// </summary>
    /// <remarks>": DbContext" means this class inherits (gets all the features of) EF Core's DbContext class.</remarks>
    public class ApplicationDbContext : DbContext
    {
        // The options (which database, which connection string) are set in Startup.ConfigureServices.
        // ": base(options)" passes them on to the DbContext class we inherit from.
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        /// <summary>For <see cref="SqlServerDbContext"/>, which has its own options type and migrations.</summary>
        // "protected" = only classes that inherit from this one can use this constructor.
        protected ApplicationDbContext(DbContextOptions options)
            : base(options)
        {
        }

        // The tables.
        public DbSet<User> Users { get; set; }
        public DbSet<Category> Categories { get; set; }
        public DbSet<Product> Products { get; set; }
        public DbSet<Campaign> Campaigns { get; set; }
        public DbSet<CartItem> CartItems { get; set; }
        public DbSet<DeliveryZone> DeliveryZones { get; set; }
        public DbSet<Address> Addresses { get; set; }
        public DbSet<Order> Orders { get; set; }
        public DbSet<OrderItem> OrderItems { get; set; }
        public DbSet<Delivery> Deliveries { get; set; }
        public DbSet<PageView> PageViews { get; set; }

        /// <summary>
        /// Rules for every property of a given C# type. MySQL's driver hands a <c>date</c> column back as a
        /// DateTime and cannot read it as a DateOnly, so EF Core converts DateOnly to DateTime and back itself.
        /// The column stays <c>date</c> in the database.
        /// </summary>
        protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
        {
            configurationBuilder.Properties<DateOnly>()
                .HaveConversion<DateOnlyToDateTimeConverter>()
                .HaveColumnType("date");
        }

        /// <summary>Turns a DateOnly into a DateTime at midnight for MySQL, and back again when reading.</summary>
        private sealed class DateOnlyToDateTimeConverter : Microsoft.EntityFrameworkCore.Storage.ValueConversion.ValueConverter<DateOnly, DateTime>
        {
            public DateOnlyToDateTimeConverter()
                : base(d => d.ToDateTime(TimeOnly.MinValue), d => DateOnly.FromDateTime(d))
            {
            }
        }

        /// <summary>
        /// Extra rules for the tables that the attributes in Entities.cs cannot express.
        /// EF Core reads this when creating migrations, so a change here needs a new migration.
        /// </summary>
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Money values: avoid silent truncation of decimals.
            // HasPrecision(18, 2) = up to 18 digits in total, 2 of them after the decimal point (e.g. 12345.67).
            modelBuilder.Entity<Product>().Property(p => p.Price).HasPrecision(18, 2);
            modelBuilder.Entity<Product>().Property(p => p.AlcoholPercent).HasPrecision(4, 1);
            modelBuilder.Entity<CartItem>().Property(c => c.Price).HasPrecision(18, 2);
            modelBuilder.Entity<Campaign>().Property(c => c.Discount).HasPrecision(18, 2);
            modelBuilder.Entity<DeliveryZone>().Property(z => z.DeliveryFee).HasPrecision(18, 2);
            modelBuilder.Entity<DeliveryZone>().Property(z => z.MinOrderAmount).HasPrecision(18, 2);
            modelBuilder.Entity<Order>().Property(o => o.Subtotal).HasPrecision(18, 2);
            modelBuilder.Entity<Order>().Property(o => o.DeliveryFee).HasPrecision(18, 2);
            modelBuilder.Entity<Order>().Property(o => o.Total).HasPrecision(18, 2);
            modelBuilder.Entity<OrderItem>().Property(i => i.UnitPrice).HasPrecision(18, 2);

            // Indexes make searching a column fast. "IsUnique" also forbids two rows with the same value
            // (so two users can never have the same username, and there is one PageView row per day and page).
            modelBuilder.Entity<User>().HasIndex(u => u.Username).IsUnique();
            modelBuilder.Entity<User>().HasIndex(u => u.Email);
            modelBuilder.Entity<PageView>().HasIndex(p => new { p.Day, p.Path }).IsUnique();

            // Relationships between tables, and what happens to linked rows when a row is deleted:
            //   Cascade  = delete the linked rows too (deleting an order deletes its order lines)
            //   Restrict = refuse to delete while linked rows exist (a product that is in an order can't be deleted)
            //   SetNull  = keep the linked rows but clear the link (deleting a campaign keeps its orders)
            // Restrict deleting users or addresses that are referenced by orders, preserving order history.
            modelBuilder.Entity<Order>().HasOne(o => o.User).WithMany().HasForeignKey(o => o.UserId).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<Order>().HasOne(o => o.Address).WithMany().HasForeignKey(o => o.AddressId).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<Order>().HasOne(o => o.Campaign).WithMany().HasForeignKey(o => o.CampaignId).OnDelete(DeleteBehavior.SetNull);
            modelBuilder.Entity<Order>().HasMany(o => o.Items).WithOne(i => i.Order).HasForeignKey(i => i.OrderId).OnDelete(DeleteBehavior.Cascade);
            modelBuilder.Entity<Order>().HasOne(o => o.Delivery).WithOne(d => d.Order).HasForeignKey<Delivery>(d => d.OrderId).OnDelete(DeleteBehavior.Cascade);
            // An order has at most one delivery.
            modelBuilder.Entity<Delivery>().HasIndex(d => d.OrderId).IsUnique();
            modelBuilder.Entity<Delivery>().HasOne(d => d.Driver).WithMany().HasForeignKey(d => d.DriverId).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<OrderItem>().HasOne(i => i.Product).WithMany().HasForeignKey(i => i.ProductId).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<Product>().HasOne(p => p.Category).WithMany().HasForeignKey(p => p.CategoryId).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<Address>().HasOne(a => a.DeliveryZone).WithMany().HasForeignKey(a => a.DeliveryZoneId).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<Address>().HasOne(a => a.User).WithMany().HasForeignKey(a => a.UserId).OnDelete(DeleteBehavior.Cascade);
            modelBuilder.Entity<CartItem>().HasOne(c => c.User).WithMany().HasForeignKey(c => c.UserId).OnDelete(DeleteBehavior.Cascade);
            modelBuilder.Entity<CartItem>().HasOne(c => c.Product).WithMany().HasForeignKey(c => c.ProductId).OnDelete(DeleteBehavior.Cascade);

            // Fill the tables with the starting data (categories, drinks, zones, campaigns). See SeedData.cs.
            SeedData.Apply(modelBuilder);
        }
    }
}
