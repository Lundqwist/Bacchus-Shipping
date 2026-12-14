using BacchusShipping.Controllers;
using BacchusShipping.Models;
using BacchusShipping.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace BacchusShipping.Tests;

public class AdminAccountStatusTests
{
    [Fact]
    public async Task Admin_users_report_underage_and_refused_delivery_count_without_changing_status()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var db = new ApplicationDbContext(options);
        await db.Database.EnsureCreatedAsync();

        var underage = new User
        {
            Username = "young",
            Email = "young@example.test",
            PasswordHash = "x",
            DateOfBirth = new DateOnly(2010, 1, 1),
        };
        var customer = new User
        {
            Username = "anna",
            Email = "anna@example.test",
            PasswordHash = "x",
            DateOfBirth = new DateOnly(1990, 1, 1),
        };
        db.Users.AddRange(underage, customer);
        await db.SaveChangesAsync();

        for (var i = 0; i < 3; i++)
        {
            var order = new Order { UserId = customer.Id, Status = OrderStatus.Cancelled };
            db.Orders.Add(order);
            await db.SaveChangesAsync();
            db.Deliveries.Add(new Delivery { OrderId = order.Id, Status = DeliveryStatus.Refused });
        }

        var completedOrder = new Order { UserId = customer.Id, Status = OrderStatus.Delivered };
        db.Orders.Add(completedOrder);
        await db.SaveChangesAsync();
        db.Deliveries.Add(new Delivery { OrderId = completedOrder.Id, Status = DeliveryStatus.Delivered });
        await db.SaveChangesAsync();

        var clock = new FixedClock(new DateTime(2026, 12, 14, 12, 0, 0));
        var controller = new AdminController(
            db,
            new OrderService(db, clock),
            clock,
            Options.Create(new ShopOptions { MinimumAge = 20 }));

        var response = await controller.GetUsers();
        var users = Assert.IsAssignableFrom<IEnumerable<AdminUserInfo>>(response.Value).ToDictionary(u => u.Username);

        Assert.True(users["young"].IsUnderage);
        Assert.False(users["anna"].IsUnderage);
        Assert.Equal(3, users["anna"].FailedDeliveryCount);
        Assert.True(users["young"].IsActive);
        Assert.True(users["anna"].IsActive);
    }
}
