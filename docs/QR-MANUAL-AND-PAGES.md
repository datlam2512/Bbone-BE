# QR chuyển khoản, hoàn tiền và trang thông tin — 10/11/2026

## Phạm vi đã bật

Local dùng Payments:Mode=VietQrManual, tài khoản Vietcombank và tên chủ tài khoản theo thông tin chủ dự án cung cấp. Thông tin nhận tiền lưu trong src/Bbone.Api/appsettings.Local.json đã được gitignore; không lưu khoá ngân hàng hay OTP. /api/v1/payments/config cho frontend biết phương thức và thông tin thụ hưởng.

QR là nhận tiền thật qua Quick Link VietQR.io, không phải API kết nối tài khoản Vietcombank. Mã QR không xác minh người dùng đã trả tiền. Chưa có API tiền vào/chi tiền, nên toàn bộ đối soát và chuyển khoản hoàn được người có quyền tài chính thực hiện thủ công. Không có lệnh chuyển tiền ngân hàng nào được thực hiện trong đợt phát triển/kiểm thử này.

Tài liệu nhà cung cấp: https://www.vietqr.io/qr-dong . Quick Link có thay đổi dịch vụ/template theo thông báo nhà cung cấp; rà soát lại và đăng ký template phù hợp trước khi vận hành production lâu dài. AccountName là nhãn do người cấu hình cung cấp, không phải kết quả tra cứu chủ tài khoản từ ngân hàng. Người chuyển phải kiểm tra người thụ hưởng trong ứng dụng ngân hàng.

## Luồng giao dịch

1. VietQR: đơn PendingPayment; tạo một giao dịch Pending với đúng tổng tiền và nội dung BB + mã thanh toán. COD bắt đầu ở PendingConfirmation.
2. Khách chuyển khoản thật theo thông tin QR. Không có nút mô phỏng thành công trên giao dịch thật.
3. Admin/Finance kiểm tra sao kê/ngân hàng, mở đơn trong /quan-tri/don-hang, điền mã giao dịch, số tiền thực nhận và thời điểm nhận. /admin/payments/{id}/bank-receipt kiểm quyền, version, số tiền, thời gian và chứng từ đã dùng; không cho người mua tự xác nhận tiền vào của chính mình.
4. Paid chỉ là đã ghi nhận tiền; đơn chuyển PendingConfirmation. Xếp hàng PaymentReceipt trong cùng giao dịch DB để gửi email xác nhận một lần qua cơ chế outbox. Marketing/email preference không chặn email giao dịch này.
5. Người bán bấm Xác nhận đơn: PendingConfirmation → Confirmed → Processing. Khách chỉ gửi yêu cầu hủy ở PendingPayment hoặc PendingConfirmation. Trạng thái Confirmed trở đi bị chặn hủy ở cả API và UI. Endpoint xin hoàn trực tiếp không được dùng để bỏ qua điều kiện hủy của đơn đã xác nhận.
6. Tiền vào sau huỷ/hết hạn không mở lại đơn. Hệ thống giữ Cancelled, tạo yêu cầu Refund Requested và đánh dấu đối soát cần kiểm tra.

Giao dịch mô phỏng đã có giữ nguyên nhãn/provider của nó. Không chuyển giao dịch mô phỏng cũ thành thật. Đơn cũ tự mang nhãn Confirmed nhưng chưa có lịch sử vận chuyển và chưa có audit xác nhận người bán được chuyển về PendingConfirmation trong migration; các đơn có lịch sử xử lý liên quan được giữ nguyên.

## Hoàn tiền thật bằng quy trình thủ công

Khách yêu cầu hủy trước xác nhận; người bán đọc lý do và duyệt. Đơn đổi Cancelled, kho được giải phóng; payment vẫn Paid. Tạo Refund Requested cho số tiền còn có thể hoàn, không tự hiển thị Refunded.

