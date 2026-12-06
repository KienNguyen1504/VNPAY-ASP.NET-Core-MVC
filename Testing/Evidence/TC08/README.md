# Evidence TC08

**Ngày chạy:** 03/12/2026 (Windows, .NET 10, SQL Server LocalDB `VnPayShopDb`, https://localhost:7017)

**Loại thử:** Trình duyệt + SQL

**Kết quả thực tế:** Order Id 11 Status = 3 (Cancelled); không có Payment của OrderId 11; Result báo đơn đã hủy.

**Kết luận:** ĐẠT.

**Hình tương ứng trong báo cáo:** Hình 4.17, 4.18

**Tệp trong thư mục này:**
- `TC08_01_db_cancelled.png`
- `TC08_02_result_cancelled.png`

Trạng thái DB trước/sau IPN dùng chung nằm ở `../DB_doi_chieu/`. Mọi gói IPN loại "mô phỏng" do nhóm tự ký bằng khóa Sandbox, không phải IPN thật do VNPAY gửi.

**Không** đưa vào: HashSecret, TmnCode, token, số thẻ đầy đủ, thông tin cá nhân.
