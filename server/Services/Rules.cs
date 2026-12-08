// The shop's business rules: age limits, prices, discounts, delivery zones, delivery times and spam checks.
// They are small "pure" functions: they only use the values passed in (no database, no clock),
// which makes them easy to test (see tests/BacchusShipping.Tests/RulesTests.cs).
using System.Security.Claims;
using BacchusShipping.Models;
using BacchusShipping.Services;

namespace BacchusShipping
{
    /// <summary>The names of the user roles. A role decides which pages and API calls a user may use.</summary>
    public static class Roles
    {
        public const string Customer = "Customer";       // buys drinks
        public const string Distributor = "Distributor"; // shop staff: products, stock, preparing orders
        public const string Driver = "Driver";           // delivers orders and checks ID
        public const string Admin = "Admin";             // can do everything

        /// <summary>For [Authorize(Roles = ...)]: shop staff who manage products, stock and incoming orders.</summary>
        // A comma-separated list means "any of these roles": "Admin,Distributor".
        public const string Staff = Admin + "," + Distributor;

        public static readonly string[] All = { Customer, Distributor, Driver, Admin };
    }

    /// <summary>Helper methods for the signed-in user.</summary>
    public static class ClaimsPrincipalExtensions
    {
        /// <summary>The id of the signed-in user, read from their login cookie.</summary>
        /// <remarks>
        /// "this ClaimsPrincipal principal" makes this an "extension method": you can call it as if it were
        /// part of ClaimsPrincipal, e.g. <c>User.GetUserId()</c> inside a controller.
        /// "Claims" are facts stored in the login cookie, such as the user's id and role.
        /// </remarks>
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

        /// <summary>
        /// Create the demo accounts and show them on the login page outside Development too.
        /// Only for a public demo whose data is all made up (the Azure demo); never for a real shop.
        /// </summary>
        public bool DemoAccounts { get; set; }
    }

    /// <summary>Rules about the customer's age.</summary>
    public static class AgeRules
    {
        /// <summary>Whole years old on <paramref name="today"/> (a birthday counts from that day).</summary>
        public static int AgeOn(DateOnly dateOfBirth, DateOnly today)
        {
            // First a rough age from the years alone...
            var age = today.Year - dateOfBirth.Year;
            // ...then take one year off if this year's birthday has not happened yet.
            if (dateOfBirth > today.AddYears(-age))
            {
                age--;
            }
            return age;
        }

        /// <summary>True if the person has reached <paramref name="minimumAge"/>.</summary>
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

    // A "record" is a short way to declare a small class that just holds values.
    // This line creates a class with two read-only properties, UnitPrice and Quantity.

    /// <summary>One line of an order, for working out prices.</summary>
    public record OrderLine(decimal UnitPrice, int Quantity);

    /// <summary>The money parts of an order.</summary>
    public record OrderTotals(decimal Subtotal, decimal Discount, decimal DeliveryFee, decimal Total);

    /// <summary>How the price of an order is calculated.</summary>
    public static class PricingRules
    {
        /// <summary>Adds up the lines, takes off the campaign discount and adds the delivery fee.</summary>
        /// <param name="campaign">The campaign to apply, or null for no discount.</param>
        public static OrderTotals Calculate(IEnumerable<OrderLine> lines, DeliveryZone zone, Campaign campaign)
        {
            // Sum = add up price × quantity for every line.
            var subtotal = lines.Sum(l => l.UnitPrice * l.Quantity);
            // "condition ? a : b" picks a when the condition is true, otherwise b.
            // The discount is rounded to whole öre (2 decimals); .5 rounds up ("away from zero").
            var discount = campaign == null
                ? 0m
                : Math.Round(subtotal * campaign.Discount / 100m, 2, MidpointRounding.AwayFromZero);
            // "zone?.DeliveryFee ?? 0m": if zone is null, use 0 instead of crashing.
            var fee = zone?.DeliveryFee ?? 0m;
            return new OrderTotals(subtotal, discount, fee, subtotal - discount + fee);
        }

