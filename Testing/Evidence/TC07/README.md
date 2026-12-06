# Evidence TC07

**Ngày chạy:** 03/12/2026 (Windows, .NET 10, SQL Server LocalDB `VnPayShopDb`, https://localhost:7017)

**Loại thử:** Trình duyệt + SQL COUNT

**Kết quả thực tế:** Orders = 11 và Payments = 10 trước và sau khi bấm Từ chối ở Preview.

**Kết luận:** ĐẠT.

**Hình tương ứng trong báo cáo:** Hình 4.15, 4.16

**Tệp trong thư mục này:**
- `TC07_01_db_truoc.png`
- `TC07_02_db_sau.png`

Trạng thái DB trước/sau IPN dùng chung nằm ở `../DB_doi_chieu/`. Mọi gói IPN loại "mô phỏng" do nhóm tự ký bằng khóa Sandbox, không phải IPN thật do VNPAY gửi.

**Không** đưa vào: HashSecret, TmnCode, token, số thẻ đầy đủ, thông tin cá nhân.
