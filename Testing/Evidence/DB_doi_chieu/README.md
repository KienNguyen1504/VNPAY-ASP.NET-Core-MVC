# Đối chiếu CSDL ngày 03/12/2026

- `DB_01_...`: bảng Payments trước IPN, bốn Payment mới Status = 0 (Pending).
- `DB_02_...`: bảng Orders sau các lần gửi IPN mô phỏng (Order Id 11-15).
- `DB_03_...`: bảng Payments sau các lần gửi IPN mô phỏng.

Đơn thử: Order 12 (TC04, TC05), 13 (TC10), 14 (TC06, TC01), 15 (TC09, TC02); Order 11 dùng cho TC08.
