using System.Data;
using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using VnPayMvc.Web.Config;
using VnPayMvc.Web.Data;
using VnPayMvc.Web.Models;
using VnPayMvc.Web.Models.Enums;
using VnPayMvc.Web.Services;

namespace VnPayMvc.Web.Controllers
{
    public class PaymentController : Controller
    {
        // VNPAY yêu cầu đúng key "RspCode" / "Message" -> tắt camelCase mặc định của MVC.
        private static readonly JsonSerializerOptions IpnJson = new() { PropertyNamingPolicy = null };

        private readonly ApplicationDbContext _db;
        private readonly IVnPayService _vnPay;
        private readonly IPaymentProcessor _processor;
        private readonly VnPayConfig _config;
        private readonly ILogger<PaymentController> _logger;

        public PaymentController(
            ApplicationDbContext db,
            IVnPayService vnPay,
            IPaymentProcessor processor,
            IOptions<VnPayConfig> config,
            ILogger<PaymentController> logger)
        {
            _db = db;
            _vnPay = vnPay;
            _processor = processor;
            _config = config.Value;
            _logger = logger;
        }

        /// <summary>Bấm "Thanh toán qua VNPAY": tạo Payment từ Order THẬT trong DB rồi redirect sang Sandbox.</summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(int orderId, string? orderCode)
        {
            var order = await _db.Orders.AsNoTracking().FirstOrDefaultAsync(o => o.Id == orderId);
            if (order == null || !string.Equals(order.OrderCode, orderCode, StringComparison.Ordinal))
            {
                return NotFound();
            }

            if (order.Status == OrderStatus.Paid)
            {
                TempData["Info"] = "Đơn hàng này đã được thanh toán.";
                return RedirectToAction("Result", "Order", new { id = order.Id, code = order.OrderCode });
            }

            // Nếu khách hủy trên website TRƯỚC KHI đi VNPAY thì không được thanh toán đơn đã hủy.
            // Nếu VNPAY đã xác nhận giao dịch bị hủy, Payment vẫn có lịch sử và được thử lại.
            if (order.Status == OrderStatus.Cancelled &&
                !await _db.Payments.AsNoTracking().AnyAsync(p => p.OrderId == order.Id))
            {
                TempData["Warning"] = "Đơn đã hủy trước khi thanh toán; hãy tạo đơn mới nếu muốn mua.";
                return RedirectToAction("Result", "Order", new { id = order.Id, code = order.OrderCode });
            }

            if (!_vnPay.IsConfigured)
            {
                TempData["Error"] = "Website chưa cấu hình VNPAY (TmnCode / HashSecret). Xem README, mục \"Cấu hình secret\".";
                return RedirectToAction("Checkout", "Order", new { id = order.Id, code = order.OrderCode });
            }

            // SERIALIZABLE: các POST đồng thời cùng một Order không được tạo hai payment link còn hiệu lực.
            // Đọc lại trạng thái TRONG transaction: tránh việc hủy đơn cạnh tranh với bước tạo Payment.
            await using var dbTransaction = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
            var freshStatus = await _db.Orders.AsNoTracking().Where(o => o.Id == order.Id)
                .Select(o => o.Status).SingleAsync();
            if (freshStatus == OrderStatus.Paid ||
                (freshStatus == OrderStatus.Cancelled &&
                 !await _db.Payments.AsNoTracking().AnyAsync(p => p.OrderId == order.Id)))
            {
                TempData["Warning"] = "Đơn đã thanh toán hoặc đã hủy trước khi vào VNPAY. Không tạo giao dịch mới.";
                return RedirectToAction("Result", "Order", new { id = order.Id, code = order.OrderCode });
            }
            var latestPending = await _db.Payments.AsNoTracking()
                .Where(p => p.OrderId == order.Id && p.Status == PaymentStatus.Pending)
                .OrderByDescending(p => p.Id).FirstOrDefaultAsync();
            if (latestPending != null)
            {
                // Không tự mở lần thanh toán mới chỉ vì quá thời hạn link: có thể ngân hàng đã trừ tiền
                // nhưng IPN bị mất. Cần đối soát trước để tránh thu tiền hai lần.
                TempData["Warning"] = "Đơn vẫn có giao dịch chưa được xác minh. " +
                    "Vui lòng kiểm tra IPN và đối soát VNPAY (QueryDR nếu cần) trước khi thanh toán lại.";
                return RedirectToAction("Result", "Order", new { id = order.Id, code = order.OrderCode });
            }

            // TxnRef dùng GUID ngẫu nhiên: không phụ thuộc COUNT(payment) nên không trùng khi POST đồng thời.
            var payment = new Payment
            {
                OrderId = order.Id,
                TxnRef = "TX" + Guid.NewGuid().ToString("N").ToUpperInvariant(),
                Amount = order.TotalAmount,
                Status = PaymentStatus.Pending,
                CreatedAt = DateTime.Now
            };

            string url;
            try
            {
                // Tạo URL trước khi ghi DB để lỗi cấu hình không tạo ra Payment mồ côi.
                url = _vnPay.CreatePaymentUrl(order, payment, GetClientIp());
                _db.Payments.Add(payment);
                await _db.SaveChangesAsync();
            }
            catch (ArgumentException ex)
            {
                _logger.LogWarning(ex, "Không thể tạo URL thanh toán cho đơn {OrderId}", order.Id);
                TempData["Error"] = "Dữ liệu thanh toán không hợp lệ. Vui lòng liên hệ quản trị viên.";
                return RedirectToAction("Checkout", "Order", new { id = order.Id, code = order.OrderCode });
            }
            catch (DbUpdateException ex)
            {
                _logger.LogError(ex, "Không tạo được Payment cho đơn {OrderId}", order.Id);
                TempData["Warning"] = "Không thể ghi nhận yêu cầu thanh toán, vui lòng thử lại sau.";
                return RedirectToAction("Checkout", "Order", new { id = order.Id, code = order.OrderCode });
            }

            await _db.Orders
                .Where(o => o.Id == order.Id &&
                    (o.Status == OrderStatus.Failed || o.Status == OrderStatus.Cancelled))
                .ExecuteUpdateAsync(s => s.SetProperty(o => o.Status, OrderStatus.Pending));

            await dbTransaction.CommitAsync();
            _logger.LogInformation("Chuyển sang VNPAY Sandbox: OrderId={OrderId}, TxnRef={TxnRef}", order.Id, payment.TxnRef);
            return Redirect(url);
        }

