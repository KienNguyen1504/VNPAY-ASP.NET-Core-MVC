# Evidence TC03

**Ngày chạy:** 03/12/2026 (Windows, .NET 10, SQL Server LocalDB `VnPayShopDb`, https://localhost:7017)

**Loại thử:** curl/PowerShell + unit test

**Kết quả thực tế:** RspCode 97 "Invalid signature" (TC03_log.txt). 3 test TC03 đạt trong dotnet test.

**Kết luận:** ĐẠT phần phản hồi; chưa chụp SQL trước/sau riêng cho ca này (DB không đổi chỉ được chứng minh ở mức unit test).

**Hình tương ứng trong báo cáo:** Hình 4.2, 4.4

**Tệp trong thư mục này:**
- `TC03_01_rspcode97.png`
- `TC03_log.txt`

Trạng thái DB trước/sau IPN dùng chung nằm ở `../DB_doi_chieu/`. Mọi gói IPN loại "mô phỏng" do nhóm tự ký bằng khóa Sandbox, không phải IPN thật do VNPAY gửi.

**Không** đưa vào: HashSecret, TmnCode, token, số thẻ đầy đủ, thông tin cá nhân.
