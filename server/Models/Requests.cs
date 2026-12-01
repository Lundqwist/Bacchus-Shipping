using System.ComponentModel.DataAnnotations;

namespace BacchusShipping.Models
{
    /// <summary>Fields every public form sends for spam protection: a hidden honeypot and when the form was shown.</summary>
    public abstract class SpamCheckedRequest
    {
        /// <summary>Hidden from people; bots that fill in every field fill this one too.</summary>
        public string Website { get; set; }

        /// <summary>Milliseconds since 1970 when the form was rendered.</summary>
        public long FormStartedAt { get; set; }
    }

    public class LoginRequest : SpamCheckedRequest
    {
        [Required, StringLength(50)]
        public string Username { get; set; }

        [Required, StringLength(100)]
        public string Password { get; set; }
    }

    public class RegisterRequest : SpamCheckedRequest
    {
        [Required]
        [StringLength(50, MinimumLength = 3, ErrorMessage = "Username must be 3–50 characters.")]
        [RegularExpression(@"^[a-zA-Z0-9_.-]+$", ErrorMessage = "Username may only contain letters, digits, '_', '.' and '-'.")]
        public string Username { get; set; }

        [Required, EmailAddress(ErrorMessage = "Enter a valid email address."), StringLength(256)]
        public string Email { get; set; }

        [Required]
        [StringLength(100, MinimumLength = 8, ErrorMessage = "Password must be at least 8 characters.")]
        public string Password { get; set; }

        [Required(ErrorMessage = "Date of birth is required.")]
        public DateOnly? DateOfBirth { get; set; }

        [Phone(ErrorMessage = "Enter a valid phone number."), StringLength(30)]
        public string Phone { get; set; }

        public bool AcceptTerms { get; set; }
    }

    public class UpdateProfileRequest
    {
        [Required, EmailAddress(ErrorMessage = "Enter a valid email address."), StringLength(256)]
        public string Email { get; set; }

        [Phone(ErrorMessage = "Enter a valid phone number."), StringLength(30)]
        public string Phone { get; set; }
    }

    public class AddressRequest
    {
        [Required(ErrorMessage = "Street is required."), StringLength(200, MinimumLength = 3)]
        public string Street { get; set; }

        [Required(ErrorMessage = "Postal code is required.")]
        [RegularExpression(@"^\s*\d{3}\s?\d{2}\s*$", ErrorMessage = "Postal code must be 5 digits, like 114 35.")]
        public string PostalCode { get; set; }

        [Required(ErrorMessage = "City is required."), StringLength(100, MinimumLength = 2)]
        public string City { get; set; }

        [StringLength(500)]
        public string Instructions { get; set; }
    }

    public class AddToCartRequest
    {
        [Required]
        public int ProductId { get; set; }

        [Range(1, 100)]
        public int Quantity { get; set; } = 1;
    }

    public class UpdateCartItemRequest
    {
        [Range(1, 100)]
        public int Quantity { get; set; }
    }

    public class CheckoutRequest : SpamCheckedRequest
    {
        [Required]
        public int AddressId { get; set; }

        [Required]
        public DateTime RequestedDeliveryTime { get; set; }

        /// <summary>The customer confirms they are of legal age and will show ID at the door.</summary>
        public bool ConfirmAge { get; set; }
    }

    public class ProductRequest
    {
        [Required]
        public int CategoryId { get; set; }

        [Required, StringLength(200, MinimumLength = 2)]
        public string Name { get; set; }

        [Required, StringLength(4000, MinimumLength = 10)]
        public string Description { get; set; }

        /// <summary>Optional; empty means the English description is shown in Swedish too.</summary>
        [StringLength(4000)]
        public string DescriptionSv { get; set; }

        /// <summary>Optional maker or brand.</summary>
        [StringLength(100)]
        public string Brand { get; set; }

        [Range(0.01, 100000)]
        public decimal Price { get; set; }

        [Required, StringLength(500)]
        [RegularExpression(@"^(/|https://)\S+$", ErrorMessage = "Image must be a site path (/images/...) or an https address.")]
        public string ImageUrl { get; set; }

        [Range(0, 99.9)]
        public decimal AlcoholPercent { get; set; }

        [Range(1, 10000)]
        public int VolumeMl { get; set; }

        [Range(0, 100000)]
        public int Stock { get; set; }

        public bool IsActive { get; set; } = true;
    }

    public class StockRequest
    {
        [Range(0, 100000)]
        public int Stock { get; set; }
    }

    public class CampaignRequest
    {
        [Required, StringLength(100, MinimumLength = 2)]
        public string Name { get; set; }

        [StringLength(100)]
        public string NameSv { get; set; }

        [Required, StringLength(500, MinimumLength = 5)]
        public string Description { get; set; }

        [StringLength(500)]
        public string DescriptionSv { get; set; }

        [Range(0.5, 90, ErrorMessage = "Discount must be between 0.5 and 90 percent.")]
        public decimal Discount { get; set; }

        public DateTime StartDate { get; set; }

        public DateTime EndDate { get; set; }
    }

    public class DeliveryZoneRequest
    {
        [Required, StringLength(100, MinimumLength = 2)]
        public string Name { get; set; }

        [StringLength(100)]
        public string NameSv { get; set; }

        [Required, RegularExpression(@"^\d{1,5}$", ErrorMessage = "Prefix must be 1–5 digits.")]
        public string PostalCodePrefix { get; set; }

        [Range(0, 10000)]
        public decimal DeliveryFee { get; set; }

        [Range(0, 100000)]
        public decimal MinOrderAmount { get; set; }
    }

    public class AssignDriverRequest
    {
        [Required]
        public int DriverId { get; set; }
    }

    public class DeliverRequest
    {
        /// <summary>Must be true: the driver saw valid ID showing the customer is of legal age.</summary>
        public bool IdChecked { get; set; }
    }

    public class RefuseRequest
    {
        [Required(ErrorMessage = "Say why the delivery was refused."), StringLength(500, MinimumLength = 3)]
        public string Reason { get; set; }
    }

    public class SetRoleRequest
    {
        [Required]
        [RegularExpression("^(Customer|Distributor|Driver|Admin)$", ErrorMessage = "Role must be Customer, Distributor, Driver or Admin.")]
        public string Role { get; set; }
    }

    public class SetOrderStatusRequest
    {
        [Required]
        [RegularExpression("^(Placed|Preparing|OutForDelivery|Delivered|Cancelled)$")]
        public string Status { get; set; }
    }

    public class PageViewRequest
    {
        [Required, StringLength(200)]
        [RegularExpression(@"^/[A-Za-z0-9/_\-]*$")]
        public string Path { get; set; }
    }

    public class UserInfo
    {
        public int Id { get; set; }
        public string Username { get; set; }
        public string Email { get; set; }
        public string Role { get; set; }
        public DateOnly DateOfBirth { get; set; }
        public string Phone { get; set; }
        public DateTime CreatedAt { get; set; }

        public static UserInfo From(User user) => new UserInfo
        {
            Id = user.Id,
            Username = user.Username,
            Email = user.Email,
            Role = user.Role,
            DateOfBirth = user.DateOfBirth,
            Phone = user.Phone,
            CreatedAt = user.CreatedAt,
        };
    }

    public class DemoAccount
    {
        public string Username { get; set; }
        public string Password { get; set; }
        public string Role { get; set; }
        public string Description { get; set; }
    }
}
