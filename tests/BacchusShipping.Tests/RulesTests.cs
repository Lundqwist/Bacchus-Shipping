// Unit tests for the business rules in server/Services/Rules.cs.
//
// How these tests work (xUnit):
//   [Fact]        a test that runs once.
//   [Theory]      a test that runs once for each [InlineData(...)] line, with those values as the parameters.
//   Assert.Equal(expected, actual)  the test fails if the two values differ.
//   Assert.True / False / Null / NotNull / Contains  check one value in the same way.
// Test method names are written as sentences (with underscores) that say what should be true.
// Run them with "dotnet test" from the repository root.
using BacchusShipping.Services;
using BacchusShipping.Models;

// A "file-scoped namespace" (ending in ;) applies to the whole file without extra braces.
namespace BacchusShipping.Tests;

/// <summary>Tests for working out a customer's age and checking the minimum age.</summary>
public class AgeRulesTests
{
    // A fixed "today", so the tests give the same result whatever day they are run.
    private static readonly DateOnly Today = new(2026, 12, 1);

    // Each InlineData is: year, month, day of birth, and the age we expect on Today.
    [Theory]
    [InlineData(2006, 12, 1, 20)] // birthday today counts
    [InlineData(2006, 12, 2, 19)] // birthday tomorrow
    [InlineData(2006, 11, 30, 20)]
    [InlineData(1990, 6, 15, 36)]
    public void AgeOn_counts_whole_years(int y, int m, int d, int expected) =>
        Assert.Equal(expected, AgeRules.AgeOn(new DateOnly(y, m, d), Today));

    // Someone born on 29 February: in years without that day, the birthday is counted from 1 March.
    [Fact]
    public void Leap_day_birthday_turns_a_year_older_on_1_March_in_other_years()
    {
        Assert.Equal(18, AgeRules.AgeOn(new DateOnly(2008, 2, 29), new DateOnly(2027, 2, 28)));
        Assert.Equal(19, AgeRules.AgeOn(new DateOnly(2008, 2, 29), new DateOnly(2027, 3, 1)));
    }

    [Fact]
    public void Exactly_the_minimum_age_is_allowed() =>
        Assert.True(AgeRules.IsOldEnough(new DateOnly(2006, 12, 1), Today, 20));

    [Fact]
    public void One_day_short_of_the_minimum_age_is_refused() =>
        Assert.False(AgeRules.IsOldEnough(new DateOnly(2006, 12, 2), Today, 20));

    // Validate returns an error message (not null) for bad dates, and null for a good one.
    [Fact]
    public void Validate_rejects_future_and_unbelievable_dates()
    {
        Assert.NotNull(AgeRules.Validate(new DateOnly(2027, 1, 1), Today, 20)); // in the future
        Assert.NotNull(AgeRules.Validate(new DateOnly(1890, 1, 1), Today, 20)); // over 120 years old
        Assert.Contains("20", AgeRules.Validate(new DateOnly(2010, 1, 1), Today, 20)); // too young: the message names the limit
        Assert.Null(AgeRules.Validate(new DateOnly(1990, 1, 1), Today, 20)); // fine
    }
}

/// <summary>Tests for order totals, discounts and the minimum order.</summary>
public class PricingRulesTests
{
    // "new() { ... }" creates a DeliveryZone; the type is known from the left-hand side.
    private static readonly DeliveryZone Zone = new() { Name = "City", PostalCodePrefix = "11", DeliveryFee = 49m, MinOrderAmount = 250m };

    [Fact]
    public void Total_is_subtotal_plus_fee_without_campaign()
    {
        // 4 × 29 + 1 × 159 = 275 for the drinks, plus 49 delivery = 324.
        var totals = PricingRules.Calculate(new[] { new OrderLine(29m, 4), new OrderLine(159m, 1) }, Zone, null);
        Assert.Equal(275m, totals.Subtotal);
        Assert.Equal(0m, totals.Discount);
        Assert.Equal(49m, totals.DeliveryFee);
        Assert.Equal(324m, totals.Total);
    }

    [Fact]
    public void Campaign_percentage_comes_off_the_goods_not_the_fee()
    {
        // 10% of 300 is 30; the 49 fee is not discounted.
        var campaign = new Campaign { Discount = 10m };
        var totals = PricingRules.Calculate(new[] { new OrderLine(100m, 3) }, Zone, campaign);
        Assert.Equal(30m, totals.Discount);
        Assert.Equal(300m - 30m + 49m, totals.Total);
    }

    [Fact]
    public void Discount_is_rounded_to_whole_ore()
    {
        var totals = PricingRules.Calculate(new[] { new OrderLine(33.33m, 1) }, Zone, new Campaign { Discount = 15m });
        Assert.Equal(5.00m, totals.Discount); // 4.9995 rounds to 5.00
    }

    // The zone minimum is 250: just under is refused, exactly 250 is fine.
    [Theory]
    [InlineData(249.99, false)]
    [InlineData(250, true)]
    public void Minimum_order_is_checked_before_discount(decimal subtotal, bool expected) =>
        Assert.Equal(expected, PricingRules.MeetsMinimum(subtotal, Zone));
}

/// <summary>Tests for choosing which campaign applies.</summary>
public class CampaignRulesTests
{
    // Two campaigns that overlap from 20 to 24 December.
    private static readonly Campaign[] Campaigns =
    {
        new() { Id = 1, Discount = 10m, StartDate = new(2026, 12, 1), EndDate = new(2026, 12, 24, 23, 59, 59) },
        new() { Id = 2, Discount = 15m, StartDate = new(2026, 12, 20), EndDate = new(2026, 12, 31) },
    };

    [Fact]
    public void No_campaign_outside_the_dates() =>
        Assert.Null(CampaignRules.BestActive(Campaigns, new DateTime(2026, 11, 30, 23, 0, 0)));

