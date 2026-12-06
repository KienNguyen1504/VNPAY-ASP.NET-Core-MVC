# Evidence TC09

**Ngày chạy:** 03/12/2026 (Windows, .NET 10, SQL Server LocalDB `VnPayShopDb`, https://localhost:7017)

**Loại thử:** Sandbox hủy thật + IPN mô phỏng mã 24

**Kết quả thực tế:** Order Id 15 Cancelled (3); Payment Id 14 Cancelled (4), ResponseCode 24, TransactionStatus 02.

**Kết luận:** ĐẠT (IPN mô phỏng).

**Hình tương ứng trong báo cáo:** Hình 4.10-4.13, 4.20, 4.21

**Tệp trong thư mục này:**
- `TC09_01_return_pending.png`
- `TC09_02_ipn_huy_24.png`
- `TC09_03_db_orders_sau_ipn.png`
- `TC09_04_db_payments_sau_ipn.png`
- `TC09_cancelled.txt`

Trạng thái DB trước/sau IPN dùng chung nằm ở `../DB_doi_chieu/`. Mọi gói IPN loại "mô phỏng" do nhóm tự ký bằng khóa Sandbox, không phải IPN thật do VNPAY gửi.

**Không** đưa vào: HashSecret, TmnCode, token, số thẻ đầy đủ, thông tin cá nhân.
