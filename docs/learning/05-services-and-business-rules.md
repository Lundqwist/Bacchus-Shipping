# 5. Services and business rules

## What it is

The shop's rules (age, prices, discounts, delivery zones, time slots, stock, spam) live in **services**, not in
controllers or in React. Controllers only receive the request, call a service and return the result.

| File | What's in it |
|---|---|
| [`Rules.cs`](../../server/Services/Rules.cs) | Small **static, pure** functions: `AgeRules`, `PricingRules`, `CampaignRules`, `ZoneRules`, `TimeSlots`, `SpamGuard`; also `Roles` and `ShopOptions` |
| [`OrderService.cs`](../../server/Services/OrderService.cs) | Work that uses the database: `Quote`, `PlaceOrder`, `Cancel`, `Reorder`, `Prepare`, `AssignDriver`, the delivery steps |
| [`UserService.cs`](../../server/Services/UserService.cs) | Look up users, register, check passwords |
| [`DemoAccounts.cs`](../../server/Services/DemoAccounts.cs) | The four demo users created in Development |
| [`WebInfrastructure.cs`](../../server/Services/WebInfrastructure.cs) | `ShopExceptionFilter`, `ClientRoutes`, security headers |
| [`Localization.cs`](../../server/Services/Localization.cs), [`SwedishText.cs`](../../server/Services/SwedishText.cs) | English/Swedish messages (topic 9) |

## Why we used it

- **One place for each rule:** checkout, the cart page and the tests all use the same `PricingRules.Calculate`.
- **Security:** a rule in React can be skipped by anyone with DevTools or Postman. Rules on the server can't.
- **Testable:** a pure function (same input → same output, no database, no clock) can be tested in a millisecond.
- **Thin controllers** are easy to read: HTTP in, service call, HTTP out.

Alternatives: putting logic in controllers (simple at first, duplicated later), or in the entities themselves
("rich domain model", common in Domain-Driven Design).

## How we use it

### A pure rule: age