Khách mở chi tiết đơn và nhập ngân hàng, số tài khoản, tên chủ tài khoản nhận hoàn. Dữ liệu được bảo vệ bằng Data Protection trong DB; không đưa tài khoản vào audit và không trả ciphertext trong API công khai. Giữ keyring cùng backup để khôi phục được dữ liệu.

Admin/Finance vào /quan-tri/hoan-tien, xem tài khoản rồi bấm Bắt đầu xử lý. Yêu cầu chuyển Processing và khóa sửa tài khoản. Ứng dụng chưa chuyển tiền ở bước này. Nhân viên dùng ngân hàng chuyển tiền đúng người nhận/số tiền, kiểm tra thành công thực tế rồi nhập mã chứng từ tại bước Ghi nhận đã hoàn tiền thực tế. API kiểm version, quyền, không tự xử lý yêu cầu của mình, trùng chứng từ và giới hạn tiền trước khi ghi Succeeded/Refunded. Ghi nhận chứng từ là xác nhận của nhân viên, chưa có API ngân hàng để kiểm chứng tự động.

Không tự động chi tiền, không tự hoàn từ số tài khoản thụ hưởng, không coi nút hủy hoặc QR là bằng chứng chuyển tiền. Nếu muốn tự động hóa, cần hợp đồng/API thu và chi/hoàn tiền của nhà cung cấp, thông tin xác thực riêng, webhook có chữ ký, idempotency và đối soát giao dịch ngân hàng. Không nhập mật khẩu Internet Banking hoặc OTP vào cấu hình này.

## Email

Resend local vẫn dùng cấu hình hiện có. Email sau Paid có mã đơn, số tiền, mã giao dịch và link theo dõi. Completed nghĩa là nhà cung cấp đã chấp nhận gửi, không chứng minh khách đã đọc/nhận trong inbox. Lỗi gửi được retry/NeedsReview trong hàng đợi; không sửa trạng thái tiền để che lỗi email.

Sender onboarding@resend.dev chỉ gửi tới địa chỉ gắn với tài khoản Resend. Gửi cho mọi khách hàng cần tên miền đã xác minh và địa chỉ From trên tên miền đó. ClientBaseUrl cần URL HTTPS công khai trước khi gửi cho khách ngoài máy phát triển. Xem https://resend.com/docs/knowledge-base/403-error-resend-dev-domain .

## Trang footer

Các trang riêng: /ve-chung-toi, /lien-he, /thong-tin, /thong-tin/dieu-khoan, /thong-tin/quyen-rieng-tu, /thong-tin/cau-hoi. Footer dùng link nội bộ; nút gọi điện giữ riêng trên trang Liên hệ và khối hotline. Dữ liệu nội dung tách ở features/information/data/information-pages.js để chỉnh không cần đọc toàn bộ JSX.

Hotline/địa chỉ/mã doanh nghiệp giữ theo mẫu hiện có, chưa xác minh tư cách pháp lý hay thông tin doanh nghiệp. Đơn vị vận hành cần xác nhận thông tin công khai và duyệt chính sách pháp lý trước production. Không bịa giấy phép, chứng nhận y khoa, email hỗ trợ hoặc thời hạn phản hồi.

## Kiểm thử

121 bài backend đạt trên PostgreSQL, bao gồm đối soát thủ công, cấm người mua ghi Paid, cấm hủy sau xác nhận, ngăn đường vòng xin hoàn, giới hạn/khóa tài khoản nhận hoàn, chứng từ thực chi, tiền vào muộn và một email outbox cho mỗi lần thu thành công. Kiểm thử không thực hiện chuyển tiền thật. Build backend 0 warning/0 error. Frontend lint, 12 tests và production build được kiểm tra, Astryx doctor không có fail (còn cảnh báo font/search path).

Sửa câu hỏi vùng cơ thể: nhánh đi lại/chịu lực chỉ áp dụng gối, hông, cổ chân; không còn đưa câu đó vào Cổ–Vai–Gáy hoặc tay. Revision hướng dẫn triệu chứng tăng v2, không tạo chẩn đoán hoặc ngưỡng y khoa mới.
