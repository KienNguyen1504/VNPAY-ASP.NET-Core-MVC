# KẾT QUẢ KIỂM TRA TĨNH (không phải kiểm thử runtime)

- Ngày kiểm tra: 23/11/2026.
- Số file C# được duyệt dấu ngoặc/cú pháp token: **24**.
- Số bài test xUnit trong project: **20** (đã viết, **chưa chạy**).
- XML project/solution (.csproj, .slnx): **đọc và parse thành công**.
- JSON cấu hình (không tính bin/obj): **parse thành công**.
- Các dấu ngoặc trong mã C# sau khi loại comment/string bằng lexer: **không phát hiện lỗi**.
- Xác nhận từ source: `ConfirmOnReturn` không còn trong mã C#; có `MatchesMerchant`, transaction SERIALIZABLE và `ExecuteUpdateAsync`.

## Chưa thực hiện được trong môi trường này

- `dotnet restore` / `dotnet build`: **CHƯA CHẠY** (không có .NET SDK).
- `dotnet test`: **CHƯA CHẠY** (không có .NET SDK; 20 test là số lượng test định nghĩa trong source, không phải số test PASSED).
- SQL Server LocalDB / migration, seed 4 sản phẩm: **CHƯA CHẠY THỰC TẾ** (máy xử lý không có LocalDB).
- VNPAY Sandbox redirect + callback IPN HTTPS public: **CHƯA CHẠY** (không có secret/tài khoản/URL IPN public được cấu hình).

**Không được dùng tài liệu này thay evidence TC01–TC06 trong báo cáo.**
