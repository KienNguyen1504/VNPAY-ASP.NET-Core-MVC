# Test plan – TC01 đến TC06

> **Quy ước:** cột *Kết quả thực tế* và *Pass/Fail* chỉ điền SAU khi đã chạy thật và có evidence trong `Testing/Evidence/TCxx/`.
> Chưa chạy thì để "Chưa chạy". Không tự điền Pass.

| ID | Mục tiêu | Điều kiện trước | Bước thực hiện | Kết quả mong đợi | Kết quả thực tế | Pass/Fail | Người test | Evidence |
|---|---|---|---|---|---|---|---|---|
| TC01 | Sandbox thanh toán thành công | Có TmnCode/HashSecret; IPN HTTPS công khai đã đăng ký trong Merchant Sandbox | 1. Mua sản phẩm 2. Thanh toán qua VNPAY bằng thẻ NCB test 3. Hoàn tất OTP | Order = `Paid`, Payment = `Success`, có `TransactionNo`; trang Result hiện "Thanh toán thành công" | Chưa chạy | Chưa chạy | Hưng, Thắng | `Evidence/TC01/` |
| TC02 | Khách hủy giao dịch trên VNPAY | Như TC01 | Ở trang Sandbox bấm **Hủy giao dịch** | Sau IPN hợp lệ mã 24: Order = `Cancelled`, Payment = `Cancelled`; Result cho thử lại | Chưa chạy | Chưa chạy | Hưng, Thắng | `Evidence/TC02/` |
| TC03 | Chữ ký không hợp lệ bị từ chối | App đang chạy | Gọi IPN với `vnp_SecureHash` sai (xem lệnh bên dưới) | IPN trả `{"RspCode":"97"}`; DB không đổi | Chưa chạy | Chưa chạy | Kiên | `Evidence/TC03/` |
| TC04 | Mã đơn / số tiền không khớp | Có HashSecret để ký dữ liệu test | Gửi IPN ký đúng nhưng (a) TxnRef không tồn tại, (b) `vnp_Amount` khác DB | (a) `01`, (b) `04`; Order không `Paid` | Chưa chạy | Chưa chạy | Kiên | `Evidence/TC04/` |
| TC05 | Callback lặp được xử lý idempotent | Đã có 1 giao dịch hợp lệ | Gửi lại **cùng** một IPN hợp lệ nhiều lần | Lần 1 `00`, các lần sau `02`; số bản ghi `Payments` không tăng; Order vẫn `Paid` | Chưa chạy | Chưa chạy | Tuệ | `Evidence/TC05/` |
| TC06 | Người dùng quay lại trước khi IPN xử lý | IPN bị chặn hoặc đến trễ trong môi trường test, Return không được cập nhật DB | Thanh toán xong, về Return URL khi IPN chưa tới | Trang Result hiện "Đang chờ xác nhận", **không** báo thành công; khi IPN tới thì tự cập nhật | Chưa chạy | Chưa chạy | Kiên | `Evidence/TC06/` |

## Bổ sung kiểm thử quyết định hai chiều (trước khi lưu và trên cổng)

| ID | Kịch bản | Bước | CSDL kỳ vọng | Evidence |
|---|---|---|---|---|
| TC07 | Preview rồi từ chối | Mở sản phẩm → Xem trước → Từ chối | Không có bản ghi Order hoặc Payment mới | `Testing/Evidence/TC07/` |
| TC08 | Đồng ý tạo Order nhưng hủy ở Checkout | Preview → Đồng ý → Checkout → Hủy trước VNPAY | Order `Cancelled=3`; không có Payment | `Testing/Evidence/TC08/` |
| TC09 | Hủy trong VNPAY | Preview → Đồng ý → Checkout → VNPAY → Hủy | Trước IPN: `Pending`; sau IPN ký đúng mã 24: Order `Cancelled=3`, Payment `Cancelled=4` | `Testing/Evidence/TC09/` |
| TC10 | Thất bại ngân hàng | VNPAY trả lỗi có ký, khác mã 24 | Order `Failed=2`, Payment `Failed=2`; không Paid | `Testing/Evidence/TC10/` |

**Chú ý:** tất cả ca trên mới là *thiết kế kịch bản*, không tự đánh dấu `Đạt` trước khi thực thi trên browser + LocalDB + tài khoản VNPAY Sandbox. Xem `Docs/THANH_TOAN_HAI_CHIEU_VA_TRANG_THAI_DB.md` để biết truy vấn SQL chụp minh chứng.

