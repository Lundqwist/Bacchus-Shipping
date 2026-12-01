using BacchusShipping.Services;
using BacchusShipping.Models;

namespace BacchusShipping.Tests;

public class AgeRulesTests
{
    private static readonly DateOnly Today = new(2026, 12, 1);

    [Theory]
    [InlineData(2006, 12, 1, 20)] // birthday today counts
    [InlineData(2006, 12, 2, 19)] // birthday tomorrow
    [InlineData(2006, 11, 30, 20)]
    [InlineData(1990, 6, 15, 36)]
    public void AgeOn_counts_whole_years(int y, int m, int d, int expected) =>
        Assert.Equal(expected, AgeRules.AgeOn(new DateOnly(y, m, d), Today));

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

    [Fact]
    public void Validate_rejects_future_and_unbelievable_dates()
    {
        Assert.NotNull(AgeRules.Validate(new DateOnly(2027, 1, 1), Today, 20));
        Assert.NotNull(AgeRules.Validate(new DateOnly(1890, 1, 1), Today, 20));
        Assert.Contains("20", AgeRules.Validate(new DateOnly(2010, 1, 1), Today, 20));
        Assert.Null(AgeRules.Validate(new DateOnly(1990, 1, 1), Today, 20));
    }
}

public class PricingRulesTests
{
    private static readonly DeliveryZone Zone = new() { Name = "City", PostalCodePrefix = "11", DeliveryFee = 49m, MinOrderAmount = 250m };

    [Fact]
    public void Total_is_subtotal_plus_fee_without_campaign()
    {
        var totals = PricingRules.Calculate(new[] { new OrderLine(29m, 4), new OrderLine(159m, 1) }, Zone, null);
        Assert.Equal(275m, totals.Subtotal);
        Assert.Equal(0m, totals.Discount);
        Assert.Equal(49m, totals.DeliveryFee);
        Assert.Equal(324m, totals.Total);
    }

    [Fact]
    public void Campaign_percentage_comes_off_the_goods_not_the_fee()
    {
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

    [Theory]
    [InlineData(249.99, false)]
    [InlineData(250, true)]
    public void Minimum_order_is_checked_before_discount(decimal subtotal, bool expected) =>
        Assert.Equal(expected, PricingRules.MeetsMinimum(subtotal, Zone));
}

public class CampaignRulesTests
{
    private static readonly Campaign[] Campaigns =
    {
        new() { Id = 1, Discount = 10m, StartDate = new(2026, 12, 1), EndDate = new(2026, 12, 24, 23, 59, 59) },
        new() { Id = 2, Discount = 15m, StartDate = new(2026, 12, 20), EndDate = new(2026, 12, 31) },
    };

    [Fact]
    public void No_campaign_outside_the_dates() =>
        Assert.Null(CampaignRules.BestActive(Campaigns, new DateTime(2026, 11, 30, 23, 0, 0)));

    [Fact]
    public void Overlapping_campaigns_give_the_bigger_discount() =>
        Assert.Equal(2, CampaignRules.BestActive(Campaigns, new DateTime(2026, 12, 21))!.Id);

    [Fact]
    public void Campaign_end_is_inclusive() =>
        Assert.Equal(1, CampaignRules.BestActive(Campaigns.Take(1), new DateTime(2026, 12, 24, 23, 59, 59))!.Id);
}

public class ZoneRulesTests
{
    private static readonly DeliveryZone[] Zones =
    {
        new() { Id = 1, PostalCodePrefix = "11" },
        new() { Id = 2, PostalCodePrefix = "114" },
        new() { Id = 3, PostalCodePrefix = "75" },
    };

    [Theory]
    [InlineData("114 35", 2)] // longest prefix wins
    [InlineData("11135", 1)]
    [InlineData(" 753 20 ", 3)]
    public void Finds_the_zone(string postalCode, int expected) =>
        Assert.Equal(expected, ZoneRules.FindZone(Zones, postalCode)!.Id);

    [Theory]
    [InlineData("413 01")] // Gothenburg: not served
    [InlineData("1143")] // too short
    [InlineData("abcde")]
    [InlineData(null)]
    public void No_zone_for_unknown_or_invalid_codes(string? postalCode) =>
        Assert.Null(ZoneRules.FindZone(Zones, postalCode!));
}

public class TimeSlotsTests
{
    [Fact]
    public void Slots_start_at_least_90_minutes_ahead()
    {
        Assert.Equal(new DateTime(2026, 12, 1, 14, 0, 0), TimeSlots.Available(new DateTime(2026, 12, 1, 12, 30, 0))[0]);
        Assert.Equal(new DateTime(2026, 12, 1, 16, 0, 0), TimeSlots.Available(new DateTime(2026, 12, 1, 12, 31, 0))[0]);
    }

    [Fact]
    public void Late_evening_orders_get_tomorrow_morning()
    {
        var now = new DateTime(2026, 12, 1, 17, 0, 0);
        Assert.Equal(new DateTime(2026, 12, 2, 10, 0, 0), TimeSlots.Available(now)[0]);
    }

    [Fact]
    public void Odd_times_are_not_valid()
    {
        var now = new DateTime(2026, 12, 1, 8, 0, 0);
        Assert.True(TimeSlots.IsValid(new DateTime(2026, 12, 1, 10, 0, 0), now));
        Assert.False(TimeSlots.IsValid(new DateTime(2026, 12, 1, 11, 0, 0), now));
        Assert.False(TimeSlots.IsValid(new DateTime(2026, 12, 9, 10, 0, 0), now)); // too far ahead
    }
}

public class SpamGuardTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);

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
