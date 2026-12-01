using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace BacchusShipping.Models
{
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
        [Required, StringLength(20)]
        public string Role { get; set; } = Roles.Customer;

        public DateOnly DateOfBirth { get; set; }

        [StringLength(30)]
        public string Phone { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }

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

    public class Product
    {
        [Key]
        public int Id { get; set; }

        public int CategoryId { get; set; }
        public Category Category { get; set; }

        [Required, StringLength(200)]
        public string Name { get; set; }

        [Required]
        public string Description { get; set; }

        /// <summary>Swedish description; null means the English one is shown.</summary>
        public string DescriptionSv { get; set; }

        public decimal Price { get; set; }

        [Required]
        public string ImageUrl { get; set; }

        public decimal AlcoholPercent { get; set; }

        public int VolumeMl { get; set; }

        /// <summary>Checked on save, so two customers can't both buy the last bottle.</summary>
        [ConcurrencyCheck]
        public int Stock { get; set; }

        public bool IsActive { get; set; } = true;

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

        public DateTime StartDate { get; set; }

        public DateTime EndDate { get; set; }
    }

    public class CartItem
    {
        [Key]
        public int Id { get; set; }

        public int UserId { get; set; }
        [JsonIgnore]
        public User User { get; set; }

        public int ProductId { get; set; }
        public Product Product { get; set; }

        public int Quantity { get; set; }

        public decimal Price { get; set; }
    }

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

        public decimal MinOrderAmount { get; set; }
    }

    public class Address
    {
        [Key]
        public int Id { get; set; }

        public int UserId { get; set; }
        [JsonIgnore]
        public User User { get; set; }

        public int DeliveryZoneId { get; set; }
        public DeliveryZone DeliveryZone { get; set; }

        [Required, StringLength(200)]
        public string Street { get; set; }

        [Required, StringLength(10)]
        public string PostalCode { get; set; }

        [Required, StringLength(100)]
        public string City { get; set; }

        [StringLength(500)]
        public string Instructions { get; set; }
    }

    public class Order
    {
        [Key]
        public int Id { get; set; }

        public int UserId { get; set; }
        public User User { get; set; }

        public int AddressId { get; set; }
        public Address Address { get; set; }

        public int? CampaignId { get; set; }
        public Campaign Campaign { get; set; }

        public DateTime OrderDate { get; set; }

        /// <summary>Start of the two-hour delivery window the customer picked.</summary>
        public DateTime RequestedDeliveryTime { get; set; }

        [Required, StringLength(20)]
        public string Status { get; set; } = OrderStatus.Placed;

        public decimal Subtotal { get; set; }

        public decimal DeliveryFee { get; set; }

        public decimal Total { get; set; }

        public List<OrderItem> Items { get; set; } = new();

        public Delivery Delivery { get; set; }
    }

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

        public decimal UnitPrice { get; set; }
    }

    public class Delivery
    {
        [Key]
        public int Id { get; set; }

        public int OrderId { get; set; }
        [JsonIgnore]
        public Order Order { get; set; }

        public int? DriverId { get; set; }
        public User Driver { get; set; }

        [Required, StringLength(20)]
        public string Status { get; set; } = DeliveryStatus.Assigned;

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

    public static class OrderStatus
    {
        public const string Placed = "Placed";
        public const string Preparing = "Preparing";
        public const string OutForDelivery = "OutForDelivery";
        public const string Delivered = "Delivered";
        public const string Cancelled = "Cancelled";

        public static readonly string[] All = { Placed, Preparing, OutForDelivery, Delivered, Cancelled };
    }

    public static class DeliveryStatus
    {
        public const string Assigned = "Assigned";
        public const string PickedUp = "PickedUp";
        public const string Delivered = "Delivered";
        public const string Refused = "Refused";
    }
}
