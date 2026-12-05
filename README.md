# DemoStore – Tích hợp cổng thanh toán VNPAY vào website ASP.NET Core MVC

Đồ án học phần *Phát triển ứng dụng Thương mại điện tử* – Nhóm 7.

Luồng cập nhật: **Chọn sản phẩm → Preview (chưa lưu DB) → khách Đồng ý/Từ chối → tạo Order Pending nếu đồng ý → bấm thanh toán tạo Payment Pending → VNPAY Sandbox → IPN hợp lệ cập nhật Paid/Failed/Cancelled → Result đọc database**. Xem `Docs/THANH_TOAN_HAI_CHIEU_VA_TRANG_THAI_DB.md` để hiểu rõ thời điểm ghi CSDL và hai kiểu hủy.

Công nghệ: .NET 10 · ASP.NET Core MVC · EF Core 10 · SQL Server LocalDB · Razor Views + Bootstrap.

## Cấu trúc
```
VnPayMvc.slnx
├─ VnPayMvc.Web/
│  ├─ Config/VnPayConfig.cs            cấu hình VNPAY (section "VnPay")
│  ├─ Models/                          Product, Order, Payment + OrderStatus, PaymentStatus
│  ├─ Data/                            ApplicationDbContext, DbInitializer (migrate + seed 4 sản phẩm)
│  ├─ Migrations/                      InitialCreate
│  ├─ Helpers/VnPayLibrary.cs          sắp xếp, URL-encode, HMAC-SHA512
│  ├─ Services/
│  │   ├─ VnPayService.cs              tạo URL thanh toán, kiểm tra chữ ký
│  │   └─ PaymentProcessor.cs          xác minh chữ ký → mã đơn → số tiền → trạng thái; chống callback lặp
│  ├─ Controllers/                     Products, Order (Preview/Create/Cancel/Checkout/Result), Payment (Create/VnPayReturn/VnPayIpn)
│  └─ Views/ · wwwroot/
├─ VnPayMvc.Tests/                     unit test mô phỏng callback (TC01–TC05)
└─ Testing/
   ├─ TestPlan.md                      bảng TC01–TC10 (chưa tự điền Pass)
   └─ Evidence/TC01 … TC06/            nơi lưu ảnh, log, dữ liệu test
```

## Chạy lần đầu
Cần **.NET 10 SDK** và **SQL Server LocalDB** (`sqllocaldb info` phải thấy `MSSQLLocalDB`).

```powershell
cd VnPayMvc.Web
dotnet dev-certs https --trust

# Secret do VNPAY cấp cho tài khoản Sandbox của nhóm. KHÔNG commit lên Git.
dotnet user-secrets set "VnPay:TmnCode"    "<TmnCode>"
dotnet user-secrets set "VnPay:HashSecret" "<HashSecret>"

dotnet run --launch-profile https
```
Mở **https://localhost:7017**. Database `VnPayShopDb` được tạo bằng migration và seed 4 sản phẩm lúc khởi động.
Kiểm tra secret đã nạp: https://localhost:7017/api/test-config (chỉ hiện `true/false`).

Chưa đặt secret thì web vẫn chạy; bấm *Thanh toán qua VNPAY* sẽ báo "chưa cấu hình".
Có thể dùng biến môi trường thay User Secrets: `VnPay__TmnCode`, `VnPay__HashSecret`.

Visual Studio: mở `VnPayMvc.slnx` → chọn profile **https** → F5.

## Thanh toán thử trên Sandbox
Thẻ thử nghiệm theo tài liệu VNPAY Sandbox (nếu khác, dùng thông tin VNPAY cấp):
Ngân hàng **NCB** · số thẻ `9704198526191432198` · tên `NGUYEN VAN A` · ngày phát hành `07/15` · OTP `123456`.

## Return URL và IPN
| | Return URL | IPN |
|---|---|---|
| Ai gọi | Trình duyệt người mua | **Máy chủ VNPAY** gọi máy chủ mình |
| Route | `/Payment/VnPayReturn` | `/Payment/VnPayIpn` |
| Vai trò | Kiểm tra chữ ký, đưa người dùng sang trang kết quả | Nguồn **đáng tin** để ghi `Paid` |

**IPN cần URL HTTPS công khai.** Máy chạy `localhost` thì VNPAY không gọi tới được, cần tunnel:
```powershell
cloudflared tunnel --url http://localhost:5091      # hoặc: ngrok http 5091
```
Dán `https://<tunnel>/Payment/VnPayIpn` vào mục cấu hình **IPN URL** trong trang quản trị Merchant Sandbox của VNPAY.
(App đã bật `UseForwardedHeaders` nên chạy sau tunnel không bị redirect HTTPS làm hỏng IPN.)

