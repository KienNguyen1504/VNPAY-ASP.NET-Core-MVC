# Evidence TC01

**Ngày chạy:** 03/12/2026 (Windows, .NET 10, SQL Server LocalDB `VnPayShopDb`, https://localhost:7017)

**Loại thử:** Trình duyệt + Sandbox; IPN mô phỏng

**Kết quả thực tế:** Return Pending; IPN mô phỏng 00 → Order Id 12 và 14 Paid, có PaidAt.

**Kết luận:** ĐẠT trên luồng mô phỏng; CHƯA đạt E2E vì chưa có IPN thật do VNPAY gửi qua public URL.

**Hình tương ứng trong báo cáo:** Hình 3.34-3.38, 4.8, 4.9, 4.20, 4.21

**Tệp trong thư mục này:**
- `TC01_01_return_pending.png`
- `TC01_02_db_orders_sau_ipn.png`
- `TC01_03_db_payments_sau_ipn.png`

Trạng thái DB trước/sau IPN dùng chung nằm ở `../DB_doi_chieu/`. Mọi gói IPN loại "mô phỏng" do nhóm tự ký bằng khóa Sandbox, không phải IPN thật do VNPAY gửi.

**Không** đưa vào: HashSecret, TmnCode, token, số thẻ đầy đủ, thông tin cá nhân.
