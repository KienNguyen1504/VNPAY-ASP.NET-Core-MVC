using VnPayMvc.Web.Models.Enums;

namespace VnPayMvc.Web.Models
{
    public class Order
    {
        public int Id { get; set; }

        /// <summary>Mã đơn duy nhất, chỉ gồm chữ + số (dùng làm tiền tố của vnp_TxnRef).</summary>
        public string OrderCode { get; set; } = string.Empty;

        public int ProductId { get; set; }
        public Product? Product { get; set; }

        public int Quantity { get; set; } = 1;

        /// <summary>Tổng tiền (VND) do backend tự tính từ giá trong DB.</summary>
        public decimal TotalAmount { get; set; }

        public OrderStatus Status { get; set; } = OrderStatus.Pending;
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public DateTime? PaidAt { get; set; }

        public List<Payment> Payments { get; set; } = new();
    }
}
