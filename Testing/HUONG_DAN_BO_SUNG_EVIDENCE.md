# Bổ sung minh chứng đúng cách cho DemoStore — không thay đổi luồng thanh toán

## 1. Chạy kiểm thử tự động (không cần VNPAY Sandbox)

Trên Windows có .NET 10 SDK, tại thư mục gốc repo:

```powershell
powershell -ExecutionPolicy Bypass -File .\Testing\run-unit-evidence.ps1
```

Script chạy `dotnet restore`, `dotnet build`, toàn bộ xUnit, rồi chạy lọc TC03/04/05/06/07/08. Log và TRX nằm tại `Testing/TestResults/<ngày giờ>/`, thư mục này bị `.gitignore` loại trừ để nhóm xem lại trước khi công bố. Chỉ ghi Pass nếu chương trình thực sự báo đạt; không dùng số test khai báo thay cho số chạy Pass.

## 2. TC03 — sai chữ ký: response HTTP và CSDL

Chạy website `dotnet run --project VnPayMvc.Web --launch-profile https`. Trong terminal khác:

```powershell
powershell -ExecutionPolicy Bypass -File .\Testing\run-tc03-invalid-signature.ps1
```

Script gửi callback với Hash **sai** và `TxnRef` giả, kỳ vọng `RspCode = 97`. Không truyền HashSecret. Chụp kết quả thực tế và truy vấn SQL trước/sau để chứng minh không cập nhật CSDL. Script KHÔNG mô phỏng IPN hợp lệ.

## 3. TC04 và TC05 — test riêng bằng SQLite in-memory

Các unit test đã có trong `VnPayMvc.Tests/PaymentProcessorTests.cs`:

- TC04: `TC04_UnknownOrder_IsRejected` → `01`; `TC04_AmountMismatch_IsRejected_AndNotPaid` → `04`.
- TC05: `TC05_DuplicateCallback_IsIdempotent` → `00`, sau đó `02` và không thêm Payment.

Log `TC04.trx`, `TC05.trx` được tạo bởi script mục 1. Chúng chứng minh logic tại lớp xử lý với dữ liệu thử, **không phải cuộc gọi VNPAY thật**. Nếu cần chứng minh IPN end-to-end, Hưng/Thắng/nhóm phải chạy với Merchant Sandbox và đối chiếu cùng một TxnRef.

## 4. TC07 — chứng minh từ chối Preview không ghi Order/Payment

Mở `Testing/sql/kiem-tra-schema-va-orders-payments.sql` trong SSMS, kết nối `(localdb)\MSSQLLocalDB`, chọn `VnPayShopDb`. Chạy mục 06 và chụp `TC07_01_before.png`. Trên browser mở sản phẩm → Preview → Từ chối. Chạy lại mục 06, chụp `TC07_02_after.png`. Hai số OrdersCount/PaymentsCount phải bằng nhau. Nếu có người khác tạo đơn cùng lúc, không dùng kết quả đếm toàn bảng để kết luận; chạy trên CSDL test riêng.

## 5. Hình 3.38 và Hình 2.4

- Hình 2.4: dùng `Docs/diagrams/HINH_2_4_ERD_SCHEMA_HIEN_TAI.png` thay sơ đồ cũ. File PNG và nguồn `.dot` cùng trong đó.
- Hình 3.38: mở mục 01 (`sys.tables`) và 05 (`LEFT JOIN Orders/Payments`) từ script SQL; cần chụp đủ **Products / Orders / Payments** và hiển thị cả Payment.Status, TxnRef, ResponseCode trong kết quả truy vấn. Không chỉnh ảnh cũ thành bằng chứng giả.

## 6. IPN thật — chỉ nhóm mới nghiệm thu được

- Cấu hình TmnCode/HashSecret bằng User Secrets; không ghi khóa vào repository/report.
- Công khai HTTPS URL trỏ tới web chạy thật: `https://<hostname>/Payment/VnPayIpn` và đăng ký với Merchant Sandbox theo hướng dẫn của đơn vị cấp merchant.
- Chạy **giao dịch mới** trên VNPAY Sandbox, ghi OrderCode/TxnRef phù hợp. Đối chiếu: lịch sử nhận IPN từ hệ thống thật, response, Orders/Payments cùng một TxnRef, trạng thái Pending→Paid/Success.
- Luồng IPN mô phỏng từ PowerShell không thay thế log IPN do VNPAY gửi. Nếu không có bằng chứng IPN thật: TC01 chưa đạt end-to-end, kết luận nghiệm thu phải là “có điều kiện” hoặc “chưa đạt” tùy tiêu chí của giảng viên.

## 7. Ma trận minh chứng bắt buộc

| Ca | Tài liệu và kết quả yêu cầu | Trạng thái khi chưa chạy |
| --- | --- | --- |
| TC01 | Sandbox, IPN thật, Order+Payment before/after | Chưa nghiệm thu E2E |
| TC02 | VNPAY hủy hoặc thất bại thật, thông báo và DB | Chưa chạy |
| TC03 | 97 khi chữ ký sai, log + SQL before/after | Chưa chạy |
| TC04 | 01 sai TxnRef; 04 sai amount; SQL không Paid | Chưa chạy |
| TC05 | 00→02 khi gọi lặp, Payments count không đổi | Chưa chạy |
| TC06 | Result Pending trước IPN, Paid sau IPN hợp lệ | Chưa chạy |
| TC07 | COUNT Orders/Payments trước và sau Preview từ chối | Chưa chạy |
| TC08 | Cancel Checkout → Order.Cancelled, không có Payment | Chưa chạy |
| TC09 | VNPAY hủy mã 24 → hai trạng thái Cancelled | Chưa chạy |
| TC10 | Thất bại hợp lệ → Payment.Failed và Order.Failed nếu phù hợp | Chưa chạy |

Điền tên tệp, người kiểm thử, commit và kết quả thật vào phiếu nghiệm thu. **Không kết luận `ĐẠT` chỉ vì script hay hàm unit test đã được viết.**
