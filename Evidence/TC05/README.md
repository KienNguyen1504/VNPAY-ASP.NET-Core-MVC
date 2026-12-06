# Evidence TC05

**Ngày chạy:** 03/12/2026 (Windows, .NET 10, SQL Server LocalDB `VnPayShopDb`, https://localhost:7017)

**Loại thử:** IPN mô phỏng, gửi hai lần

**Kết quả thực tế:** Lần 1 → 00 "Confirm Success"; lần 2 → 02 "Order already confirmed"; Payments của Order Id 12 chỉ một dòng.

**Kết luận:** ĐẠT (thử tuần tự, chưa thử đồng thời).

**Hình tương ứng trong báo cáo:** Hình 4.7, 4.21

**Tệp trong thư mục này:**
- `TC05_01_ipn_lap.png`
- `TC05_02_db_payments_sau_ipn.png`
- `TC05_1_lan1.txt`
- `TC05_2_lan2.txt`

Trạng thái DB trước/sau IPN dùng chung nằm ở `../DB_doi_chieu/`. Mọi gói IPN loại "mô phỏng" do nhóm tự ký bằng khóa Sandbox, không phải IPN thật do VNPAY gửi.

**Không** đưa vào: HashSecret, TmnCode, token, số thẻ đầy đủ, thông tin cá nhân.
