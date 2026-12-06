namespace VnPayMvc.Web.Models
{
    /// <summary>
    /// Chỉ dùng để hiển thị trang duyệt đơn, không ánh xạ vào database.
    /// GET Preview chưa tạo Order hay Payment; POST Create mới ghi Order.
    /// </summary>
    public sealed class OrderPreviewViewModel
    {
        public required Product Product { get; init; }
        public int Quantity { get; init; }
        public decimal TotalAmount => Product.Price * Quantity;
    }
}
