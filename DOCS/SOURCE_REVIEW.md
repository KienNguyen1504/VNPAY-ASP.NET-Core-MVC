# ĐỐI CHIẾU YÊU CẦU – MÃ NGUỒN ĐỒ ÁN NHÓM 7

**Nguồn yêu cầu:** `Phát triển ứng dụng TMĐT - Nhóm 7.xlsx` (sheet **Thuyết trình cộng điểm**).  
**Nguồn so sánh:** file ZIP `VNPAY-ASP.NET-Core-MVC.zip` người dùng cung cấp ngày 23/11/2026.  
**Bản phát triển:** bản ZIP đầu ra sau đợt sửa lỗi, không thay thế bằng chứng giao dịch Sandbox.  
**Mục tiêu:** demo thật trên môi trường **VNPAY Sandbox**; không thực hiện thanh toán bằng tiền thật.

## A. Đối chiếu triển khai

| Yêu cầu | File chính trong source | Đánh giá sau bổ sung | Bằng chứng cần lấy trên máy nhóm |
|---|---|---|---|
| .NET 10, MVC, Razor + Bootstrap | `VnPayMvc.Web.csproj`, `Program.cs`, `Views`, `wwwroot` | Đã có mã nguồn | `dotnet --info`, ảnh website chạy |
| Product/Order/Payment + trạng thái | `Models/`, `Models/Enums/`, `Data/ApplicationDbContext.cs` | Đã có mã nguồn | Bảng mô tả Model/ERD; kiểm tra schema SQL |
| EF Core / LocalDB, migration, seed 3–5 sản phẩm | `Data/DbInitializer.cs`, `Migrations/`, `appsettings.json` | Có cấu hình SQL Server LocalDB và 4 sản phẩm | Ảnh SSMS/SQL truy vấn sau migrate trên Windows |
| Tạo đơn, giá backend | `Controllers/OrderController.cs`, `Views/Products/Index.cshtml` | Có tính giá từ DB; mã đơn ngẫu nhiên + unique index | Ảnh tạo đơn và hàng Orders |
| Trang checkout và kết quả từ DB | `Views/Order/Checkout.cshtml`, `Result.cshtml` | Có; truy cập dùng `id` + `code` để tránh dò ID | Ảnh Pending/Failed/Paid |
| Cấu hình VNPAY không hardcode secret | `Config/VnPayConfig.cs`, `Program.cs` | Có Options/User Secrets; endpoint test chỉ Development | Ảnh `/api/test-config` đã che thông tin |
| URL thanh toán Sandbox, vnp_Amount x100, HMAC-SHA512 | `Services/VnPayService.cs`, `Helpers/VnPayLibrary.cs` | Có mã ký và kiểm tra | VNPAY Sandbox nhận URL, hiển thị đúng số tiền |
| Redirect, Return URL và IPN | `Controllers/PaymentController.cs` | Có route; **chỉ IPN được cập nhật DB** | Public HTTPS IPN trong Merchant, bằng chứng callback thực tế |
| Verify chữ ký, TmnCode, TxnRef, amount, state | `Services/PaymentProcessor.cs` | Đã bổ sung kiểm tra và loại bỏ việc đổi state khi amount sai | TC03, TC04, ảnh DB trước/sau |
| Idempotency | `PaymentProcessor.cs`, DB unique `TxnRef`, conditional update | Có bảo vệ xử lý lặp; kiểm thử thực tế vẫn cần | TC05 lặp callback, `Payments` không tăng |
| Trạng thái Pending khi Return trước IPN | `PaymentController.VnPayReturn`, `Views/Order/Result.cshtml` | Không bao giờ ghi Paid ở Return; trang đọc DB | TC06 với IPN bị trễ |
| Quyết định đồng ý/từ chối trước khi ghi CSDL | `OrderController.Preview`, `Views/Order/Preview.cshtml` | Preview chỉ đọc DB; nhấn Từ chối không tạo Order | TC07 và ảnh DB trước/sau |
| Hủy đơn sau khi tạo nhưng trước VNPAY | `OrderController.Cancel`, `Views/Order/Checkout.cshtml` | Order Cancelled, chưa có Payment | TC08 và SQL |
| Hủy giao dịch tại VNPAY | `PaymentProcessor`, `Result.cshtml` | IPN mã 24 xác minh → Order/Payment Cancelled | TC02/TC09 trên Sandbox |
| Log an toàn | `PaymentProcessor.cs`, `PaymentController.cs` | Log tham chiếu/trạng thái; không log HashSecret/thẻ | Log đã che thông tin |
| CI/unit tests | `VnPayMvc.Tests/`, `.github/workflows/dotnet-ci.yml` | Đã thêm unit test và workflow CI | Kết quả `dotnet test` / GitHub Actions |
| Test plan TC01–TC06 | `Testing/TestPlan.md`, `Testing/Evidence/TCxx/` | Có ma trận và chỗ lưu evidence; **chưa kiểm thử thật** | Nhóm tự chạy Sandbox và lưu ảnh/log |

