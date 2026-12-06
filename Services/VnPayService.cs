using Microsoft.Extensions.Options;
using VnPayMvc.Web.Config;
using VnPayMvc.Web.Helpers;
using VnPayMvc.Web.Models;

namespace VnPayMvc.Web.Services
{
    public interface IVnPayService
    {
        bool IsConfigured { get; }

        /// <summary>Tạo URL chuyển sang VNPAY Sandbox cho một Payment của Order đã tồn tại trong DB.</summary>
        string CreatePaymentUrl(Order order, Payment payment, string ipAddress);

        /// <summary>Kiểm tra chữ ký dữ liệu VNPAY trả về (Return URL hoặc IPN).</summary>
        bool ValidateSignature(IDictionary<string, string> vnpParams);

        /// <summary>Callback phải thuộc đúng terminal/merchant đã cấu hình.</summary>
        bool MatchesMerchant(IDictionary<string, string> vnpParams);

        /// <summary>Quy đổi VND sang đơn vị VNPAY (x100).</summary>
        long ToVnpayAmount(decimal amountVnd);
    }

    public class VnPayService : IVnPayService
    {
        private readonly VnPayConfig _config;

        public VnPayService(IOptions<VnPayConfig> options)
        {
            _config = options.Value;
        }

        public bool IsConfigured => _config.IsConfigured;

        public long ToVnpayAmount(decimal amountVnd)
        {
            if (amountVnd < 5000m || amountVnd > 9999999999m || decimal.Truncate(amountVnd) != amountVnd)
                throw new ArgumentOutOfRangeException(nameof(amountVnd), "Số tiền phải là VND nguyên, >= 5.000 và nằm trong phạm vi VNPAY hỗ trợ.");
            return checked((long)(amountVnd * 100m));
        }

        public string CreatePaymentUrl(Order order, Payment payment, string ipAddress)
        {
            if (!_config.IsConfigured)
            {
                throw new InvalidOperationException(
                    "Chưa cấu hình VnPay:TmnCode / VnPay:HashSecret (dùng User Secrets hoặc biến môi trường).");
            }

            // VNPAY dùng giờ Việt Nam (GMT+7), định dạng yyyyMMddHHmmss.
            var vnNow = DateTime.UtcNow.AddHours(7);

            var data = new Dictionary<string, string>
            {
                ["vnp_Version"] = _config.Version,
                ["vnp_Command"] = _config.Command,
                ["vnp_TmnCode"] = _config.TmnCode,
                ["vnp_Amount"] = ToVnpayAmount(payment.Amount).ToString(),
                ["vnp_CreateDate"] = vnNow.ToString("yyyyMMddHHmmss"),
                ["vnp_CurrCode"] = _config.CurrCode,
                ["vnp_IpAddr"] = ipAddress,
                ["vnp_Locale"] = _config.Locale,
                // Không dấu, không ký tự đặc biệt để tránh lỗi chữ ký phía Sandbox.
                ["vnp_OrderInfo"] = "Thanh toan don hang " + order.OrderCode,
                ["vnp_OrderType"] = _config.OrderType,
                ["vnp_ReturnUrl"] = _config.ReturnUrl,
                ["vnp_ExpireDate"] = vnNow.AddMinutes(_config.ExpireMinutes).ToString("yyyyMMddHHmmss"),
                ["vnp_TxnRef"] = payment.TxnRef
            };

            var query = VnPayLibrary.BuildQueryString(data);
            var secureHash = VnPayLibrary.HmacSha512(_config.HashSecret, query);

            return $"{_config.BaseUrl}?{query}&{VnPayLibrary.SecureHashKey}={secureHash}";
        }

        public bool MatchesMerchant(IDictionary<string, string> vnpParams) =>
            vnpParams.TryGetValue("vnp_TmnCode", out var incoming) &&
            string.Equals(incoming, _config.TmnCode, StringComparison.Ordinal);

        public bool ValidateSignature(IDictionary<string, string> vnpParams)
        {
            if (!_config.IsConfigured) return false;
            if (!vnpParams.TryGetValue(VnPayLibrary.SecureHashKey, out var receivedHash)) return false;
            // HMAC-SHA512: 64 bytes = 128 ký tự hex. Loại đầu vào không đúng dạng trước khi so sánh.
            if (receivedHash.Length != 128 || !receivedHash.All(Uri.IsHexDigit)) return false;

            var expectedHash = VnPayLibrary.HmacSha512(_config.HashSecret, VnPayLibrary.BuildQueryString(vnpParams));
            return VnPayLibrary.SecureEquals(expectedHash, receivedHash);
        }
    }
}
