# 5. Services and business rules

## What it is

The shop's rules (age, prices, discounts, delivery zones, time slots, stock, spam) live in **services**, not in
controllers or in React. Controllers only receive the request, call a service and return the result.

| File | What's in it |
|---|---|
| [`Rules.cs`](../../server/Services/Rules.cs) | Small **static, pure** functions: `AgeRules.AgeOn`, `AgeRules.IsOldEnough`, `PricingRules.Calculate`, `CampaignRules.BestActive`, `ZoneRules.FindZone`, `TimeSlots.Available`, `SpamGuard.LooksLikeSpam` |
| [`OrderService.cs`](../../server/Services/OrderService.cs) | Work that uses the database: `Quote`, `PlaceOrder`, `Reorder`, `AssignDriver`, delivery steps |
| [`UserService.cs`](../../server/Services/UserService.cs) | Register, sign in, profile |
| [`WebInfrastructure.cs`](../../server/Services/WebInfrastructure.cs) | `ShopException` → JSON, security headers |

## Why we used it

- **One place for each rule:** checkout, the cart page and the tests all use the same `PricingRules.Calculate`.
- **Security:** a rule in React can be skipped by anyone with DevTools or Postman. Rules on the server can't.
- **Testable:** a pure function (same input → same output, no database, no clock) can be tested in a millisecond.
- **Thin controllers** are easy to read: HTTP in, service call, HTTP out.

Alternatives: putting logic in controllers (simple at first, duplicated later), or in the entities themselves
("rich domain model", common in Domain-Driven Design).

## How we use it

**Pure rule** (from `Rules.cs`): a person's age in whole years.

```csharp
public static int AgeOn(DateOnly dateOfBirth, DateOnly today)
```

It takes `today` as a parameter instead of reading the clock, so a test can ask "how old is someone born on
29 February 2008 on 28 February 2028?".

**Prices are never trusted from the client.** `PlaceOrder` reads each product's price from the database and
`PricingRules.Calculate` works out subtotal, discount (percent of the goods, not of the delivery fee, rounded to whole
öre), delivery fee and total. The test `Prices_come_from_the_product_not_the_cart` proves it.

**A fake clock:** services ask for a `TimeProvider` (registered as `TimeProvider.System`). The tests pass a
`FixedClock`, so "is this campaign active?" and "which delivery slots are left?" give the same answer every run.

**Expected problems** throw `ShopException` with a status code and a message the customer can read; the filter
turns them into JSON (topic 4). `Quote` instead *collects* problems in a list, so the checkout page can show all
of them at once.

**The order flow** (statuses in `Orders.Status` and `Deliveries.Status`):

```mermaid
stateDiagram-v2
    [*] --> Placed
    Placed --> Cancelled: customer cancels
    Placed --> Preparing: staff
    Preparing --> OutForDelivery: driver picks up
    OutForDelivery --> Delivered: ID checked
    OutForDelivery --> Cancelled: driver refuses (stock goes back)
```
