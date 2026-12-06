using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using VnPayMvc.Web.Config;
using VnPayMvc.Web.Data;
using VnPayMvc.Web.Helpers;
using VnPayMvc.Web.Models;
using VnPayMvc.Web.Models.Enums;
using VnPayMvc.Web.Services;

namespace VnPayMvc.Tests
{
    /// <summary>
    /// Mô phỏng callback VNPAY (có ký bằng HashSecret TEST) đi qua PaymentProcessor với SQLite in-memory.
    /// Đây là test logic xác minh (TC01–TC05); KHÔNG thay thế việc chạy Sandbox thật để lấy evidence.
    /// </summary>
    public sealed class PaymentProcessorTests : IDisposable
    {
        private const string Secret = "TEST_HASH_SECRET";
        private const string TxnRef = "ORD20261121000000ABC12301";
        private const decimal Amount = 150000m;

        private readonly SqliteConnection _conn;
        private readonly ApplicationDbContext _db;
        private readonly PaymentProcessor _processor;

        public PaymentProcessorTests()
        {
            _conn = new SqliteConnection("DataSource=:memory:");
            _conn.Open();

            var options = new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite(_conn).Options;
            _db = new ApplicationDbContext(options);
            _db.Database.EnsureCreated();

            var config = Options.Create(new VnPayConfig
            {
                TmnCode = "TESTTMN1",
                HashSecret = Secret,
                ReturnUrl = "https://localhost/Payment/VnPayReturn"
            });
            var vnPay = new VnPayService(config);
            _processor = new PaymentProcessor(_db, vnPay, NullLogger<PaymentProcessor>.Instance);

            var product = new Product { Name = "Áo", Price = Amount };
            var order = new Order
            {
                OrderCode = "ORD20261121000000ABC123",
                Product = product,
                Quantity = 1,
                TotalAmount = Amount,
                Status = OrderStatus.Pending
            };
            order.Payments.Add(new Payment { TxnRef = TxnRef, Amount = Amount, Status = PaymentStatus.Pending });
            _db.Orders.Add(order);
            _db.SaveChanges();
        }

        public void Dispose()
        {
            _db.Dispose();
            _conn.Dispose();
        }

        private static Dictionary<string, string> SignedCallback(
            string txnRef, long amountX100, string responseCode = "00", string transactionStatus = "00")
        {
            var data = new Dictionary<string, string>
            {
                ["vnp_TmnCode"] = "TESTTMN1",
                ["vnp_TxnRef"] = txnRef,
                ["vnp_Amount"] = amountX100.ToString(),
                ["vnp_ResponseCode"] = responseCode,
                ["vnp_TransactionStatus"] = transactionStatus,
                ["vnp_TransactionNo"] = "14000001",
                ["vnp_BankCode"] = "NCB",
                ["vnp_PayDate"] = "20261121103000",
                ["vnp_OrderInfo"] = "Thanh toan don hang"
            };
            data["vnp_SecureHash"] = VnPayLibrary.HmacSha512(Secret, VnPayLibrary.BuildQueryString(data));
            return data;
        }

        private sealed class NoOpTempDataProvider : ITempDataProvider
        {
            public IDictionary<string, object> LoadTempData(HttpContext context) => new Dictionary<string, object>();
            public void SaveTempData(HttpContext context, IDictionary<string, object> values) { }
        }

        private Order LoadOrder() => _db.Orders.AsNoTracking().Include(o => o.Payments).Single();

        [Fact]
        public async Task TC01_ValidSuccessCallback_MarksOrderPaid()
        {
            var result = await _processor.ProcessAsync(SignedCallback(TxnRef, 15000000), "IPN");

            Assert.Equal("00", result.RspCode);
            var order = LoadOrder();
            Assert.Equal(OrderStatus.Paid, order.Status);
            Assert.Equal(PaymentStatus.Success, order.Payments.Single().Status);
            Assert.Equal("14000001", order.Payments.Single().TransactionNo);
        }

        [Fact]
        public async Task TC02_CustomerCancelsOnVnPay_ChangesBothStatusesToCancelled()
        {
            // 24 = khách hủy giao dịch
            var result = await _processor.ProcessAsync(SignedCallback(TxnRef, 15000000, "24", "02"), "IPN");

            Assert.Equal("00", result.RspCode);
            var order = LoadOrder();
            Assert.NotEqual(OrderStatus.Paid, order.Status);
            Assert.Equal(OrderStatus.Cancelled, order.Status);
            Assert.Equal(PaymentStatus.Cancelled, order.Payments.Single().Status);
            Assert.Equal("24", order.Payments.Single().ResponseCode);
        }