## Unit test tự động (mô phỏng, không phải evidence Sandbox)
Thư mục `VnPayMvc.Tests` mô phỏng callback có ký bằng HashSecret **giả** và chạy qua đúng `PaymentProcessor`:

```bash
dotnet test
```

| Test | Liên quan |
|---|---|
| `TC01_ValidSuccessCallback_MarksOrderPaid` | TC01 (logic) |
| `TC02_CustomerCancelsOnVnPay_ChangesBothStatusesToCancelled`, `TC02_BankRejectsPayment_MarksFailedNotCancelled` | TC02 (logic) |
| `TC03_InvalidSignature_*`, `TC03_TamperedField_*` | TC03 |
| `TC04_UnknownOrder_*`, `TC04_AmountMismatch_*` | TC04 |
| `TC05_DuplicateCallback_IsIdempotent`, `TC05_LateFailureCallback_*` | TC05 |

TC06 có unit test `TC06_ReturnBeforeIpn_NeverChangesOrderStatus`; TC07–TC09 có test tại `OrderControllerTests` và `TC09_SignedCancellationReturn_DoesNotChangeDatabaseBeforeIpn`. Tất cả vẫn cần test trình duyệt + IPN Sandbox thật để làm evidence.

## Lệnh test tay cho TC03 (PowerShell, app đang chạy ở https://localhost:7017)
```powershell
curl.exe -k "https://localhost:7017/Payment/VnPayIpn?vnp_TxnRef=ORD0001&vnp_Amount=15000000&vnp_ResponseCode=00&vnp_SecureHash=abc"
# Kỳ vọng: {"RspCode":"97","Message":"Invalid signature"}
```

## Kiểm tra DB sau mỗi test
Database `VnPayShopDb` (SQL Server LocalDB):
```sql
SELECT Id, OrderCode, TotalAmount, Status, PaidAt FROM Orders;
SELECT Id, OrderId, TxnRef, Amount, Status, ResponseCode, TransactionNo FROM Payments;
```
`Orders.Status`: 0=Pending, 1=Paid, 2=Failed, 3=Cancelled. `Payments.Status`: 0=Pending, 1=Success, 2=Failed, 3=Invalid, 4=Cancelled.

## Kết quả thực hiện ngày 03/12/2026
Môi trường: Windows, .NET 10, SQL Server LocalDB `VnPayShopDb`, https://localhost:7017. Nhật ký: `Testing/Evidence/dotnet-test-result.txt` (25/25 test xUnit đạt). Ảnh/log từng ca nằm ở `Testing/Evidence/TCxx/`; đối chiếu CSDL ở `Testing/Evidence/DB_doi_chieu/`.

| Ca | Loại thử | Kết quả | Kết luận |
|----|----------|---------|----------|
| TC01 | Sandbox + IPN mô phỏng | Return Pending; IPN mô phỏng 00 → Paid | Đạt trên luồng mô phỏng; chưa có IPN thật (chưa đạt E2E) |
| TC02 | Sandbox hủy thật + IPN mô phỏng | Mã 24 → Cancelled; mã 51 → Failed | Đạt (IPN mô phỏng) |
| TC03 | curl/PowerShell + unit test | RspCode 97 | Đạt phần phản hồi; chưa có SQL trước/sau riêng |
| TC04 | IPN mô phỏng | 01 (TxnRef lạ), 04 (sai số tiền) | Đạt |
| TC05 | IPN mô phỏng ×2 | 00 rồi 02; Payments không tăng | Đạt (tuần tự) |
| TC06 | Trình duyệt + IPN mô phỏng | Pending → Paid sau IPN | Đạt (IPN mô phỏng) |
| TC07 | Trình duyệt + SQL | Orders 11 / Payments 10 trước và sau | Đạt |
| TC08 | Trình duyệt + SQL | Order 11 Cancelled, không có Payment | Đạt |
| TC09 | Sandbox hủy + IPN mô phỏng 24 | Order Cancelled, Payment Cancelled | Đạt (IPN mô phỏng) |
| TC10 | IPN mô phỏng 51 | Order Failed, Payment Failed | Đạt (IPN mô phỏng) |

Nghiệm thu: **có điều kiện** — còn thiếu IPN thật từ VNPAY (TC01/TC02/TC09/TC10) và SQL trước/sau riêng cho TC03.
