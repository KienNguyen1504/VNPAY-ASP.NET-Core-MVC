namespace VnPayMvc.Web.Models.Enums
{
    /// <summary>Trạng thái của MỘT lần thanh toán (một TxnRef).</summary>
    public enum PaymentStatus
    {
        Pending = 0,   // đã chuyển sang VNPAY, chưa có kết quả đã xác minh
        Success = 1,   // VNPAY báo thành công và đã qua mọi bước xác minh
        Failed = 2,    // thất bại khác trường hợp khách chủ động hủy
        Invalid = 3,   // giữ nguyên mã enum dự phòng của phiên bản trước
        Cancelled = 4  // VNPAY xác nhận khách hàng hủy (vnp_ResponseCode = 24)
    }
}
