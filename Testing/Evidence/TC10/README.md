# Evidence TC10

**Ngày chạy:** 03/12/2026 (Windows, .NET 10, SQL Server LocalDB `VnPayShopDb`, https://localhost:7017)

**Loại thử:** IPN mô phỏng mã 51

**Kết quả thực tế:** Order Id 13 Failed (2); Payment Id 12 Failed (2), ResponseCode 51, TransactionStatus 02.

**Kết luận:** ĐẠT (IPN mô phỏng).

**Hình tương ứng trong báo cáo:** Hình 4.14, 4.20, 4.21

**Tệp trong thư mục này:**
- `TC10_01_ipn_that_bai_51.png`
- `TC10_02_db_orders_sau_ipn.png`
- `TC10_03_db_payments_sau_ipn.png`
- `TC10_failed.txt`

Trạng thái DB trước/sau IPN dùng chung nằm ở `../DB_doi_chieu/`. Mọi gói IPN loại "mô phỏng" do nhóm tự ký bằng khóa Sandbox, không phải IPN thật do VNPAY gửi.

**Không** đưa vào: HashSecret, TmnCode, token, số thẻ đầy đủ, thông tin cá nhân.
