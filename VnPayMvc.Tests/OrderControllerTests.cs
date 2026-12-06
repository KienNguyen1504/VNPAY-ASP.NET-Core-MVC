using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using VnPayMvc.Web.Controllers;
using VnPayMvc.Web.Data;
using VnPayMvc.Web.Models;
using VnPayMvc.Web.Models.Enums;

namespace VnPayMvc.Tests;

public sealed class OrderControllerTests : IDisposable
{
    private readonly SqliteConnection _connection = new("DataSource=:memory:");
    private readonly ApplicationDbContext _db;

    public OrderControllerTests()
    {
        _connection.Open();
        _db = new ApplicationDbContext(
            new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite(_connection).Options);
        _db.Database.EnsureCreated();
        _db.Products.Add(new Product { Name = "Sản phẩm kiểm thử", Price = 150000m, IsActive = true });
        _db.SaveChanges();
    }

    private static OrderController ControllerWithTempData(ApplicationDbContext db)
    {
        var context = new DefaultHttpContext();
        return new OrderController(db)
        {
            ControllerContext = new ControllerContext { HttpContext = context },
            TempData = new TempDataDictionary(context, new NoOpTempDataProvider())
        };
    }

    private sealed class NoOpTempDataProvider : ITempDataProvider
    {
        public IDictionary<string, object> LoadTempData(HttpContext context) => new Dictionary<string, object>();
        public void SaveTempData(HttpContext context, IDictionary<string, object> values) { }
    }

    [Fact]
    public async Task TC07_Preview_DoesNotInsertAnyOrderOrPayment()
    {
        var product = await _db.Products.SingleAsync();
        var controller = new OrderController(_db);
        var response = await controller.Preview(product.Id, 2);

        var view = Assert.IsType<ViewResult>(response);
        var model = Assert.IsType<OrderPreviewViewModel>(view.Model);
        Assert.Equal(300000m, model.TotalAmount);
        Assert.Empty(await _db.Orders.ToListAsync());
        Assert.Empty(await _db.Payments.ToListAsync());
    }

    [Fact]
    public async Task TC08_CancelAfterCreatingOrder_BeforePayment_StoresCancelledWithoutPayment()
    {
        var product = await _db.Products.SingleAsync();
        var order = new Order { OrderCode = "ORDMANUALCANCEL", ProductId = product.Id,
            Quantity = 1, TotalAmount = product.Price, Status = OrderStatus.Pending };
        _db.Orders.Add(order);
        await _db.SaveChangesAsync();

        var response = await ControllerWithTempData(_db).Cancel(order.Id, order.OrderCode);
        Assert.IsType<RedirectToActionResult>(response);
        Assert.Equal(OrderStatus.Cancelled,
            (await _db.Orders.AsNoTracking().SingleAsync()).Status);
        Assert.Empty(await _db.Payments.ToListAsync());
    }

    [Fact]
    public async Task TC08_CancelAfterPaymentCreated_IsDeniedToAvoidFalseCancellation()
    {
        var product = await _db.Products.SingleAsync();
        var order = new Order { OrderCode = "ORDCANNOTCANCEL", ProductId = product.Id,
            Quantity = 1, TotalAmount = product.Price, Status = OrderStatus.Pending };
        order.Payments.Add(new Payment { TxnRef = "TXBEFORECANCEL", Amount = product.Price });
        _db.Orders.Add(order);
        await _db.SaveChangesAsync();

        var response = await ControllerWithTempData(_db).Cancel(order.Id, order.OrderCode);
        Assert.IsType<RedirectToActionResult>(response);
        Assert.Equal(OrderStatus.Pending,
            (await _db.Orders.AsNoTracking().SingleAsync()).Status);
        Assert.Single(await _db.Payments.ToListAsync());
    }

    [Fact]
    public async Task Create_UsesDatabasePrice_NotClientProvidedAmount()
    {
        var controller = new OrderController(_db);
        var product = await _db.Products.SingleAsync();
        var result = await controller.Create(product.Id, 2);

        var redirect = Assert.IsType<RedirectToActionResult>(result);
        var order = await _db.Orders.SingleAsync();
        Assert.Equal(300000m, order.TotalAmount);
        Assert.Equal(OrderStatus.Pending, order.Status);
        Assert.StartsWith("ORD", order.OrderCode);
        Assert.Equal(order.OrderCode, redirect.RouteValues!["code"] as string);
    }

    [Fact]
    public async Task Checkout_RequiresUnpredictableOrderCode()
    {
        var product = await _db.Products.SingleAsync();
        var order = new Order
        {
            ProductId = product.Id,
            OrderCode = "ORDSECURETEST123",
            Quantity = 1,
            TotalAmount = product.Price
        };
        _db.Orders.Add(order);
        await _db.SaveChangesAsync();

        var controller = new OrderController(_db);
        Assert.IsType<NotFoundResult>(await controller.Checkout(order.Id, "wrong-code"));
        Assert.IsType<ViewResult>(await controller.Checkout(order.Id, order.OrderCode));
        Assert.IsType<NotFoundResult>(await controller.Result(order.Id, "wrong-code"));
        Assert.IsType<ViewResult>(await controller.Result(order.Id, order.OrderCode));
    }

    public void Dispose()
    {
        _db.Dispose();
        _connection.Dispose();
    }
}
