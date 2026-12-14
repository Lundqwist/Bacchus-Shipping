// Entities: the C# classes that Entity Framework Core turns into database tables.
// Each class is one table, and each property ({ get; set; }) is one column.
//
// The [square bracket] lines are "attributes". They add rules to the property below them:
//   [Key]              this column is the table's primary key (a unique id for every row)
//   [Required]         the value may not be empty
//   [StringLength(50)] the text may be at most 50 characters long
//   [JsonIgnore]       leave this property out when the object is sent to the browser as JSON
//
// A pair such as "CategoryId" + "Category" is a link to another table (a "foreign key"):
// CategoryId holds the id number, and Category can hold the whole linked object when it is loaded.
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace BacchusShipping.Models
{
    /// <summary>A person with an account: customer, shop staff, driver or admin.</summary>
    public class User
    {
        [Key]
        public int Id { get; set; }

        [Required, StringLength(50)]
        public string Username { get; set; }

        [Required, StringLength(256)]
        public string Email { get; set; }

        // Never stored or returned in plain text.
        [Required, JsonIgnore]
        public string PasswordHash { get; set; }

        /// <summary>One of <see cref="Roles"/>: Customer, Distributor, Driver or Admin.</summary>
        // "= Roles.Customer" is the default value for new users.
        [Required, StringLength(20)]
        public string Role { get; set; } = Roles.Customer;

        /// <summary>Whether the account is marked active in the admin user list.</summary>
        public bool IsActive { get; set; } = true;

        // DateOnly: a date without a time of day. Used to check the customer is old enough to buy alcohol.
        public DateOnly DateOfBirth { get; set; }

        [StringLength(30)]
        public string Phone { get; set; }

        // UtcNow = the current time in UTC (world time), so it does not depend on the server's time zone.
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }

    /// <summary>A kind of drink, such as Wine, Beer or Spirits.</summary>
    public class Category
    {
        [Key]
        public int Id { get; set; }

        [Required, StringLength(50)]
        public string Name { get; set; }

        /// <summary>Swedish name; null means the English one is shown.</summary>
        [StringLength(50)]
        public string NameSv { get; set; }
    }

    /// <summary>A drink for sale in the shop.</summary>
    public class Product
    {
        [Key]
        public int Id { get; set; }

        // Which category the drink belongs to.
        public int CategoryId { get; set; }
        public Category Category { get; set; }

        [Required, StringLength(200)]
        public string Name { get; set; }

        [Required]
        public string Description { get; set; }

        /// <summary>Swedish description; null means the English one is shown.</summary>
        public string DescriptionSv { get; set; }

        // "decimal" is used for money because it stores exact values (no rounding errors like double has).
        public decimal Price { get; set; }

        [Required]
        public string ImageUrl { get; set; }

        public decimal AlcoholPercent { get; set; }

        // The bottle or can size in millilitres.
        public int VolumeMl { get; set; }

        /// <summary>Checked on save, so two customers can't both buy the last bottle.</summary>
        // [ConcurrencyCheck]: when saving, EF Core checks that Stock still has the value it read.
        // If someone else changed it in the meantime, the save fails instead of overwriting their change.
        [ConcurrencyCheck]
        public int Stock { get; set; }

        // Hidden products (false) are not shown in the shop, but stay in the database for old orders.
        public bool IsActive { get; set; } = true;

        /// <summary>Shown under "Christmas favourites" on the shop's home page. Only admins can change it.</summary>
        public bool IsFeatured { get; set; }

        /// <summary>Maker or brand; null for the shop's own drinks.</summary>
        [StringLength(100)]
        public string Brand { get; set; }

        /// <summary>EAN barcode, for drinks imported from Open Food Facts.</summary>
        [StringLength(20)]
        public string Barcode { get; set; }

        /// <summary>Where the data and photo come from (an Open Food Facts product page); shown as a credit.</summary>
        [StringLength(300)]
        public string SourceUrl { get; set; }

        /// <summary>Who took the photo (Open Food Facts user name), for the CC BY-SA credit.</summary>
        [StringLength(100)]
        public string ImageCredit { get; set; }
    }

    /// <summary>A time-limited offer that gives a discount on whole orders.</summary>
    public class Campaign
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public string Name { get; set; }

        /// <summary>Swedish name; null means the English one is shown.</summary>
        public string NameSv { get; set; }

        [Required]
        public string Description { get; set; }

        /// <summary>Swedish description; null means the English one is shown.</summary>
        public string DescriptionSv { get; set; }

        /// <summary>Percent off the order subtotal (0–100).</summary>
        public decimal Discount { get; set; }

        // The campaign is active between these two moments.
        public DateTime StartDate { get; set; }

        public DateTime EndDate { get; set; }
    }

    /// <summary>One line in a customer's shopping cart: a product and how many of it.</summary>
    public class CartItem
    {
        [Key]
        public int Id { get; set; }

        // The customer who owns the cart.
        public int UserId { get; set; }
        [JsonIgnore]
        public User User { get; set; }

        public int ProductId { get; set; }
        public Product Product { get; set; }

        public int Quantity { get; set; }

        // The price per item when it was put in the cart.
        public decimal Price { get; set; }
    }

    /// <summary>An area the shop delivers to, with its own delivery fee and minimum order.</summary>
    public class DeliveryZone
    {
        [Key]
        public int Id { get; set; }

        [Required, StringLength(100)]
        public string Name { get; set; }

        /// <summary>Swedish name; null means the English one is shown.</summary>
        [StringLength(100)]
        public string NameSv { get; set; }

        /// <summary>Postal codes starting with these digits belong to the zone (longest match wins).</summary>
        [Required, StringLength(10)]
        public string PostalCodePrefix { get; set; }

        public decimal DeliveryFee { get; set; }

        // Orders smaller than this are not accepted for this zone.
        public decimal MinOrderAmount { get; set; }
    }

    /// <summary>A delivery address saved by a customer.</summary>
    public class Address
    {
        [Key]
        public int Id { get; set; }

        public int UserId { get; set; }
        [JsonIgnore]
        public User User { get; set; }

        // The zone is worked out from the postal code when the address is saved.
        public int DeliveryZoneId { get; set; }
        public DeliveryZone DeliveryZone { get; set; }

        [Required, StringLength(200)]
        public string Street { get; set; }

        [Required, StringLength(10)]
        public string PostalCode { get; set; }

        [Required, StringLength(100)]
        public string City { get; set; }

        // Extra help for the driver, e.g. a door code.
        [StringLength(500)]
        public string Instructions { get; set; }
    }

    /// <summary>A customer's order: what they bought, where it goes and what it cost.</summary>
    public class Order
    {
        [Key]
        public int Id { get; set; }

        public int UserId { get; set; }
        public User User { get; set; }

        public int AddressId { get; set; }
        public Address Address { get; set; }

        // "int?" = may be null: not every order uses a campaign.
        public int? CampaignId { get; set; }
        public Campaign Campaign { get; set; }

        public DateTime OrderDate { get; set; }

        /// <summary>Start of the two-hour delivery window the customer picked.</summary>
        public DateTime RequestedDeliveryTime { get; set; }

        // One of the OrderStatus values at the bottom of this file.
        [Required, StringLength(20)]
        public string Status { get; set; } = OrderStatus.Placed;

        // Subtotal = the drinks after any discount; Total = Subtotal + DeliveryFee.
        public decimal Subtotal { get; set; }

        public decimal DeliveryFee { get; set; }

        public decimal Total { get; set; }

        // The order lines. "= new()" starts with an empty list so it is never null.
        public List<OrderItem> Items { get; set; } = new();

        // The delivery, once the order has been handed to a driver.
        public Delivery Delivery { get; set; }
    }

    /// <summary>One line of an order: a product, how many, and the price paid per item.</summary>
    public class OrderItem
    {
        [Key]
        public int Id { get; set; }

        public int OrderId { get; set; }
        [JsonIgnore]
        public Order Order { get; set; }

        public int ProductId { get; set; }
        public Product Product { get; set; }

        public int Quantity { get; set; }

        // The price is copied here when the order is placed, so later price changes don't change old orders.
        public decimal UnitPrice { get; set; }
    }

    /// <summary>The driver's trip with an order: who drives it and how it went.</summary>
    public class Delivery
    {
        [Key]
        public int Id { get; set; }

        public int OrderId { get; set; }
        [JsonIgnore]
        public Order Order { get; set; }

        // The driver (a User with the Driver role); null until someone takes the delivery.
        public int? DriverId { get; set; }
        public User Driver { get; set; }

        // One of the DeliveryStatus values at the bottom of this file.
        [Required, StringLength(20)]
        public string Status { get; set; } = DeliveryStatus.Assigned;

        // "DateTime?" = may be null, because these moments have not happened yet at first.
        public DateTime? PickedUpAt { get; set; }

        public DateTime? DeliveredAt { get; set; }

        /// <summary>The driver saw valid ID showing the customer is of legal age.</summary>
        public bool IdChecked { get; set; }

        /// <summary>Why a delivery was refused (added to the plan's schema).</summary>
        [StringLength(500)]
        public string Notes { get; set; }
    }

    /// <summary>
    /// Cookieless first-party analytics: one row per page and day with a view count.
    /// No IP addresses, user ids or cookies are stored. (Added to the plan's schema.)
    /// </summary>
    public class PageView
    {
        [Key]
        public int Id { get; set; }

        public DateOnly Day { get; set; }

        [Required, StringLength(200)]
        public string Path { get; set; }

        public int Views { get; set; }
    }

    /// <summary>The steps an order goes through, in order. Stored as text in Order.Status.</summary>
    /// <remarks>"const" values are fixed at compile time; using them instead of typing "Placed" avoids typos.</remarks>
    public static class OrderStatus
    {
        public const string Placed = "Placed";                 // the customer has ordered
        public const string Preparing = "Preparing";           // staff are packing it
        public const string OutForDelivery = "OutForDelivery"; // a driver has it
        public const string Delivered = "Delivered";           // handed over to the customer
        public const string Cancelled = "Cancelled";           // stopped (by the customer, staff, or refused at the door)

        public static readonly string[] All = { Placed, Preparing, OutForDelivery, Delivered, Cancelled };
    }

    /// <summary>The steps of a delivery. Stored as text in Delivery.Status.</summary>
    public static class DeliveryStatus
    {
        public const string Assigned = "Assigned";   // a driver is set to take it
        public const string PickedUp = "PickedUp";   // the driver has collected it from the shop
        public const string Delivered = "Delivered"; // handed over after the ID check
        public const string Refused = "Refused";     // not handed over (e.g. no valid ID)
    }
}
