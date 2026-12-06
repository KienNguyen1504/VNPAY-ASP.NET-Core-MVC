using System.Net;
using System.Security.Cryptography;
using System.Text;

namespace VnPayMvc.Web.Helpers
{
    /// <summary>
    /// Tạo / kiểm tra chữ ký VNPAY API 2.1.0 (HMAC-SHA512).
    /// Quy tắc: bỏ tham số rỗng -> sắp xếp theo tên tham số (Ordinal) -> nối key=UrlEncode(value) bằng '&amp;'
    /// -> HMAC-SHA512 bằng HashSecret. Cùng một chuỗi này được dùng khi KÝ và khi KIỂM TRA.
    /// </summary>
    public static class VnPayLibrary
    {
        public const string SecureHashKey = "vnp_SecureHash";
        public const string SecureHashTypeKey = "vnp_SecureHashType";

        /// <summary>Chuỗi query đã sắp xếp + URL-encode, không chứa vnp_SecureHash / vnp_SecureHashType.</summary>
        public static string BuildQueryString(IDictionary<string, string> data)
        {
            var sorted = new SortedDictionary<string, string>(StringComparer.Ordinal);
            foreach (var kv in data)
            {
                if (kv.Key == SecureHashKey || kv.Key == SecureHashTypeKey) continue;
                if (string.IsNullOrEmpty(kv.Value)) continue;
                sorted[kv.Key] = kv.Value;
            }

            return string.Join("&", sorted.Select(kv =>
                WebUtility.UrlEncode(kv.Key) + "=" + WebUtility.UrlEncode(kv.Value)));
        }

        /// <summary>HMAC-SHA512, trả về hex chữ thường.</summary>
        public static string HmacSha512(string secret, string input)
        {
            using var hmac = new HMACSHA512(Encoding.UTF8.GetBytes(secret));
            var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(input));

            var sb = new StringBuilder(hash.Length * 2);
            foreach (var b in hash)
            {
                sb.Append(b.ToString("x2"));
            }
            return sb.ToString();
        }

        /// <summary>So sánh chữ ký không phân biệt hoa/thường, thời gian hằng định.</summary>
        public static bool SecureEquals(string? expected, string? actual)
        {
            if (string.IsNullOrEmpty(expected) || string.IsNullOrEmpty(actual)) return false;

            var a = Encoding.UTF8.GetBytes(expected.ToLowerInvariant());
            var b = Encoding.UTF8.GetBytes(actual.ToLowerInvariant());
            return CryptographicOperations.FixedTimeEquals(a, b);
        }
    }
}
