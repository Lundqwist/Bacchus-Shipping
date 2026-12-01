using BacchusShipping.Models;
using BacchusShipping.Services;
using Microsoft.EntityFrameworkCore;

namespace BacchusShipping.Tests;

/// <summary>A clock stuck at one moment, in UTC so local time = UTC.</summary>
internal sealed class FixedClock : TimeProvider
{
    private readonly DateTimeOffset _now;
    public FixedClock(DateTime now) => _now = new DateTimeOffset(now, TimeSpan.Zero);
    public override DateTimeOffset GetUtcNow() => _now;
    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
}

public class OrderServiceTests
{
    // 1 Dec 2026 08:00: "Christmas Cheer" (10 %) is running; the first slot is 10:00.
    private static readonly DateTime Now = new(2026, 12, 1, 8, 0, 0);
    private static readonly DateTime Slot = new(2026, 12, 1, 10, 0, 0);
    private const int MinimumAge = 20;

    private readonly ApplicationDbContext _db;
    private readonly OrderService _orders;
    private readonly User _customer;
    private readonly User _driver;
    private readonly Address _address;

    public OrderServiceTests()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        _db = new ApplicationDbContext(options);
        _db.Database.EnsureCreated(); // adds the seeded drinks, campaigns and zones

        // The tests use the first version's made-up drinks, whose prices and stock never change. They are hidden in
        // the shop since the real drinks were imported, so show them again here.
        foreach (var madeUp in _db.Products.Where(p => p.Id < 6000)) madeUp.IsActive = true;
        _db.SaveChanges();

        _customer = new User { Username = "anna", Email = "anna@example.test", PasswordHash = "x", Role = Roles.Customer, DateOfBirth = new DateOnly(1995, 5, 5) };
        _driver = new User { Username = "dan", Email = "dan@example.test", PasswordHash = "x", Role = Roles.Driver, DateOfBirth = new DateOnly(1990, 1, 1) };
        _db.Users.AddRange(_customer, _driver);
        _db.SaveChanges();
        _address = new Address { UserId = _customer.Id, DeliveryZoneId = 1, Street = "Lantern Lane 7", PostalCode = "114 35", City = "Stockholm" };
        _db.Addresses.Add(_address);
        _db.SaveChanges();

