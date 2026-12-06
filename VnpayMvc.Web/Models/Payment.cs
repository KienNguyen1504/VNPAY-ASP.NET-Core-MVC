using VnPayMvc.Web.Models.Enums;

namespace VnPayMvc.Web.Models
{
    /// <summary>Một lần thanh toán của một Order (mỗi lần thử lại là một Payment mới với TxnRef mới).</summary>
    public class Payment
    {
        public int Id { get; set; }

        public int OrderId { get; set; }
        public Order? Order { get; set; }

        /// <summary>vnp_TxnRef: duy nhất, dùng để nhận diện callback đã xử lý (chống xử lý lặp).</summary>
        public string TxnRef { get; set; } = string.Empty;

        /// <summary>Số tiền VND cần thanh toán, lấy từ Order tại thời điểm tạo.</summary>
        public decimal Amount { get; set; }

        public PaymentStatus Status { get; set; } = PaymentStatus.Pending;

        public string? BankCode { get; set; }
        public string? TransactionNo { get; set; }       // vnp_TransactionNo (mã giao dịch tại VNPAY)
        public string? ResponseCode { get; set; }        // vnp_ResponseCode
        public string? TransactionStatus { get; set; }   // vnp_TransactionStatus

        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public DateTime? PaidAt { get; set; }
    }
}