        /// <summary>
        /// Return URL: người dùng được VNPAY đưa về (luồng trình duyệt). Kiểm tra chữ ký rồi chuyển sang trang Result,
        /// trang đó đọc trạng thái từ DB. Return KHÔNG BAO GIỜ cập nhật Paid: chỉ IPN mới được ghi trạng thái.
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> VnPayReturn()
        {
            var vnp = ReadVnPayParams();

            if (!_vnPay.ValidateSignature(vnp) || !_vnPay.MatchesMerchant(vnp))
            {
                _logger.LogWarning("Return URL: chữ ký không hợp lệ.");
                TempData["Error"] = "Dữ liệu trả về từ VNPAY không hợp lệ (sai chữ ký). Đơn hàng không bị thay đổi.";
                return RedirectToAction("Index", "Products");
            }

            vnp.TryGetValue("vnp_TxnRef", out var txnRef);
            var payment = string.IsNullOrWhiteSpace(txnRef)
                ? null
                : await _db.Payments.AsNoTracking().FirstOrDefaultAsync(p => p.TxnRef == txnRef);

            if (payment == null)
            {
                TempData["Error"] = "Không tìm thấy giao dịch tương ứng.";
                return RedirectToAction("Index", "Products");
            }

            // Return chỉ phục vụ điều hướng. Đối chiếu cả amount theo Payment và Order,
            // nhưng KHÔNG cập nhật DB từ một request xuất phát qua trình duyệt.
            var order = await _db.Orders.AsNoTracking().FirstOrDefaultAsync(o => o.Id == payment.OrderId);
            if (order == null || order.TotalAmount != payment.Amount ||
                !long.TryParse(vnp.GetValueOrDefault("vnp_Amount"), NumberStyles.None,
                    CultureInfo.InvariantCulture, out var callbackAmount) ||
                callbackAmount != _vnPay.ToVnpayAmount(payment.Amount))
            {
                TempData["Error"] = "Thông tin giao dịch không khớp dữ liệu đơn hàng.";
                return RedirectToAction("Index", "Products");
            }

            // Return URL vẫn KHÔNG cập nhật CSDL. Thông báo rõ ý định hủy đã được VNPAY
            // trả về bằng dữ liệu có chữ ký, nhưng cần chờ IPN hoặc đối soát mới xác nhận.
            if (vnp.GetValueOrDefault("vnp_ResponseCode") == "24")
            {
                TempData["Warning"] = "VNPAY vừa báo khách hủy giao dịch (mã 24). " +
                    "Hệ thống đang chờ IPN xác minh để cập nhật CSDL; chưa ghi nhận đã thanh toán.";
            }
            else if (vnp.GetValueOrDefault("vnp_ResponseCode") == "00")
            {
                TempData["Info"] = "Cổng thanh toán trả về kết quả thành công. " +
                    "CSDL chỉ được chuyển sang Paid khi server nhận IPN hợp lệ.";
            }
            else
            {
                TempData["Warning"] = "VNPAY trả về kết quả không thành công. " +
                    "Vui lòng chờ máy chủ đối soát IPN để cập nhật trạng thái chính thức.";
            }

            return RedirectToAction("Result", "Order", new { id = payment.OrderId, code = order.OrderCode });
        }

        /// <summary>IPN: VNPAY gọi server-to-server. Cần URL HTTPS công khai; phản hồi JSON đúng định dạng.</summary>
        [HttpGet]
        public async Task<IActionResult> VnPayIpn()
        {
            try
            {
                var result = await _processor.ProcessAsync(ReadVnPayParams(), "IPN");
                return new JsonResult(new { RspCode = result.RspCode, Message = result.Message }, IpnJson);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "IPN: lỗi không mong muốn khi xử lý callback.");
                return new JsonResult(new { RspCode = "99", Message = "Unknown error" }, IpnJson);
            }
        }

        private Dictionary<string, string> ReadVnPayParams()
        {
            var data = new Dictionary<string, string>();
            foreach (var (key, value) in Request.Query)
            {
                if (key.StartsWith("vnp_", StringComparison.Ordinal))
                {
                    data[key] = value.ToString();
                }
            }
            return data;
        }

        private string GetClientIp()
        {
            var ip = HttpContext.Connection.RemoteIpAddress;
            if (ip == null) return "127.0.0.1";

            if (ip.IsIPv4MappedToIPv6) ip = ip.MapToIPv4();
            if (IPAddress.IsLoopback(ip) || ip.AddressFamily != AddressFamily.InterNetwork)
            {
                return "127.0.0.1";   // "::1" bị Sandbox từ chối
            }
            return ip.ToString();
        }
    }
}
