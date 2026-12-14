// Request classes: the shape of the data the browser sends to the API (usually as JSON in a POST or PUT).
// ASP.NET Core turns the JSON into one of these objects automatically ("model binding"), then checks
// the [attributes] ("validation"). If a rule is broken, the API answers 400 Bad Request with the ErrorMessage,
// before our own code even runs.
//
// Using separate request classes (instead of the database entities) means a user can only send the
// fields we allow; for example nobody can set their own Role when registering.
using System.ComponentModel.DataAnnotations;

namespace BacchusShipping.Models
{
    /// <summary>Fields every public form sends for spam protection: a hidden honeypot and when the form was shown.</summary>
    /// <remarks>"abstract" means you can't create this class on its own; other request classes inherit its fields.</remarks>
    public abstract class SpamCheckedRequest
    {
        /// <summary>Hidden from people; bots that fill in every field fill this one too.</summary>
        public string Website { get; set; }

        /// <summary>Milliseconds since 1970 when the form was rendered.</summary>
        /// <remarks>A form sent back too quickly after it was shown was most likely filled in by a bot.</remarks>
        public long FormStartedAt { get; set; }
    }

    /// <summary>The login form.</summary>
    // ": SpamCheckedRequest" = also has the Website and FormStartedAt fields.
    public class LoginRequest : SpamCheckedRequest
    {
        [Required, StringLength(50)]
        public string Username { get; set; }

        [Required, StringLength(100)]
        public string Password { get; set; }
    }

    /// <summary>The "create an account" form.</summary>
    public class RegisterRequest : SpamCheckedRequest
    {
        [Required]
        [StringLength(50, MinimumLength = 3, ErrorMessage = "Username must be 3–50 characters.")]
        // Regular expression: only the letters a–z/A–Z, digits and _ . - are allowed, at least one character.
        [RegularExpression(@"^[a-zA-Z0-9_.-]+$", ErrorMessage = "Username may only contain letters, digits, '_', '.' and '-'.")]
        public string Username { get; set; }

        [Required, EmailAddress(ErrorMessage = "Enter a valid email address."), StringLength(256)]
        public string Email { get; set; }

        [Required]
        [StringLength(100, MinimumLength = 8, ErrorMessage = "Password must be at least 8 characters.")]
        public string Password { get; set; }

        // "DateOnly?" may be null so that [Required] can notice when it is missing.
        [Required(ErrorMessage = "Date of birth is required.")]
        public DateOnly? DateOfBirth { get; set; }

        [Phone(ErrorMessage = "Enter a valid phone number."), StringLength(30)]
        public string Phone { get; set; }

        // The "I accept the terms" checkbox. Checked in AccountController.
        public bool AcceptTerms { get; set; }
    }

    /// <summary>Changes a customer can make on their profile page.</summary>
    public class UpdateProfileRequest
    {
        [Required, EmailAddress(ErrorMessage = "Enter a valid email address."), StringLength(256)]
        public string Email { get; set; }

        [Phone(ErrorMessage = "Enter a valid phone number."), StringLength(30)]
        public string Phone { get; set; }
    }

    /// <summary>A new or changed delivery address.</summary>
    public class AddressRequest
    {
        [Required(ErrorMessage = "Street is required."), StringLength(200, MinimumLength = 3)]
        public string Street { get; set; }

        // Swedish postal codes: 3 digits, an optional space, then 2 digits ("11435" or "114 35").
        // \s* allows spaces at the start/end, \d{3} = exactly three digits.
        [Required(ErrorMessage = "Postal code is required.")]
        [RegularExpression(@"^\s*\d{3}\s?\d{2}\s*$", ErrorMessage = "Postal code must be 5 digits, like 114 35.")]
        public string PostalCode { get; set; }

        [Required(ErrorMessage = "City is required."), StringLength(100, MinimumLength = 2)]
        public string City { get; set; }

        [StringLength(500)]
        public string Instructions { get; set; }
    }

    /// <summary>"Add to cart": which product and how many.</summary>
    public class AddToCartRequest
    {
        [Required]
        public int ProductId { get; set; }

        // [Range(1, 100)]: the number must be between 1 and 100. Defaults to 1 when not sent.
        [Range(1, 100)]
        public int Quantity { get; set; } = 1;
    }

    /// <summary>Changes the quantity of something already in the cart.</summary>
    public class UpdateCartItemRequest
    {
        [Range(1, 100)]
        public int Quantity { get; set; }
    }

    /// <summary>The checkout form: where and when to deliver.</summary>
    public class CheckoutRequest : SpamCheckedRequest
    {
        [Required]
        public int AddressId { get; set; }

        [Required]
        public DateTime RequestedDeliveryTime { get; set; }

        /// <summary>The customer confirms they are of legal age and will show ID at the door.</summary>
        public bool ConfirmAge { get; set; }
    }

    /// <summary>A new or changed product, sent by shop staff.</summary>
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

