# Evidence TC04

**Ngày chạy:** 03/12/2026 (Windows, .NET 10, SQL Server LocalDB `VnPayShopDb`, https://localhost:7017)

**Loại thử:** IPN mô phỏng có chữ ký

**Kết quả thực tế:** TxnRef lạ → 01 "Order not found"; sai vnp_Amount (999.000 đ) → 04 "Invalid amount"; Payment không bị chốt sai.

**Kết luận:** ĐẠT.

**Hình tương ứng trong báo cáo:** Hình 4.5, 4.6, 4.19, 4.21

**Tệp trong thư mục này:**
- `TC04_01_unknown_txnref.png`
- `TC04_02_sai_tien.png`
- `TC04_03_db_payments_truoc_ipn.png`
- `TC04_04_db_payments_sau_ipn.png`
- `TC04_1_unknown_txnref.txt`
- `TC04_2_wrong_amount.txt`

Trạng thái DB trước/sau IPN dùng chung nằm ở `../DB_doi_chieu/`. Mọi gói IPN loại "mô phỏng" do nhóm tự ký bằng khóa Sandbox, không phải IPN thật do VNPAY gửi.

**Không** đưa vào: HashSecret, TmnCode, token, số thẻ đầy đủ, thông tin cá nhân.
