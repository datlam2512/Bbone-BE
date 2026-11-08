# PostgreSQL local cho BBONE

Backend Development hiện dùng PostgreSQL tại localhost:5432, database bbone, tài khoản bbone_app. Tài khoản này sở hữu database BBONE, không có quyền superuser/createdb/createrole.

Mật khẩu được sinh ngẫu nhiên và lưu trong src/Bbone.Api/appsettings.Local.json (đã gitignore). Không commit hoặc gửi file này. Program chỉ đọc file trong Development; biến môi trường và command line có ưu tiên cao hơn. Khi làm việc trên máy khác, tạo appsettings.Local.json với ConnectionStrings:Database cho database của máy đó.

Chạy scripts/dev.ps1: restore, build, áp dụng migration còn thiếu, chạy API và mở Swagger tại http://localhost:5080/swagger. PostgreSQL cần đang chạy trước khi chạy script. Dừng tiến trình backend cũ rồi chạy lại để nhận cấu hình mới.

Trong pgAdmin: Servers > PostgreSQL 18 > Databases > bbone > Schemas > public > Tables. Nếu chưa thấy, Refresh nhóm Databases. Database có 58 bảng bao gồm __EFMigrationsHistory và đã áp dụng sáu migration hiện có.

SQLite cũ được giữ nguyên tại src/Bbone.Api/bbone.local.db. Khi chuyển đổi, kiểm tra tất cả bảng mapped bằng EF xác nhận không có bản ghi nghiệp vụ. Không có tài khoản hoặc dữ liệu demo được tự thêm. Có thể dùng tùy chọn AdminEmail và SeedDemo của dev.ps1 khi cần tạo dữ liệu mẫu.

Kiểm tra thực tế: đăng nhập PostgreSQL bằng bbone_app thành công; Kestrel dùng cấu hình mới và trả 200 ở /health/ready, /swagger/index.html và /api/v1/home.


Sau mở rộng SRS: đã sao lưu trước khi áp dụng 4 migration mới; tổng 6 migration/58 bảng. Dữ liệu nghiệp vụ local vẫn trống (không tự seed). Dùng dev.cmd với -AdminEmail và -SeedDemo nếu cần dữ liệu demo và nhập mật khẩu của bạn.
