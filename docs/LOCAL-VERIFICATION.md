# BBONE Backend Báo cáo bàn giao local

Ngày 08 tháng 11 năm 2026. Mã nguồn được tạo trực tiếp tại `D:\Code\Bbone\Bbone-BE`, là thư mục Bbone-BE được xác định trong cấu hình workspace VS Code. Không triển khai lên máy chủ công khai, không chuyển tiền và không gửi tin nhắn bên ngoài.

## Kết quả đã xác minh

| Kiểm tra | Kết quả |
|---|---|
| Build solution .NET 10 | Thành công, 0 warning và 0 error ở lần build xác minh |
| Bộ test SQLite | 43 trên 43 đạt |
| Bộ test PostgreSQL 18 | 43 trên 43 đạt; áp dụng migration trên database test riêng |
| Smoke test HTTP | Readiness 200, trang chủ 200, OpenAPI 200 |
| API được mô tả | 102 paths, 118 thao tác trong OpenAPI Development |
| NuGet vulnerability scan | Không ghi nhận package có lỗ hổng đã biết theo nguồn NuGet tại thời điểm kiểm tra; không thay kiểm thử bảo mật ứng dụng |
| Docker Compose | Kiểm tra cấu hình YAML thành công; chưa build/chạy image vì Docker daemon chưa hoạt động |
| CI | Có workflow build/test SQLite và PostgreSQL; chưa chạy trên tài khoản GitHub |

Các test kiểm tra tranh tồn và sức chứa lịch, chống lặp đơn/giỏ/webhook, xác nhận lại giá, quyền sở hữu và cơ sở, thu hồi JWT, role context, quyền Export riêng, giới hạn hoàn tiền đồng thời, thanh toán đến muộn, giao hàng và tiền COD, QR mô phỏng, token băm/outbox mã hóa, bộ quy tắc sàng lọc có duyệt độc lập và snapshot lịch sử.

## Cấu trúc và thành phần

- `src/Bbone.Domain`: thực thể theo module và các state machine/bất biến.
- `src/Bbone.Application`: use case theo module, hợp đồng, transaction, validation, snapshot, audit/outbox và idempotency.
- `src/Bbone.Infrastructure`: EF Core/PostgreSQL/SQLite, migrations, JWT, password hashing, TOTP, Data Protection, SMTP, worker và VietQR simulation.
- `src/Bbone.Api`: REST API, policy, rate limit, Problem Details, HMAC webhook, reports, OpenAPI và health checks.
- `tests/Bbone.Tests`: unit và integration tests với database quan hệ thật.
- `docs`: SRS 1.1 gốc, coverage từng FR, vận hành và OpenAPI xuất từ API local.
- Dockerfile, Compose demo có migration job, workflow CI, lockfile NuGet, HTTP requests và script PowerShell chạy/test.

## Chạy trong terminal của VS Code

Tại thư mục Bbone-BE:

```powershell
.\scripts\dev.ps1 -AdminEmail 'admin@bbone.example' -SeedDemo
```

Script hỏi mật khẩu ban đầu, tối thiểu 16 ký tự. Không có mật khẩu quản trị mặc định. `-SeedDemo` là tùy chọn; tạo cơ sở, dịch vụ, sản phẩm, slot và tài khoản thử nghiệm đã mô tả trong README, chỉ trong Development. Bỏ cờ này để không seed nghiệp vụ. Bootstrap admin chỉ chạy khi chưa có user trong database.

API local: `http://localhost:5080/api/v1`; OpenAPI: `http://localhost:5080/openapi/v1.json`. Dùng `src/Bbone.Api/Bbone.http` để gọi các luồng. Các server dùng cho kiểm thử đã được dừng sau xác minh.

## VietQR theo quyết định của người dùng

Đã chọn VietQR và yêu cầu chỉ mô phỏng. Development bật `Payments:Mode=VietQrSimulation`. QR tạo offline chứa payload thử nghiệm và nhãn không chuyển tiền, không có tài khoản ngân hàng, không gọi VietQR hoặc ngân hàng. Người dùng tạo đơn với `method: "VietQR"`, tạo payment, xem QR bằng URL trong response rồi gọi endpoint simulation để giả lập thành công/thất bại. Tạo QR không tự đánh dấu đã trả tiền. Các route simulation kiểm tra chủ đơn; ứng dụng từ chối chế độ này trong Production.

Đây là mô phỏng hành trình thanh toán QR, không phải tích hợp VietQR chuyển khoản thật hoặc xác nhận biến động số dư. Phần thật cần hợp đồng provider và kiểm thử riêng nếu thay đổi phạm vi sau này.

## Phạm vi chưa thể coi là hoàn tất SRS

Backend đã có nền tảng và các luồng nghiệp vụ chính, nhưng chưa đạt toàn bộ SRS hoặc sẵn sàng production. `docs/SRS-COVERAGE.md` đối chiếu đủ 71 FR và giữ nguyên các khoảng trống. Các nhóm còn cần làm gồm:

1. Tích hợp thật cho SMS/push, Apple/Google, hãng vận chuyển và thanh toán/đối soát ngân hàng nếu sau này cần tiền thật. SMTP đã có adapter cấu hình nhưng chưa có credentials hay kiểm thử gửi email thật.
2. Lịch làm việc lặp/ngày nghỉ/tài nguyên nâng cao, tạo lịch tại quầy, điều phối và xử lý đóng ca; bộ lọc/map đầy đủ; cấu hình nghiệp vụ có version và các báo cáo bổ sung.
3. Sàng lọc ẩn danh/câu hỏi nhánh, quy trình đổi trả theo dòng và file bằng chứng có quét tệp, thay contact có xác minh, thực thi yêu cầu dữ liệu và bản nội dung thay thế.
4. Nội dung/quy tắc y khoa và kê đơn theo D03/D07. Sàng lọc và kê đơn mặc định tắt; không có bộ chẩn đoán hoặc phác đồ giả để chạy như dữ liệu thật.
5. Thẩm định bảo mật, tải/SLA, key encryption/KMS, backup/restore, monitoring/alert, quyền tác vụ chi tiết và UAT được chủ sản phẩm phê duyệt.

Những mục này không được coi là đã hoàn tất chỉ vì có lớp dữ liệu hoặc endpoint. README và runbook nêu điều kiện cấu hình, phạm vi demo và giới hạn vận hành tương ứng.
