# Dữ liệu kiểm thử local

Đã seed bộ dữ liệu mô phỏng vào PostgreSQL bbone theo yêu cầu ngày 08/11/2026. Không thay đổi schema hoặc mã ứng dụng.

- 13 tài khoản theo vai trò; email thuộc miền bbone.example.
- 12 sản phẩm: 10 công khai, 1 nháp, 1 ngừng bán; có sản phẩm hết hàng.
- 3 phòng khám giả lập, 9 dịch vụ, 253 slot (14 ngày tới và một slot lịch sử).
- 7 bài: 6 công khai, 1 nháp; nội dung hướng dẫn phần mềm, không phải tư vấn y khoa.
- 4 lịch hẹn; 6 đơn ở các trạng thái; 3 vận đơn DEMO-CARRIER.
- Mã ưu đãi DEMO50K, địa chỉ khách giả và đánh giá được gắn nhãn DEMO.

Mật khẩu ngẫu nhiên chỉ được ghi vào tài liệu giao cho người dùng ngoài repository: BBONE_TaiKhoan_Demo.md trong outputs của chat. Không có mật khẩu demo mặc định trong mã nguồn. Các tài khoản đã tồn tại không được đặt lại mật khẩu.

Công cụ chạy một lần ở .tools/SampleData, chỉ chấp nhận database bbone trên localhost trong Development và cờ --seed-demo. Marker LocalUiDemoSeed:2026-11:v1 ngăn nhân bản khi chạy lại. Không đưa công cụ này vào production hoặc gọi từ startup ứng dụng.

Đã backup trước seed; xác minh đăng nhập Admin/Customer qua proxy FE, dữ liệu công khai 10 sản phẩm/3 cơ sở/6 bài, tổng tiền/tồn/sức chứa hợp lệ và không trùng lịch bệnh nhân. Timer có thể hết hạn đơn chờ thanh toán và tạo nhắc lịch nội bộ theo hành vi thực của backend. Không có hồ sơ khám, thuốc hay quy tắc chẩn đoán được tạo.

