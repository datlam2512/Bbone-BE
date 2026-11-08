# Kết quả xác minh mở rộng SRS — 08/11/2026

- Build vào thư mục chạy chính thành công, không có warning/error.
- 76/76 kiểm thử đạt trên SQLite; 76/76 đạt trên PostgreSQL 18. Bộ gốc 53 test được giữ và thêm 23 test cho các nhóm chức năng mới. Kết quả cuối: tests/Bbone.Tests/TestResults/srs-final-sqlite.trx và srs-final-postgres.trx.
- Kiểm tra hợp đồng xác nhận 118 API cũ vẫn tồn tại; OpenAPI hiện có 186 operations. Bốn migration mới đã áp dụng vào bbone; tổng cộng 6 migration và 58 bảng.
- Kestrel chạy từ dev.cmd tại localhost:5080: /health/ready, /swagger/index.html, /api/v1/home, /api/v1/home/content, /api/v1/clinics/search và mobile/bootstrap đều trả 200. Schema upload là multipart/form-data.
- Đã tạo backup trước migration và backup sau migration dưới .data/backups. Đã phục hồi dump sau migration vào database test riêng, đối chiếu số bảng/migration/user/order/appointment: 58|6|0|0|0. Database phục hồi đã được dọn và server test đã dừng. Đây là smoke restore với database nghiệp vụ đang rỗng, chưa phải nghiệm thu RPO/RTO dữ liệu thật.
- backup.cmd đã chạy thành công, tạo database.dump, manifest và keyring trong thư mục timestamp riêng. Không ghi connection string hoặc mật khẩu vào log.
- Đã kiểm tra kịch bản mới: đóng ca/release/idempotency, lịch lặp, tìm cơ sở, ẩn danh/claim/đáp án ẩn, thay bài có người duyệt, export/đóng tài khoản, đổi liên hệ, FEFO/giải phóng/hết hạn, đổi trả/chống nhập lặp, policy version, OAuth replay/link, nhận lời mời có MFA, ký đơn và quyền tải, file/quét và hoàn COD/báo cáo ngày thu.
- Test adapter OAuth, chữ ký và scanner chỉ nằm trong assembly test. ClamAV protocol có test TCP độc lập cho clean/infected/error; chưa chạy antivirus engine thật. Google/Apple chưa có client IDs để thử provider thật; SMTP/bridge/chứng thư chưa được cấu hình. Không đồng nhất các test adapter với tích hợp đã nghiệm thu.

Phạm vi và điều kiện còn lại: SRS-IMPLEMENTATION-STATUS.md. Mọi FR cần UAT; rule y khoa, retention, provider thực tế và các tiêu chí production chưa được tự phê duyệt bởi việc pass test.