        [Fact]
        public async Task TC02_BankRejectsPayment_MarksFailedNotCancelled()
        {
            var result = await _processor.ProcessAsync(SignedCallback(TxnRef, 15000000, "51", "02"), "IPN");
            Assert.Equal("00", result.RspCode);
            var order = LoadOrder();
            Assert.Equal(OrderStatus.Failed, order.Status);
            Assert.Equal(PaymentStatus.Failed, order.Payments.Single().Status);
        }

        [Fact]
        public async Task TC03_InvalidSignature_IsRejected_AndOrderUnchanged()
        {
            var data = SignedCallback(TxnRef, 15000000);
            data["vnp_SecureHash"] = "deadbeef";

            var result = await _processor.ProcessAsync(data, "IPN");

            Assert.Equal("97", result.RspCode);
            var order = LoadOrder();
            Assert.Equal(OrderStatus.Pending, order.Status);
            Assert.Equal(PaymentStatus.Pending, order.Payments.Single().Status);
        }

        [Fact]
        public async Task TC03_TamperedField_AfterSigning_IsRejected()
        {
            var data = SignedCallback(TxnRef, 100);      // ký với số tiền 100
            data["vnp_Amount"] = "15000000";             // rồi sửa lại -> chữ ký không còn khớp

            var result = await _processor.ProcessAsync(data, "IPN");

            Assert.Equal("97", result.RspCode);
            Assert.Equal(OrderStatus.Pending, LoadOrder().Status);
        }

        [Fact]
        public async Task TC04_UnknownOrder_IsRejected()
        {
            var result = await _processor.ProcessAsync(SignedCallback("ORDKHONGTONTAI01", 15000000), "IPN");

            Assert.Equal("01", result.RspCode);
            Assert.Equal(OrderStatus.Pending, LoadOrder().Status);
        }

        [Fact]
        public async Task TC04_AmountMismatch_IsRejected_AndNotPaid()
        {
            // Chữ ký đúng nhưng số tiền (100.000đ) khác DB (150.000đ)
            var result = await _processor.ProcessAsync(SignedCallback(TxnRef, 10000000), "IPN");

            Assert.Equal("04", result.RspCode);
            var order = LoadOrder();
            Assert.Equal(OrderStatus.Pending, order.Status);
            Assert.NotEqual(PaymentStatus.Success, order.Payments.Single().Status);
        }

        [Fact]
        public async Task TC05_DuplicateCallback_IsIdempotent()
        {
            var first = await _processor.ProcessAsync(SignedCallback(TxnRef, 15000000), "IPN");
            var second = await _processor.ProcessAsync(SignedCallback(TxnRef, 15000000), "IPN");
            var third = await _processor.ProcessAsync(SignedCallback(TxnRef, 15000000), "IPN");

            Assert.Equal("00", first.RspCode);
            Assert.Equal("02", second.RspCode);
            Assert.Equal("02", third.RspCode);

            var order = LoadOrder();
            Assert.Equal(OrderStatus.Paid, order.Status);
            Assert.Single(order.Payments);                       // không tăng số bản ghi thanh toán
            Assert.Equal(1, await _db.Payments.CountAsync());
        }

        [Fact]
        public async Task TC03_ValidSignatureButWrongTmnCode_IsRejected()
        {
            var callback = SignedCallback(TxnRef, 15000000);
            callback["vnp_TmnCode"] = "OTHER123";
            callback["vnp_SecureHash"] = VnPayLibrary.HmacSha512(Secret, VnPayLibrary.BuildQueryString(callback));

            var result = await _processor.ProcessAsync(callback, "IPN");

            Assert.Equal("97", result.RspCode);
            Assert.Equal(OrderStatus.Pending, LoadOrder().Status);
        }

        [Fact]
        public async Task TC04_InvalidAmountKeepsPaymentPending_ForLaterValidIpn()
        {
            var badAmount = SignedCallback(TxnRef, 12300000);
            Assert.Equal("04", (await _processor.ProcessAsync(badAmount, "IPN")).RspCode);
            Assert.Equal(PaymentStatus.Pending, LoadOrder().Payments.Single().Status);

            var valid = SignedCallback(TxnRef, 15000000);
            Assert.Equal("00", (await _processor.ProcessAsync(valid, "IPN")).RspCode);
            Assert.Equal(OrderStatus.Paid, LoadOrder().Status);
        }

