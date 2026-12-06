# Evidence TC02

**Ngày chạy:** 03/12/2026 (Windows, .NET 10, SQL Server LocalDB `VnPayShopDb`, https://localhost:7017)

**Loại thử:** Hủy trên Sandbox thật; IPN mô phỏng

**Kết quả thực tế:** Hủy ở cổng → Result vẫn Pending; IPN mã 24 → Cancelled; IPN mã 51 → Failed; không đơn nào Paid.

**Kết luận:** ĐẠT ở mức IPN mô phỏng; chưa có IPN thật.

**Hình tương ứng trong báo cáo:** Hình 4.10-4.14, 4.20, 4.21

**Tệp trong thư mục này:**
- `TC02_01_sandbox_huy.png`
- `TC02_02_xac_nhan_huy.png`
- `TC02_03_return_pending.png`
- `TC02_04_ipn_huy_24.png`
- `TC02_05_ipn_that_bai_51.png`
- `TC02_06_db_orders_sau_ipn.png`
- `TC02_07_db_payments_sau_ipn.png`

Trạng thái DB trước/sau IPN dùng chung nằm ở `../DB_doi_chieu/`. Mọi gói IPN loại "mô phỏng" do nhóm tự ký bằng khóa Sandbox, không phải IPN thật do VNPAY gửi.

**Không** đưa vào: HashSecret, TmnCode, token, số thẻ đầy đủ, thông tin cá nhân.
