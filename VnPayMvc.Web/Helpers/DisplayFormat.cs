using System.Globalization;

namespace VnPayMvc.Web.Helpers
{
    /// <summary>Định dạng hiển thị dùng chung: 250000 -> "250.000 ₫", thời gian -> "21/11/2026 14:05".</summary>
    public static class DisplayFormat
    {
        private static readonly CultureInfo Vi = CultureInfo.GetCultureInfo("vi-VN");

        public static string ToVnd(this decimal amount) => amount.ToString("#,##0", Vi) + " ₫";

        public static string ToDisplayTime(this DateTime time) => time.ToString("dd/MM/yyyy HH:mm", Vi);
    }
}
