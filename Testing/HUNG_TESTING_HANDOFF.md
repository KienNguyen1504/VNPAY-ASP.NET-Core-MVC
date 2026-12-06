# Hướng dẫn bàn giao kiểm thử – Phạm Tiến Hưng

**Dự án:** VNPAY – ASP.NET Core MVC  
**Phạm vi:** Tài liệu hướng dẫn sử dụng các tài nguyên kiểm thử sẵn có. File này **không sửa logic thanh toán**, không thay thế kết quả test và không chứng minh đã kiểm thử IPN thực tế.

## 1. Vị trí tài liệu và công cụ

| Đường dẫn trong repository | Mục đích |
| --- | --- |
| `Testing/TestPlan.md` | Kế hoạch và kịch bản kiểm thử; có TC01–TC06 và một số kịch bản bổ sung |
| `Testing/HUONG_DAN_BO_SUNG_EVIDENCE.md` | Hướng dẫn thu thập minh chứng, đối chiếu log/CSDL |
| `Testing/STATIC_VALIDATION.md` | Ghi chú kiểm tra tĩnh |
| `Testing/Evidence/` | Thư mục minh chứng theo từng test case; cần kiểm tra tính hợp lệ của từng ảnh/log |
| `Testing/sql/kiem-tra-schema-va-orders-payments.sql` | Truy vấn hỗ trợ kiểm tra schema và dữ liệu Orders/Payments |
| `VnPayMvc.Tests/` | Các bài kiểm thử xUnit của dự án |

## 2. Chạy kiểm thử tự động trên Windows

**Điều kiện:** Máy đã cài .NET 10 SDK; chạy PowerShell tại thư mục gốc của repository (nơi có `VnPayMvc.slnx`).

```powershell
powershell -ExecutionPolicy Bypass -File .\Testing\run-unit-evidence.ps1
```

Script lần lượt thực hiện restore, build, chạy bộ xUnit và lọc các bài test theo TC03–TC08. Theo script hiện có, log và kết quả TRX được tạo trong `Testing/TestResults/<mốc-thời-gian>/` trên máy chạy. Hãy mở log/TRX để xác nhận số bài thực sự chạy và đạt; không tự suy luận Pass từ tên file hay số test được khai báo.

Nếu chỉ cần kiểm tra restore, build và bộ unit test, repository còn có:

```powershell
powershell -ExecutionPolicy Bypass -File .\Testing\run-checks.ps1
```

**Lưu ý:** Các script trên phục vụ kiểm thử cục bộ; **không phải** bằng chứng VNPAY Sandbox đã gửi IPN đến website.

## 3. Nguyên tắc ghi kết quả và minh chứng

1. Chỉ ghi **Pass** khi đã chạy và đối chiếu được kết quả thực tế với kết quả mong đợi.
2. Nếu chưa chạy hoặc thiếu bằng chứng, giữ **Chưa chạy/Chưa đánh giá**; không tự điền Pass.
3. Với TC01/TC02 cần kiểm tra giao dịch Sandbox và trạng thái database theo đúng kịch bản, không dùng kết quả unit test thay thế.
4. Với TC03–TC06, phân biệt rõ thử nghiệm logic có kiểm soát với callback IPN thực tế từ VNPAY.
5. Lưu ảnh/log theo `Testing/Evidence/TCxx/` (khi phù hợp); ghi thời điểm chạy, commit sử dụng, kết quả thực tế và vị trí minh chứng.
6. Không commit `HashSecret`, thông tin thẻ, token, thông tin xác thực hoặc dữ liệu nhạy cảm.

## 4. Checklist trước khi bàn giao

- [ ] Xác nhận nhánh/commit đang kiểm thử.
- [ ] Kiểm tra `dotnet --version` và các điều kiện môi trường.
- [ ] Chạy script cần thiết và xem kết quả thực tế trong log/TRX.
- [ ] Đối chiếu database/response theo từng test case liên quan.
- [ ] Kiểm tra ảnh/log không lộ thông tin nhạy cảm.
- [ ] Cập nhật TestPlan và link evidence chỉ khi có bằng chứng phù hợp.
- [ ] Ghi rõ các phần **chưa kiểm thử**, nhất là callback IPN end-to-end.

## 5. Giới hạn của tài liệu

Đây là **bổ sung hướng dẫn bàn giao** để các thành viên dễ tìm tài nguyên và kiểm thử nhất quán. File không sửa bất kỳ mã C#, SQL hay PowerShell nào; không thay đổi hành vi ứng dụng và không xác nhận một test case đã Pass. Kết quả cuối cùng vẫn phụ thuộc vào lần kiểm thử thực tế trên phiên bản code được sử dụng.
