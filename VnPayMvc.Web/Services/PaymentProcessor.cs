using System.Globalization;
using Microsoft.EntityFrameworkCore;
using VnPayMvc.Web.Data;
using VnPayMvc.Web.Models.Enums;

namespace VnPayMvc.Web.Services
{
    /// <summary>Kết quả xử lý; cũng là nội dung phản hồi IPN theo đặc tả VNPAY (RspCode / Message).</summary>
    public record PaymentProcessResult(string RspCode, string Message, int? OrderId = null);

    public interface IPaymentProcessor
    {
        Task<PaymentProcessResult> ProcessAsync(IDictionary<string, string> vnpParams, string source);
    }

    public class PaymentProcessor : IPaymentProcessor
    {
        private readonly ApplicationDbContext _db;
        private readonly IVnPayService _vnPay;
        private readonly ILogger<PaymentProcessor> _logger;

        public PaymentProcessor(ApplicationDbContext db, IVnPayService vnPay, ILogger<PaymentProcessor> logger)
        {
            _db = db;
            _vnPay = vnPay;
            _logger = logger;
        }

        private static string? Get(IDictionary<string, string> d, string key) =>
            d.TryGetValue(key, out var value) ? value : null;

        /// <summary>
        /// Chuỗi xác minh theo thứ tự: chữ ký -> mã đơn (TxnRef) -> số tiền -> giao dịch chưa xử lý -> cập nhật.
        /// Chỉ ghi Paid khi mọi bước đều đạt. Callback lặp không tạo bản ghi mới và không ghi đè trạng thái:
        /// cập nhật có điều kiện (Status == Pending) được DB thực hiện nguyên tử.
        /// Log chỉ ghi TxnRef / mã phản hồi, KHÔNG ghi HashSecret, chữ ký hay dữ liệu nhạy cảm.
        /// </summary>
        public async Task<PaymentProcessResult> ProcessAsync(IDictionary<string, string> p, string source)
        {
            var txnRef = Get(p, "vnp_TxnRef");
            var responseCode = Get(p, "vnp_ResponseCode");
            var transactionStatus = Get(p, "vnp_TransactionStatus");

            _logger.LogInformation("[{Source}] Nhận callback VNPAY: TxnRef={TxnRef}, ResponseCode={Rsp}, TransactionStatus={Txn}",
                source, txnRef, responseCode, transactionStatus);

            // 1) Chữ ký
            if (!_vnPay.ValidateSignature(p))
            {
                _logger.LogWarning("[{Source}] Sai chữ ký. TxnRef={TxnRef}", source, txnRef);
                return new PaymentProcessResult("97", "Invalid signature");
            }

            // Chỉ chấp nhận callback thuộc terminal/merchant đã được cấu hình.
            if (!_vnPay.MatchesMerchant(p))
            {
                _logger.LogWarning("[{Source}] Mã terminal không khớp. TxnRef={TxnRef}", source, txnRef);
                return new PaymentProcessResult("97", "Invalid merchant");
            }

            // Callback thiếu trường trạng thái không được biến thành một lần thanh toán thất bại.
            if (string.IsNullOrWhiteSpace(responseCode) || responseCode.Length != 2 ||
                string.IsNullOrWhiteSpace(transactionStatus) || transactionStatus.Length != 2)
            {
                return new PaymentProcessResult("99", "Missing payment status");
            }

            // 2) Mã đơn / mã tham chiếu có tồn tại không
            if (string.IsNullOrWhiteSpace(txnRef))
            {
                return new PaymentProcessResult("01", "Order not found");
            }

            var payment = await _db.Payments.AsNoTracking().FirstOrDefaultAsync(x => x.TxnRef == txnRef);
            if (payment == null)
            {
                _logger.LogWarning("[{Source}] Không tìm thấy giao dịch. TxnRef={TxnRef}", source, txnRef);
                return new PaymentProcessResult("01", "Order not found");
            }

            // 3) Số tiền khớp DB (VNPAY gửi số tiền x100)
            var parsedAmount = long.TryParse(Get(p, "vnp_Amount"), NumberStyles.None,
                CultureInfo.InvariantCulture, out var vnpAmount);
            var expectedAmount = _vnPay.ToVnpayAmount(payment.Amount);
            if (!parsedAmount || vnpAmount != expectedAmount)
            {
                _logger.LogWarning("[{Source}] Sai số tiền. TxnRef={TxnRef}, VNPAY={VnpAmount}, DB={DbAmount}",
                    source, txnRef, Get(p, "vnp_Amount"), expectedAmount);
                // GIỮ Pending: callback lỗi không được khóa một giao dịch hợp lệ có thể tới sau.
                // VNPAY có cơ chế retry khi nhận RspCode=04.
                return new PaymentProcessResult("04", "Invalid amount", payment.OrderId);
            }

            var order = await _db.Orders.AsNoTracking().FirstOrDefaultAsync(o => o.Id == payment.OrderId);
            if (order == null || order.TotalAmount != payment.Amount)
            {
                _logger.LogError("[{Source}] Lỗi đối chiếu dữ liệu nội bộ. TxnRef={TxnRef}", source, txnRef);
                return new PaymentProcessResult("99", "Internal order mismatch", payment.OrderId);
            }

            // 4) Giao dịch đã xử lý rồi (callback lặp) -> không làm gì thêm
            if (payment.Status != PaymentStatus.Pending)
            {
                _logger.LogInformation("[{Source}] Callback lặp, bỏ qua. TxnRef={TxnRef}, Status={Status}",
                    source, txnRef, payment.Status);
                return new PaymentProcessResult("02", "Order already confirmed", payment.OrderId);
            }

            // 5) Kết quả từ VNPAY
            var succeeded = responseCode == "00" && transactionStatus == "00";
            // VNPAY ResponseCode=24: khách chủ động hủy giao dịch tại cổng.
            // Khác với thất bại do OTP, số dư hoặc timeout.
            var cancelledByCustomer = responseCode == "24";
            var newPaymentStatus = succeeded ? PaymentStatus.Success :
                cancelledByCustomer ? PaymentStatus.Cancelled : PaymentStatus.Failed;
            if (succeeded && (string.IsNullOrWhiteSpace(Get(p, "vnp_TransactionNo")) ||
                              Get(p, "vnp_TransactionNo") == "0"))
                return new PaymentProcessResult("99", "Missing VNPAY transaction number", payment.OrderId);

            var bankCode = Get(p, "vnp_BankCode");
            var transactionNo = Get(p, "vnp_TransactionNo");
            DateTime? payDate = DateTime.TryParseExact(Get(p, "vnp_PayDate"), "yyyyMMddHHmmss",
                CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed) ? parsed : null;
            DateTime? paidAt = succeeded ? DateTime.Now : null;
            DateTime? paymentPaidAt = succeeded ? (payDate ?? paidAt) : null;

            await using var tx = await _db.Database.BeginTransactionAsync();

            // Chỉ MỘT callback thắng được điều kiện Status == Pending, kể cả khi hai callback đến cùng lúc.
            var updated = await _db.Payments
                .Where(x => x.Id == payment.Id && x.Status == PaymentStatus.Pending)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(x => x.Status, newPaymentStatus)
                    .SetProperty(x => x.ResponseCode, responseCode)
                    .SetProperty(x => x.TransactionStatus, transactionStatus)
                    .SetProperty(x => x.TransactionNo, transactionNo)
                    .SetProperty(x => x.BankCode, bankCode)
                    .SetProperty(x => x.PaidAt, paymentPaidAt));

