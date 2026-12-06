# QUY TRÌNH THANH TOÁN HAI CHIỀU – THỜI ĐIỂM GHI CƠ SỞ DỮ LIỆU

**Dự án:** DemoStore, ASP.NET Core MVC, Entity Framework Core, LocalDB và VNPAY Sandbox.

## 1. Nguyên tắc xác nhận

Không nên chờ “nhận tiền rồi mới tạo Order”: website cần Order và mã giao dịch `TxnRef` từ **trước** khi sang VNPAY để có cơ sở đối soát callback, chống ghi trùng và giữ lịch sử nếu giao dịch thất bại. Mặt khác, để không lưu các lần bấm “Mua ngay” rồi đổi ý, ứng dụng dùng **trang Preview KHÔNG GHI DB**; khách chủ động bấm **Đồng ý tạo đơn** mới ghi Order.

| Điểm khách thao tác | Orders (CSDL) | Payments (CSDL) | Ý nghĩa |
|---|---|---|---|
| Danh sách sản phẩm → `Order/Preview` | Không ghi | Không ghi | Chỉ hiển thị thông tin giá từ DB; chưa nhận đơn |
| Từ chối ngay tại Preview | Không ghi | Không ghi | Khách chưa đồng ý tạo đơn |
| Bấm Đồng ý → `POST Order/Create` | `Pending = 0` | Không ghi | Có đơn chờ thanh toán, **chưa thu tiền** |
| Từ chối ở Checkout → `POST Order/Cancel` | `Cancelled = 3` | Không ghi | Đơn được lưu lịch sử hủy, không mở VNPAY |
| Bấm thanh toán → `POST Payment/Create` | `Pending = 0` | `Pending = 0` | Đã tạo tham chiếu `TxnRef`, đã chuyển sang Sandbox |
| Return URL đến trước IPN | Giữ nguyên | Giữ nguyên | Trình duyệt không có thẩm quyền ghi `Paid` |
| IPN hợp lệ: `ResponseCode=00`, `TransactionStatus=00` | `Paid = 1` | `Success = 1` | Server đã xác nhận giao dịch Sandbox thành công |
| IPN hợp lệ: `ResponseCode=24` | `Cancelled = 3` | `Cancelled = 4` | Khách hủy tại VNPAY, đã có record để truy vết |
| IPN hợp lệ: lỗi khác 00/24 | `Failed = 2` | `Failed = 2` | Thanh toán thất bại, khách có thể thử lại |
| Callback sai chữ ký, merchant, TxnRef hoặc amount | Không ghi Paid | Giữ nguyên | Từ chối dữ liệu không đáng tin |
| IPN hợp lệ bị gửi trùng | Không thay đổi | Không thêm bản ghi | Idempotency: chỉ cập nhật lần đầu |

**Các trạng thái được lưu là số nguyên (enum):** `OrderStatus { Pending=0, Paid=1, Failed=2, Cancelled=3 }`; `PaymentStatus { Pending=0, Success=1, Failed=2, Invalid=3, Cancelled=4 }`. Số enum cũ được giữ nguyên để không làm sai dữ liệu của database đang có. Chỉ thêm giá trị 3 và 4, không thêm bảng/cột nên không cần migration cấu trúc cho thay đổi này.

**Rất quan trọng:** Hành động “Từ chối” ở Preview **không tạo bản ghi**, còn “Hủy đơn” sau khi đã đồng ý tạo đơn **có lưu bản ghi `Cancelled`**. Hai tình huống khác nhau và đều phải chứng minh được khi demo.

## 2. Luồng hai chiều

```mermaid
flowchart TD
    A[Chọn sản phẩm] --> B[Xem trước đơn - chưa ghi CSDL]
    B -->|Từ chối| C[Quay về danh sách - không lưu Order/Payment]
    B -->|Đồng ý| D[Tạo Order Pending trong CSDL]
    D -->|Hủy trước thanh toán| E[Order Cancelled - không có Payment]
    D -->|Bấm thanh toán| F[Tạo Payment Pending và TxnRef]
    F --> G[Cổng VNPAY Sandbox]
    G -->|Đồng ý/OTP hoàn tất| H[Return URL + IPN]
    G -->|Khách hủy, mã 24| I[Return URL + IPN]
    G -->|Ngân hàng từ chối/lỗi| J[Return URL + IPN]
    H --> K{IPN đã xác minh chữ ký, terminal, mã tham chiếu, số tiền?}
    I --> K
    J --> K
    K -->|Không hợp lệ/chưa đến| L[Giữ Pending - chờ và đối soát]
    K -->|00 + 00| M[Order Paid, Payment Success]
    K -->|24| N[Order Cancelled, Payment Cancelled]
    K -->|Lỗi khác| O[Order Failed, Payment Failed]
```

Mọi giao dịch ở đây thuộc **Sandbox**, không phải tiền thật. Khi IPN không tới, website không tự công bố đã nhận tiền và không tự cho mở lần thanh toán mới từ giao dịch còn Pending; cần cấu hình IPN HTTPS công khai và đối soát (VNPAY QueryDR khi cần).

## 3. Các file thực hiện