## B. Các vấn đề quan trọng đã xử lý

1. **Không cho Return URL xác nhận thanh toán:** Chỉ IPN server-to-server có chữ ký hợp lệ mới thay đổi trạng thái Order/Payment. Không còn tùy chọn `ConfirmOnReturn=true`, vì làm sai nguyên tắc TC06.
2. **Kiểm tra merchant:** Không nhận callback dù có chữ ký nếu `vnp_TmnCode` không khớp cấu hình.
3. **Kiểm tra dữ liệu đầy đủ:** Cần trạng thái phản hồi, giao dịch phải tồn tại, số tiền phải khớp cả Payment và Order; kết quả thành công cần `vnp_TransactionNo`.
4. **Bảo toàn trạng thái khi dữ liệu IPN sai:** Với sai số tiền/thiếu dữ liệu, trả lỗi nhưng không đóng giao dịch Pending; VNPAY có thể gửi lại callback hợp lệ.
5. **Mã đơn khó dự đoán:** OrderCode dựa trên GUID (cắt 24 ký tự hex), DB có unique index; giao diện đơn cần cả `id` và `code`.
6. **Hạn chế thanh toán nhiều lần:** Check Payment Pending trong transaction `Serializable`; dù link hết hạn, chưa rõ kết quả vẫn **không** cho tạo giao dịch mới cho đến khi đối soát. TxnRef độc lập bằng GUID.
7. **Chống callback trễ:** Callback thất bại của Payment cũ không tự động ghi đè Order đang có Payment mới Pending.
8. **Thêm kiểm thử tự động:** Test preview không ghi CSDL, cancel trước Payment, VNPAY mã 24/failed khác nhau, Return trước IPN, chống ghi trùng và kiểm tra chữ ký/terminal.

## C. Chưa thể xác nhận 100% trong môi trường tạo file

- **Không thể chạy `dotnet restore`, `dotnet build`, `dotnet test`:** Máy xử lý hiện tại không cài .NET SDK; không có khả năng truy cập Internet để tải .NET SDK/NuGet.
- **Không thể xác nhận LocalDB, migration chạy thật:** SQL Server LocalDB chỉ hỗ trợ Windows, cần máy Windows đã cài LocalDB. Migration hiện là file tạo thủ công trong ZIP gốc; `Program.cs` vẫn tạm bỏ qua cảnh báo `PendingModelChangesWarning`. Nhóm cần dùng `dotnet ef migrations has-pending-model-changes` và scaffold lại nếu có sai khác trước nghiệm thu.
- **Không có tài khoản/secret VNPAY Sandbox của nhóm:** Không thể mở giao dịch VNPAY thật, xác minh IPN HTTPS công khai hoặc lưu bằng chứng TC01/TC02 tại đây.
- **Không thể bảo đảm 100% an toàn/production:** Bài tập là website demo sandbox; các chức năng login, giỏ hàng, quản lý kho, giao hàng, hoàn tiền, production nằm ngoài MVP trong rubric.
- **Rủi ro vận hành còn lại:** Public tunnel HTTPS/IPN phụ thuộc quyền cấu hình Merchant và tính ổn định tunnel; một giao dịch thành công muộn trên link cũ cần đối soát thủ công nếu xuất hiện nhiều lần thử khác nhau.

## D. Chạy nghiệm thu cần thiết

Theo thứ tự: 

1. Máy Windows cài .NET 10 SDK + SQL Server LocalDB → `dotnet test` và `dotnet run --launch-profile https`.
2. Xác nhận 4 sản phẩm trong Products, tạo đơn và đối chiếu DB (`TotalAmount = Price × Quantity`).
3. Điền TmnCode/HashSecret qua User Secrets, test tạo URL và redirect Sandbox, thông số số tiền.
4. Chạy tunnel HTTPS công khai và cấu hình IPN cho đúng Terminal Sandbox, giữ `vnp_ReturnUrl` là địa chỉ truy cập từ trình duyệt.
5. Chạy **TC01–TC06** lần lượt, chụp ảnh trước/sau DB và kết quả, điền PASS/FAIL **chỉ theo thực tế**.
6. Đối chiếu ảnh/demo với tài liệu report và slide; không sửa trạng thái test thành PASS bằng suy đoán.

**Tài liệu chính thức VNPAY:** https://sandbox.vnpayment.vn/apis/docs/thanh-toan-pay/pay.html  
**Mô hình IPN/Return:** https://sandbox.vnpayment.vn/apis/docs/mo-hinh-ket-noi/  
**Lưu ý:** Mọi giao dịch ở đây chỉ là giao dịch Sandbox (không trừ tiền thật).
