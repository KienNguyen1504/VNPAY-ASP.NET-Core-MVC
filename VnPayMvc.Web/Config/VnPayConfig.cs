namespace VnPayMvc.Web.Config
{
    /// <summary>
    /// Cấu hình VNPAY (section "VnPay").
    /// TmnCode là mã nhận diện terminal; HashSecret là KHÓA BÍ MẬT.
    /// Có thể cấu hình cả hai qua User Secrets / biến môi trường; không commit HashSecret lên Git.
    /// </summary>
    public class VnPayConfig
    {
        public string TmnCode { get; set; } = string.Empty;
        public string HashSecret { get; set; } = string.Empty;
        public string BaseUrl { get; set; } = "https://sandbox.vnpayment.vn/paymentv2/vpcpay.html";
        public string ReturnUrl { get; set; } = string.Empty;

        public string Version { get; set; } = "2.1.0";
        public string Command { get; set; } = "pay";
        public string CurrCode { get; set; } = "VND";
        public string Locale { get; set; } = "vn";
        public string OrderType { get; set; } = "other";
        public int ExpireMinutes { get; set; } = 15;

        public bool IsConfigured =>
            TmnCode.Length == 8 && TmnCode.All(c =>
                (c >= '0' && c <= '9') || (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z')) &&
            !string.IsNullOrWhiteSpace(HashSecret) &&
            ExpireMinutes is >= 1 and <= 60 &&
            Uri.TryCreate(BaseUrl, UriKind.Absolute, out var gateway) &&
            gateway.Scheme == Uri.UriSchemeHttps &&
            string.Equals(gateway.Host, "sandbox.vnpayment.vn", StringComparison.OrdinalIgnoreCase) &&
            Uri.TryCreate(ReturnUrl, UriKind.Absolute, out var returnUri) &&
            returnUri.Scheme == Uri.UriSchemeHttps;
    }
}
