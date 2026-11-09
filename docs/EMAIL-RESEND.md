# Email xác minh qua Resend

Adapter sử dụng API HTTPS chính thức của Resend. Email đi qua outbox có sẵn; retry dùng cùng Idempotency-Key theo OutboxMessage.Id. Token xác minh được mã hóa trong outbox, kiểm tra hạn/đã sử dụng trước khi gửi, không xuất ra API đăng ký hay log. Resend chấp nhận email không đồng nghĩa người nhận đã nhận thư; người dùng vẫn phải mở liên kết và xác minh.

## Cấu hình

Thêm cấu hình vào `src/Bbone.Api/appsettings.Local.json` (đã gitignore), hoặc đặt các biến môi trường tương ứng. Không đưa API key vào Git hoặc frontend.

```json
{
  "Email": { "Provider": "Resend" },
  "Resend": {
    "ApiKey": "",
    "From": "",
    "ClientBaseUrl": "http://127.0.0.1:5173"
  }
}
```

1. Tạo tài khoản tại https://resend.com, thêm domain và bản ghi DNS theo hướng dẫn nhà cung cấp, hoặc dùng sender thử nghiệm của Resend nếu tài khoản được phép.
2. Tạo API key chỉ có quyền gửi email cho domain cần dùng. Điền vào `Resend.ApiKey` trong cấu hình local; `Resend.From` là địa chỉ gửi được nhà cung cấp chấp nhận.
3. Khởi động lại backend. Development cho phép callback HTTP localhost; môi trường khác yêu cầu HTTPS. Callback phải trỏ tới frontend, không phải Swagger.
4. Đăng ký bằng địa chỉ nhận cần kiểm thử. Người dùng yêu cầu kiểm thử với `shadowyami133@gmail.com`. Không tự đổi tất cả email người dùng sang địa chỉ này.
5. Mở liên kết `/xac-minh?token=...` trong thư, xác nhận, sau đó đăng nhập. Reset mật khẩu dùng `/dat-lai-mat-khau?token=...`.

Đăng ký tạo tài khoản Customer chưa xác minh trong PostgreSQL và ghi nhận đồng ý điều khoản. Đăng nhập vẫn bị từ chối trước khi xác minh. Nếu thiếu key/sender, hàng đợi báo EMAIL_NOT_CONFIGURED, không giả lập gửi thành công. Sau khi thêm cấu hình, yêu cầu gửi lại email mới để tránh token cũ hết hạn. Quản trị có thể xem outbox và thử lại tác vụ theo quyền.

## Kiểm tra

`ResendEmailTests` kiểm tra HTTP request, idempotency, lỗi provider, thiếu cấu hình và callback. Các integration tests hiện có bao phủ đăng ký → xác minh → đăng nhập và không cho dùng lại token. Các test HTTP dùng handler giả lập, không gửi thư ra ngoài.

Tài liệu chính thức: https://resend.com/docs/api-reference/emails/send-email