            if (updated == 0)
            {
                await tx.RollbackAsync();
                return new PaymentProcessResult("02", "Order already confirmed", payment.OrderId);
            }

            if (succeeded)
            {
                if (order.Status == OrderStatus.Paid)
                {
                    _logger.LogWarning("[{Source}] Giao dịch khác báo thành công cho đơn đã Paid: TxnRef={TxnRef}. Cần đối soát thủ công.", source, txnRef);
                }
                await _db.Orders
                    .Where(o => o.Id == payment.OrderId && o.Status != OrderStatus.Paid)
                    .ExecuteUpdateAsync(s => s
                        .SetProperty(o => o.Status, OrderStatus.Paid)
                        .SetProperty(o => o.PaidAt, paidAt));
            }
            else
            {
                // Callback thất bại cũ không được ghi đè trạng thái của một lần thử mới đang Pending.
                var otherPending = await _db.Payments.AsNoTracking()
                    .AnyAsync(p => p.OrderId == payment.OrderId && p.Id != payment.Id &&
                                   p.Status == PaymentStatus.Pending);
                if (!otherPending)
                {
                    await _db.Orders
                        .Where(o => o.Id == payment.OrderId && o.Status == OrderStatus.Pending)
                        .ExecuteUpdateAsync(s => s.SetProperty(o => o.Status,
                            cancelledByCustomer ? OrderStatus.Cancelled : OrderStatus.Failed));
                }
            }

            await tx.CommitAsync();

            _logger.LogInformation("[{Source}] Đã xử lý. TxnRef={TxnRef}, PaymentStatus={Status}", source, txnRef, newPaymentStatus);
            return new PaymentProcessResult("00", "Confirm Success", payment.OrderId);
        }
    }
}
