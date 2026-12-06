# HƯỚNG DẪN CHẠY WEBSITE VÀ THANH TOÁN VNPAY SANDBOX THẬT (WINDOWS)

**Phạm vi:** Thử giao dịch trên cổng Sandbox thật, không phải mô phỏng hoặc giao dịch tiền thật. Các bước này **phải thực hiện trên máy nhóm** có mạng, .NET 10 và LocalDB.

## 1. Chuẩn bị trên máy Windows

- .NET SDK 10 (`dotnet --version`), SQL Server Express LocalDB (`sqllocaldb info`), Visual Studio 2022/2026 hỗ trợ target .NET 10 hoặc VS Code + C# extension.
- Tài khoản **Merchant VNPAY Sandbox** được cấp `TmnCode` (mã site) và `HashSecret` (khóa bí mật), quyền cấu hình **IPN URL** tương ứng.
- Cloudflare Tunnel `cloudflared` hoặc `ngrok`, có đường dẫn **HTTPS công khai** ổn định trong buổi thử. URL tạm có thể thay đổi khi khởi động lại.
- Không đặt TmnCode/HashSecret thật trong `appsettings.json`, code hoặc ảnh. Không gửi secret vào chat.

## 2. Cài đặt và chạy application

Tại thư mục gốc solution:

```powershell
dotnet --info
dotnet restore VnPayMvc.slnx
dotnet build VnPayMvc.slnx
dotnet test VnPayMvc.slnx

cd VnPayMvc.Web
dotnet dev-certs https --trust
# Nhập các giá trị THẬT của tài khoản Sandbox do VNPAY cấp:
dotnet user-secrets set "VnPay:TmnCode" "<TMNCODE_CUA_NHOM>"
dotnet user-secrets set "VnPay:HashSecret" "<HASHSECRET_CUA_NHOM>"
dotnet run --launch-profile https
```

Mở **https://localhost:7017** rồi **https://localhost:7017/api/test-config**. Kiểm tra các cờ `TmnCode_Loaded: true`, `HashSecret_Loaded: true`, `SandboxReady: true` và ReturnUrl. `SandboxReady` chỉ kiểm tra định dạng/các trường cấu hình, **không** xác minh VNPAY cấp đúng key. Đây mới là bước kiểm tra chuỗi cấu hình không rỗng, **chưa chứng minh giao dịch VNPAY thành công**.

Mặc định nguồn dữ liệu dùng SQL Server LocalDB: `Server=(localdb)\MSSQLLocalDB;Database=VnPayShopDb`. Khi chạy, ứng dụng gọi `Migrate()` và seed 4 sản phẩm. Nếu lỗi migration, dùng Visual Studio/SSMS và `dotnet ef migrations list`, `dotnet ef migrations has-pending-model-changes` để đối chiếu; **không xóa database đã có dữ liệu thật** mà chưa backup.

## 3. Cấu hình Return URL và IPN để demo thật

Trong **Terminal của Merchant VNPAY Sandbox**, cấu hình **IPN URL** chính xác tới HTTPS công khai của ứng dụng. IPN là request **server VNPAY → server website**. `localhost` **không thể** làm IPN URL cho VNPAY.

Ví dụ mở terminal thứ hai (chạy website HTTP local 5091 song song với HTTPS local 7017):

```powershell
cloudflared tunnel --url http://localhost:5091
# Công cụ sẽ trả về URL dạng https://xxxx.trycloudflare.com
```

Sử dụng URL này làm IPN URL trong Merchant Sandbox:

```text
https://xxxx.trycloudflare.com/Payment/VnPayIpn
```

**Return URL** thường là địa chỉ quay lại trình duyệt sau thanh toán. Nếu chỉ demo trên cùng máy Windows, cấu hình hiện tại `https://localhost:7017/Payment/VnPayReturn` có thể dùng. Nếu demo trên thiết bị khác hoặc VNPAY yêu cầu đăng ký URL theo domain, đặt ReturnUrl là URL HTTPS công khai và lưu qua User Secrets:

```powershell
dotnet user-secrets set "VnPay:ReturnUrl" "https://xxxx.trycloudflare.com/Payment/VnPayReturn"
```

**Khởi động lại ứng dụng** sau khi thay User Secrets. Nếu IPN URL đổi do tunnel restart, cập nhật lại cấu hình Terminal. Trình duyệt và Merchant phải dùng cùng thời điểm cấu hình.

**Kiểm tra route public:** Truy cập `https://xxxx.trycloudflare.com/Payment/VnPayIpn` không kèm chữ ký; endpoint sẽ trả JSON `RspCode=97` là dấu hiệu route có thể truy cập. Đây **chưa phải** bằng chứng IPN thật đến từ VNPAY.

## 4. Demo một giao dịch Sandbox thành công (TC01)