        // Must start with "/" (a file on this site) or "https://". \S+ = one or more characters that are not spaces.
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

    /// <summary>Sets how many of a product are in stock.</summary>
    public class StockRequest
    {
        [Range(0, 100000)]
        public int Stock { get; set; }
    }

    /// <summary>Puts a product on or takes it off the "Christmas favourites" list (admins only).</summary>
    public class FeaturedRequest
    {
        public bool Featured { get; set; }
    }

    /// <summary>A new or changed campaign (offer), sent by an admin.</summary>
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

    /// <summary>A new or changed delivery zone, sent by an admin.</summary>
    public class DeliveryZoneRequest
    {
        [Required, StringLength(100, MinimumLength = 2)]
        public string Name { get; set; }

        [StringLength(100)]
        public string NameSv { get; set; }

        // 1 to 5 digits, for example "11" or "753".
        [Required, RegularExpression(@"^\d{1,5}$", ErrorMessage = "Prefix must be 1–5 digits.")]
        public string PostalCodePrefix { get; set; }

        [Range(0, 10000)]
        public decimal DeliveryFee { get; set; }

        [Range(0, 100000)]
        public decimal MinOrderAmount { get; set; }
    }

    /// <summary>Gives an order to a driver.</summary>
    public class AssignDriverRequest
    {
        [Required]
        public int DriverId { get; set; }
    }

    /// <summary>The driver marks an order as delivered.</summary>
    public class DeliverRequest
    {
        /// <summary>Must be true: the driver saw valid ID showing the customer is of legal age.</summary>
        public bool IdChecked { get; set; }
    }

    /// <summary>The driver did not hand over the order (for example the customer had no ID).</summary>
    public class RefuseRequest
    {
        [Required(ErrorMessage = "Say why the delivery was refused."), StringLength(500, MinimumLength = 3)]
        public string Reason { get; set; }
    }

    /// <summary>An admin changes a user's role.</summary>
    public class SetRoleRequest
    {
        // Only these four exact words are accepted.
        [Required]
        [RegularExpression("^(Customer|Distributor|Driver|Admin)$", ErrorMessage = "Role must be Customer, Distributor, Driver or Admin.")]
        public string Role { get; set; }
    }

    /// <summary>An admin changes an order's status by hand.</summary>
    public class SetOrderStatusRequest
    {
        [Required]
        [RegularExpression("^(Placed|Preparing|OutForDelivery|Delivered|Cancelled)$")]
        public string Status { get; set; }
    }

    /// <summary>"Someone looked at this page", sent by the browser for the simple visitor statistics.</summary>
    public class PageViewRequest
    {
        // Must start with "/" and contain only letters, digits, "/", "_" and "-" (no query strings or odd characters).
        [Required, StringLength(200)]
        [RegularExpression(@"^/[A-Za-z0-9/_\-]*$")]
        public string Path { get; set; }
    }

    /// <summary>
    /// What the API sends back about a user. A separate class from <see cref="User"/>
    /// so the password hash can never be sent to the browser by mistake.
    /// </summary>
    public class UserInfo
    {
        public int Id { get; set; }
        public string Username { get; set; }
        public string Email { get; set; }
        public string Role { get; set; }
        public bool IsActive { get; set; }
        public DateOnly DateOfBirth { get; set; }
        public string Phone { get; set; }
        public DateTime CreatedAt { get; set; }

        /// <summary>Copies the safe fields from a <see cref="User"/>.</summary>
        public static UserInfo From(User user) => new UserInfo
        {
            Id = user.Id,
            Username = user.Username,
            Email = user.Email,
            Role = user.Role,
            IsActive = user.IsActive,
            DateOfBirth = user.DateOfBirth,
            Phone = user.Phone,
            CreatedAt = user.CreatedAt,
        };
    }

    /// <summary>User information plus the status indicators shown to admins.</summary>
    public sealed class AdminUserInfo : UserInfo
    {
        public bool IsUnderage { get; set; }
        public int FailedDeliveryCount { get; set; }

        public static AdminUserInfo From(User user, int failedDeliveryCount, bool isUnderage) => new AdminUserInfo
        {
            Id = user.Id,
            Username = user.Username,
            Email = user.Email,
            Role = user.Role,
            IsActive = user.IsActive,
            DateOfBirth = user.DateOfBirth,
            Phone = user.Phone,
            CreatedAt = user.CreatedAt,
            IsUnderage = isUnderage,
            FailedDeliveryCount = failedDeliveryCount,
        };
    }

    /// <summary>Sets whether a user account is marked active in the admin list.</summary>
    public sealed record SetUserStatusRequest
    {
        [Required]
        public bool? IsActive { get; init; }
    }

    /// <summary>A demo login shown on the login page in Development (see Services/DemoAccounts.cs).</summary>
    public class DemoAccount
    {
        public string Username { get; set; }
        public string Password { get; set; }
        public string Role { get; set; }
        public string Description { get; set; }
    }
}