Khi đang chờ IPN, trang kết quả hiện **Đang chờ xác nhận** và tự tải lại mỗi 5 giây (tối đa 12 lần).

**LƯU Ý BẮT BUỘC:** Không có chế độ "thanh toán thành công chỉ nhờ Return URL". Kể cả khi trình duyệt hoàn thành OTP trên Sandbox, **chỉ IPN đã xác minh** được cập nhật `Paid`. Để demo hoàn chỉnh phải cấu hình public HTTPS IPN trong Merchant Sandbox. Hướng dẫn chi tiết: `Docs/DEMO_SANDBOX_WINDOWS.md`.

## Các điểm an toàn đã cài đặt
- Tổng tiền tính lại ở backend từ giá trong DB; không nhận `TotalAmount` từ trình duyệt.
- Order được lưu chỉ sau bước khách xác nhận; từ chối ngay trên Preview không ghi CSDL; hủy sau tạo đơn giữ lịch sử. `OrderCode` ngẫu nhiên có unique index; trang đơn có mã truy cập không đoán qua ID. `TxnRef` của mỗi Payment sinh bằng GUID, unique index ở DB.
- Chuỗi kiểm tra IPN: **chữ ký → mã merchant → TxnRef tồn tại → số tiền khớp Payment và Order → giao dịch còn Pending → cập nhật**. Sai bước nào cũng **không** ghi `Paid`.
  Phản hồi IPN: `00` ok · `01` không thấy đơn · `02` đã xử lý · `04` sai số tiền · `97` sai chữ ký · `99` lỗi khác.
- Chống callback lặp: cập nhật có điều kiện `Status == Pending` (nguyên tử trong DB) + unique `TxnRef`.
- Trang kết quả chỉ đọc trạng thái từ DB, không dựa vào query string; có lịch sử các lần thử thanh toán. Hủy bên VNPAY được phân biệt với lỗi thanh toán: IPN ResponseCode=24 → Cancelled. Không mở lần thanh toán mới nếu còn Payment Pending chưa đối soát.
- Log chỉ ghi TxnRef / mã phản hồi; không ghi HashSecret, chữ ký, dữ liệu thẻ.

## Chạy unit test
```powershell
dotnet test
```
Unit test dùng HashSecret **giả** với SQLite in-memory; có test giá backend, giả mạo merchant, callback thiếu dữ liệu và Return trước IPN. Đây **không phải** bằng chứng kết nối Sandbox thật. CI GitHub Actions sẽ chạy build + test khi source được đẩy lên GitHub.

## Lỗi thường gặp
| Triệu chứng | Cách xử lý |
|---|---|
| Không kết nối được `(localdb)\MSSQLLocalDB` | `sqllocaldb start MSSQLLocalDB`; cài "SQL Server Express LocalDB" qua Visual Studio Installer. |
| `There is already an object named ...` | DB trùng tên tạo bởi bản code khác. Xóa DB `VnPayShopDb` (SSMS/`sqllocaldb`) hoặc đổi tên DB trong `appsettings.json`. |
| Sandbox báo sai chữ ký (mã 70) | `TmnCode`/`HashSecret` sai hoặc dư khoảng trắng; kiểm tra `/api/test-config`. |
| Trình duyệt cảnh báo HTTPS localhost | `dotnet dev-certs https --trust`. |
| Máy chỉ có .NET 8 | Cài đúng .NET 10 SDK; không tự ý đổi TargetFramework vì nhóm đã chốt .NET 10 trong rubric. |

## Ngoài phạm vi MVP
Đăng nhập, giỏ hàng, quản lý kho, giao hàng, hoàn tiền, thanh toán tiền thật / production.

## Đối chiếu yêu cầu và demo thật

- `Docs/SOURCE_REVIEW.md`: đối chiếu từng mục checklist Excel với code, nêu điểm đã có và phần chưa xác minh.
- `Docs/DEMO_SANDBOX_WINDOWS.md`: hướng dẫn cấu hình, mở tunnel, chạy TC01–TC06, chụp bằng chứng.
- `Docs/SECURITY_LIMITATIONS.md`: giới hạn bảo mật của website demo.
- `.github/workflows/dotnet-ci.yml`: tự động build/test trên GitHub Actions; chỉ hiện Pass sau khi workflow chạy thật.