        [Fact]
        public async Task TC01_MissingTransactionNumber_LeavesPaymentPending()
        {
            var callback = SignedCallback(TxnRef, 15000000);
            callback.Remove("vnp_TransactionNo");
            callback["vnp_SecureHash"] = VnPayLibrary.HmacSha512(Secret, VnPayLibrary.BuildQueryString(callback));

            var result = await _processor.ProcessAsync(callback, "IPN");
            Assert.Equal("99", result.RspCode);
            Assert.Equal(OrderStatus.Pending, LoadOrder().Status);
        }

        [Fact]
        public async Task TC01_MissingStatusFields_LeavesPaymentPending()
        {
            var callback = SignedCallback(TxnRef, 15000000);
            callback.Remove("vnp_TransactionStatus");
            callback["vnp_SecureHash"] = VnPayLibrary.HmacSha512(Secret, VnPayLibrary.BuildQueryString(callback));

            var result = await _processor.ProcessAsync(callback, "IPN");
            Assert.Equal("99", result.RspCode);
            Assert.Equal(OrderStatus.Pending, LoadOrder().Status);
        }

        [Fact]
        public async Task TC06_ReturnBeforeIpn_NeverChangesOrderStatus()
        {
            var config = Options.Create(new VnPayConfig
            {
                TmnCode = "TESTTMN1",
                HashSecret = Secret,
                ReturnUrl = "https://localhost/Payment/VnPayReturn"
            });
            var controller = new VnPayMvc.Web.Controllers.PaymentController(
                _db, new VnPayService(config), _processor, config,
                NullLogger<VnPayMvc.Web.Controllers.PaymentController>.Instance);
            var context = new Microsoft.AspNetCore.Http.DefaultHttpContext();
            var callback = SignedCallback(TxnRef, 15000000);
            context.Request.Query = new Microsoft.AspNetCore.Http.QueryCollection(
                callback.ToDictionary(x => x.Key,
                    x => new Microsoft.Extensions.Primitives.StringValues(x.Value)));
            controller.ControllerContext = new Microsoft.AspNetCore.Mvc.ControllerContext { HttpContext = context };
            controller.TempData = new TempDataDictionary(context, new NoOpTempDataProvider());

            var action = await controller.VnPayReturn();

            var redirect = Assert.IsType<Microsoft.AspNetCore.Mvc.RedirectToActionResult>(action);
            Assert.Equal("Result", redirect.ActionName);
            Assert.Equal(OrderStatus.Pending, LoadOrder().Status);
            Assert.Equal(PaymentStatus.Pending, LoadOrder().Payments.Single().Status);
        }

        [Fact]
        public async Task TC09_SignedCancellationReturn_DoesNotChangeDatabaseBeforeIpn()
        {
            var config = Options.Create(new VnPayConfig
            {
                TmnCode = "TESTTMN1", HashSecret = Secret,
                ReturnUrl = "https://localhost/Payment/VnPayReturn"
            });
            var callback = SignedCallback(TxnRef, 15000000, "24", "02");
            var context = new DefaultHttpContext();
            context.Request.Query = new QueryCollection(
                callback.ToDictionary(x => x.Key,
                    x => new Microsoft.Extensions.Primitives.StringValues(x.Value)));
            var controller = new VnPayMvc.Web.Controllers.PaymentController(
                _db, new VnPayService(config), _processor, config,
                NullLogger<VnPayMvc.Web.Controllers.PaymentController>.Instance)
            {
                ControllerContext = new Microsoft.AspNetCore.Mvc.ControllerContext { HttpContext = context },
                TempData = new TempDataDictionary(context, new NoOpTempDataProvider())
            };
            var result = await controller.VnPayReturn();
            Assert.IsType<Microsoft.AspNetCore.Mvc.RedirectToActionResult>(result);
            var order = LoadOrder();
            Assert.Equal(OrderStatus.Pending, order.Status);
            Assert.Equal(PaymentStatus.Pending, order.Payments.Single().Status);
        }

        [Fact]
        public async Task TC05_LateFailureCallback_DoesNotOverwritePaid()
        {
            await _processor.ProcessAsync(SignedCallback(TxnRef, 15000000), "IPN");
            var late = await _processor.ProcessAsync(SignedCallback(TxnRef, 15000000, "24", "02"), "IPN");

            Assert.Equal("02", late.RspCode);
            var order = LoadOrder();
            Assert.Equal(OrderStatus.Paid, order.Status);
            Assert.Equal(PaymentStatus.Success, order.Payments.Single().Status);
        }
    }
}
