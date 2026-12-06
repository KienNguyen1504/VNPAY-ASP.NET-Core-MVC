/*
DemoStore / SQL Server LocalDB / database VnPayShopDb
Chạy trên SSMS, chọn database VnPayShopDb; chỉ dùng SELECT, KHÔNG sửa/xóa dữ liệu.
Chụp hai vùng: sys.tables/sys.columns và kết quả JOIN Orders-Payments.
Không chụp dữ liệu thẻ hay secret. Chỉ công bố OrderCode/TxnRef đã che khi cần.
*/
USE [VnPayShopDb];
GO
-- 01. Xác nhận có đủ 3 bảng: Products, Orders, Payments
SELECT t.name AS TableName, s.name AS SchemaName
FROM sys.tables AS t
JOIN sys.schemas AS s ON s.schema_id = t.schema_id
WHERE t.name IN ('Products', 'Orders', 'Payments')
ORDER BY t.name;
GO
-- 02. Cấu trúc cột: đối chiếu với Hình 2.4 / ApplicationDbContext
SELECT t.name AS TableName, c.column_id, c.name AS ColumnName,
  TYPE_NAME(c.user_type_id) AS SqlType, c.max_length AS MaxLengthBytes,
  c.precision, c.scale, c.is_nullable
FROM sys.tables t
JOIN sys.columns c ON c.object_id = t.object_id
WHERE t.name IN ('Products', 'Orders', 'Payments')
ORDER BY t.name, c.column_id;
GO
-- 03. Quan hệ khóa ngoại: Restrict / Cascade
SELECT fk.name AS ForeignKeyName, OBJECT_NAME(fk.parent_object_id) AS ChildTable,
 OBJECT_NAME(fk.referenced_object_id) AS ParentTable, fk.delete_referential_action_desc AS DeleteAction
FROM sys.foreign_keys fk
WHERE OBJECT_NAME(fk.parent_object_id) IN ('Orders', 'Payments');
GO
-- 04. Chỉ mục UNIQUE của OrderCode, TxnRef
SELECT OBJECT_NAME(i.object_id) AS TableName, i.name AS IndexName,
 i.is_unique AS IsUnique, c.name AS IndexedColumn
FROM sys.indexes i
JOIN sys.index_columns ic ON ic.object_id = i.object_id AND ic.index_id = i.index_id
JOIN sys.columns c ON c.object_id = ic.object_id AND c.column_id = ic.column_id
WHERE OBJECT_NAME(i.object_id) IN ('Orders','Payments') AND i.is_unique = 1
ORDER BY TableName, IndexName;
GO
-- 05. Kết quả đối chiếu Order/Payment (hai bảng đều hiển thị trong CÙNG ảnh)
SELECT TOP (30)
 o.Id AS OrderId, o.OrderCode, o.TotalAmount, o.Status AS OrderStatus,
 o.PaidAt AS OrderPaidAt,
 p.Id AS PaymentId, p.TxnRef, p.Amount AS PaymentAmount,
 p.Status AS PaymentStatus, p.ResponseCode, p.TransactionStatus,
 p.TransactionNo, p.CreatedAt AS PaymentCreatedAt
FROM dbo.Orders AS o
LEFT JOIN dbo.Payments AS p ON p.OrderId = o.Id
ORDER BY o.Id DESC, p.Id DESC;
GO
-- 06. Tổng số dòng (TC07 trước/sau từ chối Preview)
SELECT SYSDATETIME() AS ObservationTime,
 (SELECT COUNT_BIG(*) FROM dbo.Orders) AS OrdersCount,
 (SELECT COUNT_BIG(*) FROM dbo.Payments) AS PaymentsCount;
GO