[`Rules.cs`](../../server/Services/Rules.cs#L52-L67):

```csharp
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

public static bool IsOldEnough(DateOnly dateOfBirth, DateOnly today, int minimumAge) =>
    AgeOn(dateOfBirth, today) >= minimumAge;
```

It takes `today` as a parameter instead of reading the clock, so a test can ask "how old is someone born on
29 February 2008 on 28 February 2028?".

### Prices are never trusted from the client

[`PricingRules.Calculate`](../../server/Services/Rules.cs#L101-L116) works out subtotal, discount, delivery fee and
total from the prices the **server** read:

```csharp
public static OrderTotals Calculate(IEnumerable<OrderLine> lines, DeliveryZone zone, Campaign campaign)
{
    var subtotal = lines.Sum(l => l.UnitPrice * l.Quantity);
    // The discount is rounded to whole öre (2 decimals); .5 rounds up ("away from zero").
    var discount = campaign == null
        ? 0m
        : Math.Round(subtotal * campaign.Discount / 100m, 2, MidpointRounding.AwayFromZero);
    var fee = zone?.DeliveryFee ?? 0m;
    return new OrderTotals(subtotal, discount, fee, subtotal - discount + fee);
}

/// <summary>The zone's minimum applies to the goods before any discount.</summary>
public static bool MeetsMinimum(decimal subtotal, DeliveryZone zone) => subtotal >= zone.MinOrderAmount;
```

The discount is a percent of the goods, never of the delivery fee. `OrderLine` and `OrderTotals` are C# `record`s:
small classes that just hold values.

**Campaigns don't stack:** the order gets the biggest discount running right now
([`Rules.cs`](../../server/Services/Rules.cs#L129-L133)):

```csharp
public static Campaign BestActive(IEnumerable<Campaign> campaigns, DateTime now) =>
    campaigns.Where(c => IsActive(c, now))
             .OrderByDescending(c => c.Discount)
             .ThenBy(c => c.Id)
             .FirstOrDefault();
```

**Delivery zones:** the zone with the longest matching postal-code prefix wins, so a small zone can sit inside a big
one (`ZoneRules.FindZone`).

**Delivery windows:** two-hour windows 10–20, at least 90 minutes ahead, up to three days
([`Rules.cs`](../../server/Services/Rules.cs#L170-L201)):

```csharp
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
```

### A service that uses the database: placing an order

[`OrderService.PlaceOrder`](../../server/Services/OrderService.cs#L138-L224) checks every rule first and throws a
`ShopException` when one is broken. Shortened:

```csharp
public async Task<Order> PlaceOrder(int userId, CheckoutRequest request, int minimumAge)
{
    // Rule 1: the customer ticked "I am of legal age and will show ID".
    if (!request.ConfirmAge) throw new ShopException(Text.T("Please confirm that you are of legal age and will show ID on delivery."));

    // Rule 2: the customer really is old enough (from the date of birth they registered with).
    var now = Now;
    var user = await _db.Users.FindAsync(userId) ?? throw ShopException.NotFound("User");
    if (!AgeRules.IsOldEnough(user.DateOfBirth, DateOnly.FromDateTime(now), minimumAge))
        throw new ShopException(Text.F("You must be at least {0} years old to order.", minimumAge), StatusCodes.Status403Forbidden);

    // Rule 3: the address exists and belongs to this customer.
    var address = await _db.Addresses.Include(a => a.DeliveryZone)
        .FirstOrDefaultAsync(a => a.Id == request.AddressId && a.UserId == userId)
        ?? throw ShopException.NotFound("Address");

    // Rule 4: the delivery time is one of the windows still on offer.
    // Rule 5: the cart is not empty and everything in it is in stock (409 if not).
    // Rule 6: the order reaches the delivery zone's minimum amount.
    var campaign = CampaignRules.BestActive(await _db.Campaigns.ToListAsync(), now);
    var totals = PricingRules.Calculate(cart.Select(c => new OrderLine(c.Product.Price, c.Quantity)), zone, campaign);
    ...
    // All rules passed: build the order, take the bottles out of stock, empty the cart, save once.
}
```

The test `Prices_come_from_the_product_not_the_cart` sets a cart line's price to 1 kr and checks the order still
uses the product's real price.

`Quote` uses the same rules, but *collects* problems in a list instead of throwing, so the checkout page can show
all of them at once:

```csharp
if (cart.Count == 0)
{
    quote.Problems.Add(Text.T("Your cart is empty."));
}
if (!quote.MeetsMinimum)
{
    quote.Problems.Add(MinimumMessage(zone));
}
```

### A fake clock

`OrderService` asks for a `TimeProvider` instead of calling `DateTime.Now`
([`OrderService.cs`](../../server/Services/OrderService.cs#L59-L66)):

```csharp
public OrderService(ApplicationDbContext db, TimeProvider clock)
{
    _db = db;
    _clock = clock;
}

/// <summary>The shop's wall-clock time; time slots and campaigns are in local time.</summary>
public DateTime Now => _clock.GetLocalNow().DateTime;
```

The app registers `TimeProvider.System`; the tests pass a `FixedClock` (topic 10), so "is this campaign active?"
and "which delivery slots are left?" give the same answer every run.

### Expected problems

`ShopException` carries a message the customer can read and a status code
([`OrderService.cs`](../../server/Services/OrderService.cs#L12-L26)):

```csharp
public class ShopException : Exception
{
    public ShopException(string message, int statusCode = StatusCodes.Status400BadRequest) : base(message)
    {
        StatusCode = statusCode;
    }

    public int StatusCode { get; }

    public static ShopException NotFound(string what) => new ShopException(Text.T($"{what} not found."), StatusCodes.Status404NotFound);
}
```

The filter turns it into JSON (topic 4). Someone else's order or address gets **404**, not 403, so the API doesn't
even reveal that it exists.

### The order flow

Statuses are string constants in `OrderStatus` and `DeliveryStatus`
([`Entities.cs`](../../server/Models/Entities.cs#L327-L345)), so a typo is a compile error:

```csharp
public static class OrderStatus
{
    public const string Placed = "Placed";                 // the customer has ordered
    public const string Preparing = "Preparing";           // staff are packing it
    public const string OutForDelivery = "OutForDelivery"; // a driver has it
    public const string Delivered = "Delivered";           // handed over to the customer
    public const string Cancelled = "Cancelled";           // stopped (by the customer, staff, or refused at the door)
}
```

```mermaid
stateDiagram-v2
    [*] --> Placed
    Placed --> Cancelled: customer cancels (stock goes back)
    Placed --> Preparing: staff
    Preparing --> OutForDelivery: driver picks up
    OutForDelivery --> Delivered: ID checked
    OutForDelivery --> Cancelled: driver refuses (stock goes back)
```