        _orders = new OrderService(_db, new FixedClock(Now));
    }

    private void AddToCart(int productId, int quantity)
    {
        var product = _db.Products.Find(productId)!;
        _db.CartItems.Add(new CartItem { UserId = _customer.Id, ProductId = productId, Quantity = quantity, Price = product.Price });
        _db.SaveChanges();
    }

    private CheckoutRequest Checkout(DateTime? slot = null, bool confirmAge = true) =>
        new() { AddressId = _address.Id, RequestedDeliveryTime = slot ?? Slot, ConfirmAge = confirmAge };

    private int Stock(int productId) => _db.Products.AsNoTracking().Single(p => p.Id == productId).Stock;

    [Fact]
    public async Task Placing_an_order_saves_totals_takes_stock_and_empties_the_cart()
    {
        AddToCart(2001, 2); // 2 x 159 kr Bordeaux = 318 kr
        var stockBefore = Stock(2001);

        var order = await _orders.PlaceOrder(_customer.Id, Checkout(), MinimumAge);

        Assert.Equal(318m, order.Subtotal);
        Assert.Equal(49m, order.DeliveryFee);
        Assert.Equal(318m - 31.80m + 49m, order.Total); // 10 % Christmas Cheer
        Assert.Equal(2, order.CampaignId);
        Assert.Equal(OrderStatus.Placed, order.Status);
        Assert.Equal(stockBefore - 2, Stock(2001));
        Assert.Empty(_db.CartItems.Where(c => c.UserId == _customer.Id));
    }

    [Fact]
    public async Task Prices_come_from_the_product_not_the_cart()
    {
        AddToCart(2001, 2);
        _db.CartItems.Single().Price = 1m; // stale or tampered cart price
        _db.SaveChanges();

        var order = await _orders.PlaceOrder(_customer.Id, Checkout(), MinimumAge);

        Assert.Equal(159m, order.Items.Single().UnitPrice);
    }

    [Fact]
    public async Task Order_below_the_zone_minimum_is_refused()
    {
        AddToCart(1004, 2); // 44 kr, minimum is 250 kr
        var error = await Assert.ThrowsAsync<ShopException>(() => _orders.PlaceOrder(_customer.Id, Checkout(), MinimumAge));
        Assert.Contains("minimum", error.Message);
    }

    [Fact]
    public async Task Buying_more_than_in_stock_is_refused_and_stock_is_untouched()
    {
        AddToCart(4006, 11); // only 10 cognac in stock
        var error = await Assert.ThrowsAsync<ShopException>(() => _orders.PlaceOrder(_customer.Id, Checkout(), MinimumAge));
        Assert.Equal(409, error.StatusCode);
        Assert.Equal(10, Stock(4006));
    }

    [Fact]
    public async Task Out_of_stock_product_cannot_be_ordered()
    {
        AddToCart(3003, 1); // Bramble Berry Cider has 0 in stock
        AddToCart(2001, 2);
        await Assert.ThrowsAsync<ShopException>(() => _orders.PlaceOrder(_customer.Id, Checkout(), MinimumAge));
    }

    [Fact]
    public async Task Under_age_customer_cannot_order()
    {
        var teen = new User { Username = "teen", Email = "t@example.test", PasswordHash = "x", DateOfBirth = new DateOnly(2007, 1, 1) };
        _db.Users.Add(teen);
        _db.SaveChanges();
        var error = await Assert.ThrowsAsync<ShopException>(() => _orders.PlaceOrder(teen.Id, Checkout(), MinimumAge));
        Assert.Equal(403, error.StatusCode);
    }

    [Fact]
    public async Task Age_confirmation_and_a_valid_slot_are_required()
    {
        AddToCart(2001, 2);
        await Assert.ThrowsAsync<ShopException>(() => _orders.PlaceOrder(_customer.Id, Checkout(confirmAge: false), MinimumAge));
        await Assert.ThrowsAsync<ShopException>(() => _orders.PlaceOrder(_customer.Id, Checkout(slot: Now.AddMinutes(30)), MinimumAge));
    }

    [Fact]
    public async Task Someone_elses_address_is_not_found()
    {
        AddToCart(2001, 2);
        var request = Checkout();
        request.AddressId = 9999;
        var error = await Assert.ThrowsAsync<ShopException>(() => _orders.PlaceOrder(_customer.Id, request, MinimumAge));
        Assert.Equal(404, error.StatusCode);
    }

    [Fact]
    public async Task Cancelling_a_placed_order_puts_the_stock_back()
    {
        AddToCart(2001, 2);
        var before = Stock(2001);
        var order = await _orders.PlaceOrder(_customer.Id, Checkout(), MinimumAge);

        await _orders.Cancel(_customer.Id, order.Id);

        Assert.Equal(before, Stock(2001));
        Assert.Equal(OrderStatus.Cancelled, _db.Orders.Find(order.Id)!.Status);
    }

    [Fact]
    public async Task Full_delivery_flow_requires_an_id_check()
    {
        AddToCart(2001, 2);
        var order = await _orders.PlaceOrder(_customer.Id, Checkout(), MinimumAge);

        await Assert.ThrowsAsync<ShopException>(() => _orders.AssignDriver(order.Id, _driver.Id)); // not prepared yet
        await _orders.Prepare(order.Id);
        await Assert.ThrowsAsync<ShopException>(() => _orders.Cancel(_customer.Id, order.Id)); // too late to cancel
        var delivery = await _orders.AssignDriver(order.Id, _driver.Id);
        await _orders.PickUp(_driver.Id, delivery.Id);
        Assert.Equal(OrderStatus.OutForDelivery, _db.Orders.Find(order.Id)!.Status);

        await Assert.ThrowsAsync<ShopException>(() => _orders.Deliver(_driver.Id, delivery.Id, idChecked: false));
        await _orders.Deliver(_driver.Id, delivery.Id, idChecked: true);

        Assert.Equal(OrderStatus.Delivered, _db.Orders.Find(order.Id)!.Status);
        Assert.True(_db.Deliveries.Find(delivery.Id)!.IdChecked);
    }

    [Fact]
    public async Task Refused_delivery_cancels_the_order_and_restocks()
    {
        AddToCart(2001, 2);
        var before = Stock(2001);
        var order = await _orders.PlaceOrder(_customer.Id, Checkout(), MinimumAge);
        await _orders.Prepare(order.Id);
        var delivery = await _orders.AssignDriver(order.Id, _driver.Id);
        await _orders.PickUp(_driver.Id, delivery.Id);

        await _orders.Refuse(_driver.Id, delivery.Id, "No ID");

        Assert.Equal(OrderStatus.Cancelled, _db.Orders.Find(order.Id)!.Status);
        Assert.Equal(before, Stock(2001));
        Assert.Equal("No ID", _db.Deliveries.Find(delivery.Id)!.Notes);
    }

    [Fact]
    public async Task Only_the_assigned_driver_can_update_a_delivery()
    {
        AddToCart(2001, 2);
        var order = await _orders.PlaceOrder(_customer.Id, Checkout(), MinimumAge);
        await _orders.Prepare(order.Id);
        var delivery = await _orders.AssignDriver(order.Id, _driver.Id);

        var error = await Assert.ThrowsAsync<ShopException>(() => _orders.PickUp(_customer.Id, delivery.Id));
        Assert.Equal(404, error.StatusCode);
    }

    [Fact]
    public async Task Quote_lists_problems_instead_of_throwing()
    {
        AddToCart(1004, 1);
        var quote = await _orders.Quote(_customer.Id, _address.Id);
        Assert.False(quote.MeetsMinimum);
        Assert.Contains(quote.Problems, p => p.Contains("minimum"));
        Assert.Equal(Slot, quote.TimeSlots[0]);
    }

    [Fact]
    public async Task Reorder_skips_products_that_are_gone()
    {
        AddToCart(2001, 2);
        var order = await _orders.PlaceOrder(_customer.Id, Checkout(), MinimumAge);
        var product = _db.Products.Find(2001)!;
        product.IsActive = false;
        _db.SaveChanges();

        var (added, skipped) = await _orders.Reorder(_customer.Id, order.Id);

        Assert.Equal(0, added);
        Assert.Contains("Château Bellerive Bordeaux", skipped);
    }
}