| File | Vai trò |
|---|---|
| `VnPayMvc.Web/Controllers/OrderController.cs` | GET Preview, POST Create, POST Cancel, Checkout, Result |
| `VnPayMvc.Web/Models/OrderPreviewViewModel.cs` | Dữ liệu trang preview, không phải bảng DB |
| `VnPayMvc.Web/Views/Order/Preview.cshtml` | Hiển thị hai nút Đồng ý/Từ chối, chưa có lệnh ghi DB |
| `VnPayMvc.Web/Views/Order/Checkout.cshtml` | Có Order Pending, chọn chuyển sang cổng hoặc hủy trước khi tạo Payment |
| `VnPayMvc.Web/Controllers/PaymentController.cs` | Tạo Payment Pending, Return chỉ hiển thị, IPN xử lý qua service |
| `VnPayMvc.Web/Services/PaymentProcessor.cs` | Xác minh IPN, cập nhật thành công/thất bại/khách hủy và chống callback lặp |
| `VnPayMvc.Web/Views/Order/Result.cshtml` | Thông báo từng trạng thái, lịch sử các Payment, mốc dữ liệu đã ghi |
| `VnPayMvc.Web/Models/Enums/*Status.cs` | Phân biệt Pending, Paid/Success, Failed, Cancelled |

## 4. Kịch bản demo thầy có thể yêu cầu

1. **TC07 – Từ chối trước khi lưu:** Chọn sản phẩm → Preview → bấm *Từ chối*. Trước và sau: số bản ghi `Orders`/`Payments` không tăng.
2. **TC01a – Đồng ý tạo đơn:** Preview → *Đồng ý – Tạo đơn hàng*. Kiểm tra `Orders` có bản ghi mới `Status=0`, `Payments` chưa có record thuộc đơn này.
3. **TC08 – Hủy ở Checkout:** Bấm *Từ chối – Hủy đơn trước khi thanh toán*. CSDL `Orders.Status=3`, không có Payment.
4. **TC01b – Bắt đầu trả tiền:** Với đơn mới, bấm *Thanh toán qua VNPAY*. Database tạo `Payments.Status=0` với `TxnRef`, `Orders.Status=0`.
5. **TC01 – Đồng ý trên Sandbox:** Dùng thẻ test và OTP do VNPAY cung cấp; cần IPN chạy thật thì trạng thái mới thành `Orders.Status=1` / `Payments.Status=1`.
6. **TC09 – Từ chối trên VNPAY:** Tạo đơn mới, bấm Hủy trên cổng. Khi IPN được nhận và xác minh mã `24`: `Orders.Status=3`, `Payments.Status=4`. Trước khi IPN tới có thể vẫn Pending.
7. **TC02 – Thất bại:** Giao dịch bị từ chối do ngân hàng hoặc lỗi khác, IPN hợp lệ cập nhật `2/2`. Cho phép thử lại với TxnRef mới sau khi có kết quả xác minh.
8. **TC05/06 – Giao dịch lặp và Return trước IPN:** Xác nhận hệ thống không bị ghi hai lần, không coi Return đơn thuần là Paid.

### Truy vấn LocalDB để chụp minh chứng

```sql
SELECT TOP (30) Id, OrderCode, ProductId, Quantity, TotalAmount,
       Status, CreatedAt, PaidAt
FROM dbo.Orders ORDER BY Id DESC;

SELECT TOP (50) Id, OrderId, TxnRef, Amount, Status,
       ResponseCode, TransactionStatus, TransactionNo, CreatedAt, PaidAt
FROM dbo.Payments ORDER BY Id DESC;
```

Đơn vị và ảnh chứng minh phải che thông tin bí mật (HashSecret, API token). Lưu ảnh vào `Testing/Evidence/TC07/` tới `TC09/`; đặt tên rõ lúc **trước/sau** hành động để thầy thấy sự khác biệt.

## 5. Điểm nổi bật trong bản demo

- **Quyết định hai chiều trước khi ghi đơn**: Preview chỉ đọc DB, đồng ý mới tạo Order, từ chối không lưu.
- **Khác biệt Order và Payment**: đơn được lưu trước, tiền chỉ được xác nhận sau IPN.
- **Hai tình huống hủy khác nhau**: hủy tại cửa hàng trước khi mở cổng vs hủy trong VNPAY đã có lịch sử Payment.
- **Dấu vết kiểm chứng**: trang Result hiển thị mã đơn, TxnRef, mã phản hồi và lịch sử các lần thử.
- **Không ghi Paid giả**: Return trước IPN vẫn Pending; sai chữ ký, số tiền, terminal bị từ chối.
- **Không tự thanh toán lại một giao dịch chưa rõ kết quả**: phải đối soát, giảm rủi ro thu tiền hai lần.

## 6. Giới hạn của phiên bản demo

Không khẳng định đã chạy giao dịch thật hoặc tất cả ca kiểm thử đã PASS chỉ vì có code và test. Việc cổng gửi IPN tới máy nhóm đòi hỏi public HTTPS callback, Merchant Sandbox cấu hình đúng và quyền truy cập mạng. Trong trường hợp mất IPN, chưa tích hợp tự động gọi API QueryDR để đối soát; phải kiểm tra thủ công trên Merchant Sandbox hoặc mở rộng chức năng này. Không sử dụng source demo để thu tiền production khi chưa có kiểm thử bảo mật, kiểm toán, bảo vệ dữ liệu và cơ chế reconciliation đầy đủ.

**Nguồn kỹ thuật:** [Mô hình kết nối VNPAY](https://sandbox.vnpayment.vn/apis/docs/mo-hinh-ket-noi/); [FAQ Return URL và IPN](https://sandbox.vnpayment.vn/apis/docs/faqs/); [Bảng mã lỗi 24](https://sandbox.vnpayment.vn/apis/docs/bang-ma-loi/).