        /// <summary>The zone's minimum applies to the goods before any discount.</summary>
        public static bool MeetsMinimum(decimal subtotal, DeliveryZone zone) => subtotal >= zone.MinOrderAmount;
    }

    /// <summary>Rules for campaigns (offers).</summary>
    public static class CampaignRules
    {
        /// <summary>True if <paramref name="now"/> is between the campaign's start and end.</summary>
        public static bool IsActive(Campaign campaign, DateTime now) =>
            campaign.StartDate <= now && now <= campaign.EndDate;

        /// <summary>Campaigns don't stack: the order gets the biggest discount running right now.</summary>
        // This is LINQ: Where = keep only matching items, OrderByDescending = sort biggest first,
        // ThenBy = break ties by id, FirstOrDefault = take the first one (or null if the list is empty).
        public static Campaign BestActive(IEnumerable<Campaign> campaigns, DateTime now) =>
            campaigns.Where(c => IsActive(c, now))
                     .OrderByDescending(c => c.Discount)
                     .ThenBy(c => c.Id)
                     .FirstOrDefault();
    }

    /// <summary>Rules for delivery zones and postal codes.</summary>
    public static class ZoneRules
    {
        /// <summary>"114 35" → "11435". Null if it isn't five digits.</summary>
        public static string NormalizePostalCode(string postalCode)
        {
            if (postalCode == null)
            {
                return null;
            }
            // Keep every character that is not a space (or tab, etc.).
            var digits = new string(postalCode.Where(c => !char.IsWhiteSpace(c)).ToArray());
            return digits.Length == 5 && digits.All(char.IsDigit) ? digits : null;
        }

        /// <summary>The zone with the longest matching prefix, or null if we don't deliver there.</summary>
        /// <remarks>
        /// "Longest match wins" lets a small zone sit inside a bigger one: with zones "1" and "11",
        /// the postal code 11435 goes to "11" because that prefix is longer (more exact).
        /// </remarks>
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
        // The hours when a delivery window starts: 10–12, 12–14, 14–16, 16–18 and 18–20.
        public static readonly int[] StartHours = { 10, 12, 14, 16, 18 };
        // The shop needs at least 90 minutes to pack an order, so a window must start at least that far ahead.
        public static readonly TimeSpan PrepTime = TimeSpan.FromMinutes(90);
        public const int DaysAhead = 3;

        /// <summary>Every window the customer can still pick, from today up to three days ahead.</summary>
        public static IReadOnlyList<DateTime> Available(DateTime now)
        {
            var slots = new List<DateTime>();
            // day = 0 is today, 1 is tomorrow, and so on.
            for (var day = 0; day <= DaysAhead; day++)
            {
                // now.Date = midnight at the start of today.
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

        /// <summary>True if the requested time is exactly one of the windows that can still be picked.</summary>
        public static bool IsValid(DateTime requested, DateTime now) =>
            Available(now).Contains(requested);
    }

    /// <summary>Cheap checks that stop most form-filling bots. Rate limiting does the rest.</summary>
    public static class SpamGuard
    {
        // A person needs at least two seconds to fill in a form.
        public static readonly TimeSpan MinimumFillTime = TimeSpan.FromSeconds(2);

        /// <summary>True if the form was probably sent by a bot.</summary>
        public static bool LooksLikeSpam(SpamCheckedRequest request, DateTimeOffset now)
        {
            // The hidden "Website" field (the honeypot) should always be empty for real people.
            if (!string.IsNullOrEmpty(request.Website))
            {
                return true;
            }
            // No start time at all: the form was not sent from our page.
            if (request.FormStartedAt <= 0)
            {
                return true;
            }
            // How long ago was the form shown?
            var started = DateTimeOffset.FromUnixTimeMilliseconds(request.FormStartedAt);
            var elapsed = now - started;
            // Too fast for a person, or a timestamp from the future / more than a day old.
            return elapsed < MinimumFillTime || elapsed > TimeSpan.FromDays(1);
        }
    }
}
