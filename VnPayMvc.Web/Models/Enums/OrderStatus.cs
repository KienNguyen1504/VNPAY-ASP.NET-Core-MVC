namespace VnPayMvc.Web.Models.Enums
{
    /// <summary>Trạng thái đơn hàng (lưu ở server, là nguồn sự thật duy nhất).</summary>
    public enum OrderStatus
    {
        Pending = 0,   // chờ thanh toán / chờ VNPAY xác nhận
        Paid = 1,      // đã thanh toán: chỉ đặt khi callback đã xác minh đủ chữ ký, mã đơn, số tiền
        Failed = 2,    // ngân hàng/VNPAY phản hồi thất bại, có thể thử lại
        Cancelled = 3  // khách hủy trước khi mở VNPAY, hoặc VNPAY xác nhận hủy (24)
    }
}
