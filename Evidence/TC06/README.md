# Evidence TC06

**Ngày chạy:** 03/12/2026 (Windows, .NET 10, SQL Server LocalDB `VnPayShopDb`, https://localhost:7017)

**Loại thử:** Trình duyệt + IPN mô phỏng

**Kết quả thực tế:** Result "Đang chờ xác nhận" khi chưa có IPN; sau IPN mô phỏng 00 → Order Id 14 Paid, PaidAt 2026-12-03 11:29:28.

**Kết luận:** ĐẠT (IPN mô phỏng).

**Hình tương ứng trong báo cáo:** Hình 4.8, 4.9, 4.20

**Tệp trong thư mục này:**
- `TC06_01_return_pending.png`
- `TC06_02_ipn_sau.png`
- `TC06_03_db_orders_sau_ipn.png`
- `TC06_ipn_sau.txt`

Trạng thái DB trước/sau IPN dùng chung nằm ở `../DB_doi_chieu/`. Mọi gói IPN loại "mô phỏng" do nhóm tự ký bằng khóa Sandbox, không phải IPN thật do VNPAY gửi.

**Không** đưa vào: HashSecret, TmnCode, token, số thẻ đầy đủ, thông tin cá nhân.