    // "!" after the call tells the compiler we know the result is not null here.
    [Fact]
    public void Overlapping_campaigns_give_the_bigger_discount() =>
        Assert.Equal(2, CampaignRules.BestActive(Campaigns, new DateTime(2026, 12, 21))!.Id);

    // The very last second of the campaign still counts.
    [Fact]
    public void Campaign_end_is_inclusive() =>
        Assert.Equal(1, CampaignRules.BestActive(Campaigns.Take(1), new DateTime(2026, 12, 24, 23, 59, 59))!.Id);
}

/// <summary>Tests for finding the delivery zone of a postal code.</summary>
public class ZoneRulesTests
{
    // Zone 2 ("114") sits inside zone 1 ("11").
    private static readonly DeliveryZone[] Zones =
    {
        new() { Id = 1, PostalCodePrefix = "11" },
        new() { Id = 2, PostalCodePrefix = "114" },
        new() { Id = 3, PostalCodePrefix = "75" },
    };

    [Theory]
    [InlineData("114 35", 2)] // longest prefix wins
    [InlineData("11135", 1)]
    [InlineData(" 753 20 ", 3)] // spaces are ignored
    public void Finds_the_zone(string postalCode, int expected) =>
        Assert.Equal(expected, ZoneRules.FindZone(Zones, postalCode)!.Id);

    // "string?" = a string that may be null (this test project has nullable checks switched on).
    [Theory]
    [InlineData("413 01")] // Gothenburg: not served
    [InlineData("1143")] // too short
    [InlineData("abcde")]
    [InlineData(null)]
    public void No_zone_for_unknown_or_invalid_codes(string? postalCode) =>
        Assert.Null(ZoneRules.FindZone(Zones, postalCode!));
}

/// <summary>Tests for the two-hour delivery windows.</summary>
public class TimeSlotsTests
{
    [Fact]
    public void Slots_start_at_least_90_minutes_ahead()
    {
        // At 12:30 the 14:00 window is exactly 90 minutes away, so it is still offered...
        Assert.Equal(new DateTime(2026, 12, 1, 14, 0, 0), TimeSlots.Available(new DateTime(2026, 12, 1, 12, 30, 0))[0]);
        // ...but one minute later it is too close, so the first window is 16:00.
        Assert.Equal(new DateTime(2026, 12, 1, 16, 0, 0), TimeSlots.Available(new DateTime(2026, 12, 1, 12, 31, 0))[0]);
    }

    [Fact]
    public void Late_evening_orders_get_tomorrow_morning()
    {
        // At 17:00 the 18:00 window is too close, and it is the last one today.
        var now = new DateTime(2026, 12, 1, 17, 0, 0);
        Assert.Equal(new DateTime(2026, 12, 2, 10, 0, 0), TimeSlots.Available(now)[0]);
    }

    [Fact]
    public void Odd_times_are_not_valid()
    {
        var now = new DateTime(2026, 12, 1, 8, 0, 0);
        Assert.True(TimeSlots.IsValid(new DateTime(2026, 12, 1, 10, 0, 0), now));
        Assert.False(TimeSlots.IsValid(new DateTime(2026, 12, 1, 11, 0, 0), now)); // windows start on even hours
        Assert.False(TimeSlots.IsValid(new DateTime(2026, 12, 9, 10, 0, 0), now)); // too far ahead
    }
}

/// <summary>Tests for the simple bot checks on forms.</summary>
public class SpamGuardTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);

    // Builds a login form with the given honeypot value, shown "age" ago.
    private static LoginRequest Form(string website, TimeSpan age) =>
        new() { Website = website, FormStartedAt = (Now - age).ToUnixTimeMilliseconds() };

    [Fact]
    public void A_person_filling_the_form_passes() =>
        Assert.False(SpamGuard.LooksLikeSpam(Form("", TimeSpan.FromSeconds(20)), Now));

    [Fact]
    public void Filled_honeypot_is_spam() =>
        Assert.True(SpamGuard.LooksLikeSpam(Form("http://spam.example", TimeSpan.FromSeconds(20)), Now));

    [Fact]
    public void Instant_submission_is_spam() =>
        Assert.True(SpamGuard.LooksLikeSpam(Form("", TimeSpan.FromMilliseconds(300)), Now));

    [Fact]
    public void Missing_or_future_timestamp_is_spam()
    {
        Assert.True(SpamGuard.LooksLikeSpam(new LoginRequest { FormStartedAt = 0 }, Now));
        Assert.True(SpamGuard.LooksLikeSpam(Form("", TimeSpan.FromMinutes(-5)), Now));
    }
}

/// <summary>Tests that messages come in English or Swedish as asked.</summary>
public class LanguageTests
{
    private static readonly DateOnly Today = new(2026, 12, 1);

    [Fact]
    public void Messages_are_English_unless_the_request_asks_for_Swedish() =>
        Assert.Equal("You must be at least 20 years old to shop with us.", AgeRules.Validate(new DateOnly(2010, 1, 1), Today, 20));

    [Fact]
    public void Swedish_requests_get_Swedish_messages_and_Swedish_database_texts()
    {
        Text.Swedish = true;
        // try/finally: the "finally" part always runs, even if an Assert fails,
        // so the language is switched back to English and other tests are not affected.
        try
        {
            Assert.Equal("Du måste ha fyllt 20 år för att handla hos oss.", AgeRules.Validate(new DateOnly(2010, 1, 1), Today, 20));
            Assert.Equal("Vin", Text.Pick("Wine", "Vin"));
            Assert.Equal("Uppsala", Text.Pick("Uppsala", null)); // no Swedish text: the English one
        }
        finally
        {
            Text.Swedish = false;
        }
    }
}