1. Mở `/Products`, chọn **Xem và xác nhận mua**. Tại `/Order/Preview`, quan sát hai nút: **Đồng ý – Tạo đơn hàng** và **Từ chối – Không lưu CSDL**.
2. Bấm **Đồng ý** để có Order `Pending` trong LocalDB. Chuyển tới `/Order/Checkout?id=...&code=...`, ghi lại mã đơn/tổng tiền. Trên Checkout, nếu bấm **Hủy đơn trước thanh toán** thì Order thành `Cancelled` nhưng chưa có Payment. Để test TC01 hãy dùng đơn mới và không hủy ở đây.
3. Bấm **Thanh toán qua VNPAY**. Trình duyệt được chuyển sang `https://sandbox.vnpayment.vn/paymentv2/vpcpay.html?...`.
4. Đối chiếu tổng tiền trên trang Sandbox với `Orders.TotalAmount`. VNPAY request có `vnp_Amount = TotalAmount × 100`.
5. Sử dụng dữ liệu test VNPAY cung cấp tại thời điểm demo; hoàn tất OTP hoặc thanh toán QR test.
6. Sau thanh toán, Return URL chỉ dẫn đến trang `/Order/Result`: nếu IPN chưa đến, trang hiển thị **Pending**. Khi nhận IPN hợp lệ, DB cập nhật Order `Paid`, Payment `Success`; trang tự cập nhật.
7. Chụp ảnh trình duyệt, các hàng Order/Payment, và log IPN đã che thông tin nhạy cảm.

## 5. Kiểm tra bằng SQL Server Management Studio hoặc SQL query

```sql
SELECT o.Id, o.OrderCode, o.Quantity, o.TotalAmount, o.Status, o.PaidAt,
       p.Name AS ProductName, p.Price AS DatabaseUnitPrice
FROM Orders o JOIN Products p ON o.ProductId=p.Id ORDER BY o.Id DESC;

SELECT Id, OrderId, TxnRef, Amount, Status, ResponseCode, TransactionStatus,
       TransactionNo, CreatedAt, PaidAt
FROM Payments ORDER BY Id DESC;
```

`OrderStatus`: `0=Pending`, `1=Paid`, `2=Failed`, `3=Cancelled`; `PaymentStatus`: `0=Pending`, `1=Success`, `2=Failed`, `3=Invalid` (enum cũ), `4=Cancelled`. Không chỉnh DB thủ công để giả lập Pass. **Không sửa DB thủ công để tạo bằng chứng PASS.**

## 6. TC02–TC06

- **TC02:** Trên VNPAY Sandbox bấm **Hủy giao dịch**, chờ IPN có mã `vnp_ResponseCode=24`: Order = `Cancelled`, Payment = `Cancelled`, KHÔNG Paid. Nếu IPN chưa đến, giao dịch vẫn `Pending`, không tự chấm PASS.
- **TC03:** Gọi IPN không có chữ ký đúng: `curl.exe -k "https://localhost:7017/Payment/VnPayIpn?vnp_TxnRef=TEST&vnp_Amount=15000000&vnp_SecureHash=BAD"` → `RspCode:97`, DB không đổi.
- **TC04:** Sử dụng unit test với secret giả để phát sinh callback **ký đúng nhưng TxnRef/số tiền sai**; không dùng HashSecret thật làm ví dụ public.
- **TC05:** Từ môi trường test được phép, gửi lặp **cùng callback hợp lệ đã ký**; kiểm tra `Payment` không tạo trùng và dữ liệu DB ổn định. Với IPN thật từ VNPAY, có thể nhờ Merchant hỗ trợ resend test.
- **TC06:** Để browser quay về trước khi IPN tới (chặn tạm endpoint IPN/tunnel, nhưng chỉ trong môi trường test được phép); Result phải hiển thị Pending. Sau khi kết nối IPN trở lại, xác nhận DB chuyển trạng thái. Chạy unit test `TC06_ReturnBeforeIpn_NeverChangesOrderStatus` để kiểm logic.

## 7. TC07–TC10: minh chứng hai chiều theo phản hồi giảng viên

- **TC07:** Mở Preview rồi từ chối. Chụp SQL trước/sau chứng minh **không có Order/Payment mới**.
- **TC08:** Đồng ý tạo đơn rồi hủy ngay Checkout. Chụp Order `Status=3`; Payment của Order đó không tồn tại.
- **TC09:** Đồng ý thanh toán, sang VNPAY, bấm Hủy. Khi IPN hợp lệ mã `24` đến: `Orders.Status=3`, `Payments.Status=4`, `ResponseCode=24`.
- **TC10:** Ngân hàng từ chối/ lỗi giao dịch khác mã 24: `Orders.Status=2`, `Payments.Status=2`.

Những testcase cần chạy bằng Merchant Sandbox có quyền cấu hình IPN. Nếu website chỉ hiện “Đang chờ xác nhận”, đừng sửa CSDL giả lập: kiểm tra tunnel, IPN URL và nhật ký server. Truy cập từ browser không chứng minh IPN đã nhận. Với giao dịch Pending chưa rõ, phải đối soát trước khi cho khách trả lại, không tự mở TxnRef mới.

## 8. Quy tắc ghi kết quả

- `Testing/TestPlan.md` ban đầu đều ghi **Chưa chạy**. Chỉ điền Pass/Fail khi đã thực hiện và có evidence thật.
- Ảnh TC01 phải cho thấy **giao dịch trên Sandbox** và **DB Orders/Payments**.
- Nếu IPN HTTPS chưa đăng ký/không đến, **chưa đạt điều kiện demo E2E** dù có Return và OTP thành công.
- Không để lộ HashSecret, dữ liệu thẻ thật, OTP thật, token hoặc full URL có checksum trong ảnh/nhật ký public.
