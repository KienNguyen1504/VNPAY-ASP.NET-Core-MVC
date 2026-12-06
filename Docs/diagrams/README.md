# Hình 2.4 — ERD theo đúng source DemoStore

- `HINH_2_4_ERD_SCHEMA_HIEN_TAI.png`: ảnh có thể thay trực tiếp cho Hình 2.4 trong Word.
- `.svg`: sơ đồ vector để đưa vào Word nếu Word hỗ trợ; `.dot` là nguồn có thể chỉnh bằng Graphviz.
- Đối chiếu với `VnPayMvc.Web/Data/ApplicationDbContext.cs`, `Models/*.cs` và `Migrations/20261121000000_InitialCreate.cs`.

**Quan hệ chính xác:** `Products.Id` → `Orders.ProductId` (1–n, RESTRICT); `Orders.Id` → `Payments.OrderId` (1–n, CASCADE).

**Chỉ mục duy nhất:** `Orders.OrderCode`, `Payments.TxnRef`. Không có bảng `Transactions` riêng, không có `StockQuantity`, `OrderItems`, hoặc các trường/tables kho.

**Chú thích Word đề nghị:** “Hình 2.4. Sơ đồ quan hệ thực thể của ba bảng Products, Orders và Payments trong DemoStore”. Nguồn: Nhóm tác giả tổng hợp từ mã nguồn (2026).
