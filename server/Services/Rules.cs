using System.Security.Claims;
using BacchusShipping.Models;
using BacchusShipping.Services;

namespace BacchusShipping
{
    public static class Roles
    {
        public const string Customer = "Customer";
        public const string Distributor = "Distributor";
        public const string Driver = "Driver";
        public const string Admin = "Admin";

        /// <summary>For [Authorize(Roles = ...)]: shop staff who manage products, stock and incoming orders.</summary>
        public const string Staff = Admin + "," + Distributor;

        public static readonly string[] All = { Customer, Distributor, Driver, Admin };
    }

    public static class ClaimsPrincipalExtensions
    {
        public static int GetUserId(this ClaimsPrincipal principal) =>
            int.Parse(principal.FindFirstValue(ClaimTypes.NameIdentifier));
    }

    /// <summary>Settings from the "Shop" section of appsettings.json.</summary>
    public class ShopOptions
    {
        /// <summary>Minimum age to buy alcohol (20 in Sweden for Systembolaget's range).</summary>
        public int MinimumAge { get; set; } = 20;

        /// <summary>Public address of the site, used in the sitemap and robots.txt.</summary>
        public string BaseUrl { get; set; } = "http://localhost:3110";
    }

    public static class AgeRules
    {
        /// <summary>Whole years old on <paramref name="today"/> (a birthday counts from that day).</summary>
        public static int AgeOn(DateOnly dateOfBirth, DateOnly today)
        {
            var age = today.Year - dateOfBirth.Year;
            if (dateOfBirth > today.AddYears(-age))
            {
                age--;
            }
            return age;
        }

        public static bool IsOldEnough(DateOnly dateOfBirth, DateOnly today, int minimumAge) =>
            AgeOn(dateOfBirth, today) >= minimumAge;

        /// <summary>Null when the date is believable, otherwise an error message for the form.</summary>
        public static string Validate(DateOnly dateOfBirth, DateOnly today, int minimumAge)
        {
            if (dateOfBirth > today)
            {
                return Text.T("Date of birth can't be in the future.");
            }
            if (AgeOn(dateOfBirth, today) > 120)
            {
                return Text.T("Please check your date of birth.");
            }
            if (!IsOldEnough(dateOfBirth, today, minimumAge))
            {
                return Text.F("You must be at least {0} years old to shop with us.", minimumAge);
            }
            return null;
        }
    }

    public record OrderLine(decimal UnitPrice, int Quantity);

    public record OrderTotals(decimal Subtotal, decimal Discount, decimal DeliveryFee, decimal Total);

    public static class PricingRules
    {
        public static OrderTotals Calculate(IEnumerable<OrderLine> lines, DeliveryZone zone, Campaign campaign)
        {
            var subtotal = lines.Sum(l => l.UnitPrice * l.Quantity);
            var discount = campaign == null
                ? 0m
                : Math.Round(subtotal * campaign.Discount / 100m, 2, MidpointRounding.AwayFromZero);
            var fee = zone?.DeliveryFee ?? 0m;
            return new OrderTotals(subtotal, discount, fee, subtotal - discount + fee);
        }

        /// <summary>The zone's minimum applies to the goods before any discount.</summary>
        public static bool MeetsMinimum(decimal subtotal, DeliveryZone zone) => subtotal >= zone.MinOrderAmount;
    }

    public static class CampaignRules
    {
        public static bool IsActive(Campaign campaign, DateTime now) =>
            campaign.StartDate <= now && now <= campaign.EndDate;

        /// <summary>Campaigns don't stack: the order gets the biggest discount running right now.</summary>
        public static Campaign BestActive(IEnumerable<Campaign> campaigns, DateTime now) =>
            campaigns.Where(c => IsActive(c, now))
                     .OrderByDescending(c => c.Discount)
                     .ThenBy(c => c.Id)
                     .FirstOrDefault();
    }

    public static class ZoneRules
    {
        /// <summary>"114 35" → "11435". Null if it isn't five digits.</summary>
        public static string NormalizePostalCode(string postalCode)
        {
            if (postalCode == null)
            {
                return null;
            }
            var digits = new string(postalCode.Where(c => !char.IsWhiteSpace(c)).ToArray());
            return digits.Length == 5 && digits.All(char.IsDigit) ? digits : null;
        }

        /// <summary>The zone with the longest matching prefix, or null if we don't deliver there.</summary>
        public static DeliveryZone FindZone(IEnumerable<DeliveryZone> zones, string postalCode)
        {
            var normalized = NormalizePostalCode(postalCode);
            if (normalized == null)
            {
                return null;
            }
            return zones.Where(z => normalized.StartsWith(z.PostalCodePrefix, StringComparison.Ordinal))
                        .OrderByDescending(z => z.PostalCodePrefix.Length)
                        .FirstOrDefault();
        }
    }

    /// <summary>Two-hour delivery windows, 10:00–20:00 (last window starts 18:00), up to three days ahead.</summary>
    public static class TimeSlots
    {
        public static readonly int[] StartHours = { 10, 12, 14, 16, 18 };
        public static readonly TimeSpan PrepTime = TimeSpan.FromMinutes(90);
        public const int DaysAhead = 3;

        public static IReadOnlyList<DateTime> Available(DateTime now)
        {
            var slots = new List<DateTime>();
            for (var day = 0; day <= DaysAhead; day++)
            {
                var date = now.Date.AddDays(day);
                foreach (var hour in StartHours)
                {
                    var start = date.AddHours(hour);
                    if (start >= now + PrepTime)
                    {
                        slots.Add(start);
                    }
                }
            }
            return slots;
        }

        public static bool IsValid(DateTime requested, DateTime now) =>
            Available(now).Contains(requested);
    }

    /// <summary>Cheap checks that stop most form-filling bots. Rate limiting does the rest.</summary>
    public static class SpamGuard
    {
        public static readonly TimeSpan MinimumFillTime = TimeSpan.FromSeconds(2);

        public static bool LooksLikeSpam(SpamCheckedRequest request, DateTimeOffset now)
        {
            if (!string.IsNullOrEmpty(request.Website))
            {
                return true;
            }
            if (request.FormStartedAt <= 0)
            {
                return true;
            }
            var started = DateTimeOffset.FromUnixTimeMilliseconds(request.FormStartedAt);
            var elapsed = now - started;
            // Too fast for a person, or a timestamp from the future / more than a day old.
            return elapsed < MinimumFillTime || elapsed > TimeSpan.FromDays(1);
        }
    }
}
