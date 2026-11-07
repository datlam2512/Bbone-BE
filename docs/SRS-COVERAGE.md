# Đối chiếu SRS 1.1 với mã nguồn

Trạng thái là tự đánh giá phạm vi mã nguồn, không thay phê duyệt UAT. Có API không đồng nghĩa đáp ứng toàn bộ FR. Chưa có môi trường/provider thật hoặc quyết định D01–D11 thì không tuyên bố production ready.

| Yêu cầu | Tên | Mức thực hiện | Mã và phạm vi |
|---|---|---|---|
| FR-AUT-01 | Đăng ký tài khoản | Đã có một phần hoặc cần xác nhận nghiệp vụ | IdentityService; /auth. Email/password, xác minh, reset, khóa thử sai, phiên và TOTP |
| FR-AUT-02 | Đăng nhập và phiên làm việc | Đã có luồng chính và kiểm thử liên quan | IdentityService; /auth. Email/password, xác minh, reset, khóa thử sai, phiên và TOTP |
| FR-AUT-03 | Khôi phục và đổi mật khẩu | Đã có luồng chính và kiểm thử liên quan | IdentityService; /auth. Email/password, xác minh, reset, khóa thử sai, phiên và TOTP |
| FR-AUT-04 | Đăng xuất và quản lý thiết bị | Đã có luồng chính và kiểm thử liên quan | IdentityService; /auth. Email/password, xác minh, reset, khóa thử sai, phiên và TOTP |
| FR-AUT-05 | Đăng nhập Apple và Google | Chưa tích hợp và đang khóa sử dụng | IdentityService; /auth. Email/password, xác minh, reset, khóa thử sai, phiên và TOTP |
| FR-HOM-01 | Trang chủ theo ngữ cảnh | Đã có một phần hoặc cần xác nhận nghiệp vụ | Endpoints /home. Danh mục công khai và lịch sắp tới; banner/FAQ cấu hình chưa có |
| FR-SCR-01 | Khởi tạo và đồng ý sàng lọc | Đã có một phần hoặc cần xác nhận nghiệp vụ | CareService; /screening. Rule có version/test case và duyệt, đồng ý, snapshot; chưa có ẩn danh và nhánh câu hỏi có điều kiện |
| FR-SCR-02 | Chọn vùng cơ thể | Đã có một phần hoặc cần xác nhận nghiệp vụ | CareService; /screening. Rule có version/test case và duyệt, đồng ý, snapshot; chưa có ẩn danh và nhánh câu hỏi có điều kiện |
| FR-SCR-03 | Bộ câu hỏi có điều kiện | Đã có một phần hoặc cần xác nhận nghiệp vụ | CareService; /screening. Rule có version/test case và duyệt, đồng ý, snapshot; chưa có ẩn danh và nhánh câu hỏi có điều kiện |
| FR-SCR-04 | Chấm kết quả theo phiên bản | Đã có một phần hoặc cần xác nhận nghiệp vụ | CareService; /screening. Rule có version/test case và duyệt, đồng ý, snapshot; chưa có ẩn danh và nhánh câu hỏi có điều kiện |
| FR-SCR-05 | Hiển thị kết quả và giới hạn | Đã có một phần hoặc cần xác nhận nghiệp vụ | CareService; /screening. Rule có version/test case và duyệt, đồng ý, snapshot; chưa có ẩn danh và nhánh câu hỏi có điều kiện |
| FR-SCR-06 | Tư vấn và tìm phòng khám từ kết quả | Đã có một phần hoặc cần xác nhận nghiệp vụ | CareService; /screening. Rule có version/test case và duyệt, đồng ý, snapshot; chưa có ẩn danh và nhánh câu hỏi có điều kiện |
| FR-SCR-07 | Lịch sử và lưu kết quả | Đã có một phần hoặc cần xác nhận nghiệp vụ | CareService; /screening. Rule có version/test case và duyệt, đồng ý, snapshot; chưa có ẩn danh và nhánh câu hỏi có điều kiện |
| FR-CLI-01 | Tìm kiếm và lọc phòng khám | Đã có một phần hoặc cần xác nhận nghiệp vụ | CatalogService; /clinics. Danh sách, tìm tên/địa chỉ, chi tiết/dịch vụ; map/geocoding, khoảng cách/điểm và bộ lọc dịch vụ chưa đủ |
| FR-CLI-02 | Vị trí và bản đồ | Đã có một phần hoặc cần xác nhận nghiệp vụ | CatalogService; /clinics. Danh sách, tìm tên/địa chỉ, chi tiết/dịch vụ; map/geocoding, khoảng cách/điểm và bộ lọc dịch vụ chưa đủ |
| FR-CLI-03 | Chi tiết cơ sở | Đã có một phần hoặc cần xác nhận nghiệp vụ | CatalogService; /clinics. Danh sách, tìm tên/địa chỉ, chi tiết/dịch vụ; map/geocoding, khoảng cách/điểm và bộ lọc dịch vụ chưa đủ |
| FR-BKG-01 | Chọn cơ sở và dịch vụ | Đã có một phần hoặc cần xác nhận nghiệp vụ | BookingService; /appointments; /staff. Giữ slot, confirm giá, lịch, đổi/hủy, tiếp đón; slot nhập tường minh, chưa có lịch lặp/ngày nghỉ và đặt hộ tại quầy |
| FR-BKG-02 | Ngày giờ và giữ sức chứa | Đã có một phần hoặc cần xác nhận nghiệp vụ | BookingService; /appointments; /staff. Giữ slot, confirm giá, lịch, đổi/hủy, tiếp đón; slot nhập tường minh, chưa có lịch lặp/ngày nghỉ và đặt hộ tại quầy |
| FR-BKG-03 | Thông tin và xem lại | Đã có một phần hoặc cần xác nhận nghiệp vụ | BookingService; /appointments; /staff. Giữ slot, confirm giá, lịch, đổi/hủy, tiếp đón; slot nhập tường minh, chưa có lịch lặp/ngày nghỉ và đặt hộ tại quầy |
| FR-BKG-04 | Tạo và xác nhận lịch | Đã có một phần hoặc cần xác nhận nghiệp vụ | BookingService; /appointments; /staff. Giữ slot, confirm giá, lịch, đổi/hủy, tiếp đón; slot nhập tường minh, chưa có lịch lặp/ngày nghỉ và đặt hộ tại quầy |
| FR-BKG-05 | Biên nhận và thanh toán lịch | Đã có một phần hoặc cần xác nhận nghiệp vụ | BookingService; /appointments; /staff. Giữ slot, confirm giá, lịch, đổi/hủy, tiếp đón; slot nhập tường minh, chưa có lịch lặp/ngày nghỉ và đặt hộ tại quầy |
| FR-BKG-06 | Danh sách và chi tiết lịch | Đã có một phần hoặc cần xác nhận nghiệp vụ | BookingService; /appointments; /staff. Giữ slot, confirm giá, lịch, đổi/hủy, tiếp đón; slot nhập tường minh, chưa có lịch lặp/ngày nghỉ và đặt hộ tại quầy |
| FR-BKG-07 | Đổi và hủy lịch | Đã có một phần hoặc cần xác nhận nghiệp vụ | BookingService; /appointments; /staff. Giữ slot, confirm giá, lịch, đổi/hủy, tiếp đón; slot nhập tường minh, chưa có lịch lặp/ngày nghỉ và đặt hộ tại quầy |
| FR-BKG-08 | Nhắc lịch và đặt lại | Đã có một phần hoặc cần xác nhận nghiệp vụ | BookingService; /appointments; /staff. Giữ slot, confirm giá, lịch, đổi/hủy, tiếp đón; slot nhập tường minh, chưa có lịch lặp/ngày nghỉ và đặt hộ tại quầy |
| FR-CAT-01 | Danh sách và lọc sản phẩm | Đã có một phần hoặc cần xác nhận nghiệp vụ | CatalogService; AccountService. Danh sách SKU, giá, kho, chi tiết và review có điều kiện; lô/hạn dùng chưa có |
| FR-CAT-02 | Chi tiết sản phẩm | Đã có một phần hoặc cần xác nhận nghiệp vụ | CatalogService; AccountService. Danh sách SKU, giá, kho, chi tiết và review có điều kiện; lô/hạn dùng chưa có |
| FR-CAT-03 | Đánh giá sản phẩm và cơ sở | Đã có một phần hoặc cần xác nhận nghiệp vụ | CatalogService; AccountService. Danh sách SKU, giá, kho, chi tiết và review có điều kiện; lô/hạn dùng chưa có |
| FR-CRT-01 | Thêm sửa xóa giỏ hàng | Đã có luồng chính và kiểm thử liên quan | CommerceService; /cart. Giỏ đăng nhập dùng chung, version và merge có idempotency; giỏ khách do frontend giữ đến merge |
| FR-CRT-02 | Đồng bộ và gộp giỏ | Đã có luồng chính và kiểm thử liên quan | CommerceService; /cart. Giỏ đăng nhập dùng chung, version và merge có idempotency; giỏ khách do frontend giữ đến merge |
| FR-ORD-01 | Thông tin giao nhận và báo giá | Đã có một phần hoặc cần xác nhận nghiệp vụ | CommerceService; /orders /refunds /webhooks. COD, quote, tồn, state tiền/hoàn, callback và hàng đợi; VietQR mô phỏng được hỗ trợ; adapter thanh toán thật/đối soát provider và hồ sơ trả từng dòng chưa đủ |
| FR-ORD-02 | Ưu đãi và số tiền | Đã có một phần hoặc cần xác nhận nghiệp vụ | CommerceService; /orders /refunds /webhooks. COD, quote, tồn, state tiền/hoàn, callback và hàng đợi; VietQR mô phỏng được hỗ trợ; adapter thanh toán thật/đối soát provider và hồ sơ trả từng dòng chưa đủ |
| FR-ORD-03 | Tạo đơn và giữ tồn | Đã có một phần hoặc cần xác nhận nghiệp vụ | CommerceService; /orders /refunds /webhooks. COD, quote, tồn, state tiền/hoàn, callback và hàng đợi; VietQR mô phỏng được hỗ trợ; adapter thanh toán thật/đối soát provider và hồ sơ trả từng dòng chưa đủ |
| FR-ORD-04 | Thanh toán và kiểm chứng kết quả | Đã có một phần hoặc cần xác nhận nghiệp vụ | CommerceService; /orders /refunds /webhooks. COD, quote, tồn, state tiền/hoàn, callback và hàng đợi; VietQR mô phỏng được hỗ trợ; adapter thanh toán thật/đối soát provider và hồ sơ trả từng dòng chưa đủ |
| FR-ORD-05 | Tra cứu và theo dõi đơn | Đã có một phần hoặc cần xác nhận nghiệp vụ | CommerceService; /orders /refunds /webhooks. COD, quote, tồn, state tiền/hoàn, callback và hàng đợi; VietQR mô phỏng được hỗ trợ; adapter thanh toán thật/đối soát provider và hồ sơ trả từng dòng chưa đủ |
| FR-ORD-06 | Hủy đơn và xử lý giao thất bại | Đã có một phần hoặc cần xác nhận nghiệp vụ | CommerceService; /orders /refunds /webhooks. COD, quote, tồn, state tiền/hoàn, callback và hàng đợi; VietQR mô phỏng được hỗ trợ; adapter thanh toán thật/đối soát provider và hồ sơ trả từng dòng chưa đủ |
| FR-ORD-07 | Đổi trả và hoàn tiền | Đã có một phần hoặc cần xác nhận nghiệp vụ | CommerceService; /orders /refunds /webhooks. COD, quote, tồn, state tiền/hoàn, callback và hàng đợi; VietQR mô phỏng được hỗ trợ; adapter thanh toán thật/đối soát provider và hồ sơ trả từng dòng chưa đủ |
| FR-ORD-08 | Đối soát và xử lý ngoại lệ | Đã có một phần hoặc cần xác nhận nghiệp vụ | CommerceService; /orders /refunds /webhooks. COD, quote, tồn, state tiền/hoàn, callback và hàng đợi; VietQR mô phỏng được hỗ trợ; adapter thanh toán thật/đối soát provider và hồ sơ trả từng dòng chưa đủ |
| FR-CMS-01 | Danh sách kiến thức | Đã có một phần hoặc cần xác nhận nghiệp vụ | CareService; /articles. Nội dung text/Markdown, duyệt, publish/unpublish; chưa có lịch xuất bản, tham chiếu chuyên môn có cấu trúc và bản nháp thay thế cùng slug |
| FR-CMS-02 | Bài viết chi tiết | Đã có một phần hoặc cần xác nhận nghiệp vụ | CareService; /articles. Nội dung text/Markdown, duyệt, publish/unpublish; chưa có lịch xuất bản, tham chiếu chuyên môn có cấu trúc và bản nháp thay thế cùng slug |
| FR-ACC-01 | Hồ sơ cá nhân và địa chỉ | Đã có một phần hoặc cần xác nhận nghiệp vụ | AccountService; IdentityService. Hồ sơ, địa chỉ, consent, request dữ liệu, favorite, hồ sơ công bố; đổi contact xác minh và fulfillment xuất/xóa tự động chưa có |
| FR-ACC-02 | Hồ sơ sức khỏe của tôi | Đã có một phần hoặc cần xác nhận nghiệp vụ | AccountService; IdentityService. Hồ sơ, địa chỉ, consent, request dữ liệu, favorite, hồ sơ công bố; đổi contact xác minh và fulfillment xuất/xóa tự động chưa có |
| FR-ACC-03 | Yêu thích | Đã có luồng chính và kiểm thử liên quan | AccountService; IdentityService. Hồ sơ, địa chỉ, consent, request dữ liệu, favorite, hồ sơ công bố; đổi contact xác minh và fulfillment xuất/xóa tự động chưa có |
| FR-ACC-04 | Quyền dữ liệu và hỗ trợ | Đã có một phần hoặc cần xác nhận nghiệp vụ | AccountService; IdentityService. Hồ sơ, địa chỉ, consent, request dữ liệu, favorite, hồ sơ công bố; đổi contact xác minh và fulfillment xuất/xóa tự động chưa có |
| FR-STF-01 | Tổng quan công việc tại cơ sở | Đã có một phần hoặc cần xác nhận nghiệp vụ | BookingService; /staff. Lịch theo phạm vi, tiếp đón, bệnh nhân; chưa có tạo lịch tại quầy, điều phối bác sĩ và batch xử lý đóng ca |
| FR-STF-02 | Lịch làm việc và điều phối | Đã có một phần hoặc cần xác nhận nghiệp vụ | BookingService; /staff. Lịch theo phạm vi, tiếp đón, bệnh nhân; chưa có tạo lịch tại quầy, điều phối bác sĩ và batch xử lý đóng ca |
| FR-STF-03 | Tiếp đón và trạng thái khám | Đã có một phần hoặc cần xác nhận nghiệp vụ | BookingService; /staff. Lịch theo phạm vi, tiếp đón, bệnh nhân; chưa có tạo lịch tại quầy, điều phối bác sĩ và batch xử lý đóng ca |
| FR-STF-04 | Ghi chú và thông báo thay đổi | Đã có một phần hoặc cần xác nhận nghiệp vụ | BookingService; /staff. Lịch theo phạm vi, tiếp đón, bệnh nhân; chưa có tạo lịch tại quầy, điều phối bác sĩ và batch xử lý đóng ca |
| FR-MED-01 | Tìm và nhận diện bệnh nhân | Đã có một phần hoặc cần xác nhận nghiệp vụ | CareService; /staff/encounters. Hồ sơ bác sĩ được phân công, nháp/chốt/phụ lục; kê đơn giữ tắt, chưa có từ điển thuốc/chữ ký điện tử |
| FR-MED-02 | Tổng quan và lịch sử khám | Đã có một phần hoặc cần xác nhận nghiệp vụ | CareService; /staff/encounters. Hồ sơ bác sĩ được phân công, nháp/chốt/phụ lục; kê đơn giữ tắt, chưa có từ điển thuốc/chữ ký điện tử |
| FR-MED-03 | Chẩn đoán và ghi nhận lần khám | Đã có một phần hoặc cần xác nhận nghiệp vụ | CareService; /staff/encounters. Hồ sơ bác sĩ được phân công, nháp/chốt/phụ lục; kê đơn giữ tắt, chưa có từ điển thuốc/chữ ký điện tử |
| FR-MED-04 | Đơn thuốc và kết thúc hồ sơ | Chưa tích hợp và đang khóa sử dụng | CareService; /staff/encounters. Hồ sơ bác sĩ được phân công, nháp/chốt/phụ lục; kê đơn giữ tắt, chưa có từ điển thuốc/chữ ký điện tử |
| FR-ADM-01 | Người dùng vai trò và phạm vi | Đã có một phần hoặc cần xác nhận nghiệp vụ | AdminService; CatalogService; DeliveryService. Quản trị danh mục, quyền, nội dung, đơn, giao hàng và audit; chi tiết từng khoảng trống ở mục giới hạn |
| FR-ADM-02 | Cơ sở dịch vụ và lịch khả dụng | Đã có một phần hoặc cần xác nhận nghiệp vụ | AdminService; CatalogService; DeliveryService. Quản trị danh mục, quyền, nội dung, đơn, giao hàng và audit; chi tiết từng khoảng trống ở mục giới hạn |
| FR-ADM-03 | Sản phẩm giá tồn và ưu đãi | Đã có một phần hoặc cần xác nhận nghiệp vụ | AdminService; CatalogService; DeliveryService. Quản trị danh mục, quyền, nội dung, đơn, giao hàng và audit; chi tiết từng khoảng trống ở mục giới hạn |
| FR-ADM-04 | Xử lý đơn và hoàn tiền | Đã có một phần hoặc cần xác nhận nghiệp vụ | AdminService; CatalogService; DeliveryService. Quản trị danh mục, quyền, nội dung, đơn, giao hàng và audit; chi tiết từng khoảng trống ở mục giới hạn |
| FR-ADM-05 | Nội dung và cấu hình sàng lọc | Đã có một phần hoặc cần xác nhận nghiệp vụ | AdminService; CatalogService; DeliveryService. Quản trị danh mục, quyền, nội dung, đơn, giao hàng và audit; chi tiết từng khoảng trống ở mục giới hạn |
| FR-ADM-06 | Cấu hình nghiệp vụ và tích hợp | Đã có một phần hoặc cần xác nhận nghiệp vụ | AdminService; CatalogService; DeliveryService. Quản trị danh mục, quyền, nội dung, đơn, giao hàng và audit; chi tiết từng khoảng trống ở mục giới hạn |
| FR-ADM-07 | Nhật ký và công việc thất bại | Đã có một phần hoặc cần xác nhận nghiệp vụ | AdminService; CatalogService; DeliveryService. Quản trị danh mục, quyền, nội dung, đơn, giao hàng và audit; chi tiết từng khoảng trống ở mục giới hạn |
| FR-ADM-08 | Danh sách và chi tiết giao hàng | Đã có luồng chính và kiểm thử liên quan | AdminService; CatalogService; DeliveryService. Quản trị danh mục, quyền, nội dung, đơn, giao hàng và audit; chi tiết từng khoảng trống ở mục giới hạn |
| FR-ADM-09 | Tạo vận đơn và cập nhật trạng thái | Đã có luồng chính và kiểm thử liên quan | AdminService; CatalogService; DeliveryService. Quản trị danh mục, quyền, nội dung, đơn, giao hàng và audit; chi tiết từng khoảng trống ở mục giới hạn |
| FR-ADM-10 | Giao lại hoàn hàng và hiệu chỉnh | Đã có luồng chính và kiểm thử liên quan | AdminService; CatalogService; DeliveryService. Quản trị danh mục, quyền, nội dung, đơn, giao hàng và audit; chi tiết từng khoảng trống ở mục giới hạn |
| FR-ADM-11 | Đồng bộ hãng vận chuyển và thông báo | Đã có một phần hoặc cần xác nhận nghiệp vụ | AdminService; CatalogService; DeliveryService. Webhook chuẩn hóa nội bộ, ký/chống lặp/sai thứ tự; hãng thật, mapping bỏ mốc và polling bù chưa tích hợp |
| FR-RPT-01 | Báo cáo cơ sở | Đã có một phần hoặc cần xác nhận nghiệp vụ | AdminService /admin/dashboard. Thống kê theo quyền và kỳ; chưa có export và đầy đủ thời gian chờ/định nghĩa doanh thu tài chính |
| FR-RPT-02 | Dashboard hệ thống và chỉ số | Đã có một phần hoặc cần xác nhận nghiệp vụ | AdminService /admin/dashboard. Thống kê theo quyền và kỳ; chưa có export và đầy đủ thời gian chờ/định nghĩa doanh thu tài chính |
| FR-NTF-01 | Thông báo giao dịch đa kênh | Đã có một phần hoặc cần xác nhận nghiệp vụ | Operations; MaintenanceWorker; /me/notifications. Inbox, consent và outbox; push/email giao dịch chưa có adapter, nhắc lịch chỉ inbox |
| FR-NTF-02 | Trung tâm thông báo | Đã có một phần hoặc cần xác nhận nghiệp vụ | Operations; MaintenanceWorker; /me/notifications. Inbox, consent và outbox; push/email giao dịch chưa có adapter, nhắc lịch chỉ inbox |
| FR-NTF-03 | Tùy chọn nhận tin | Đã có một phần hoặc cần xác nhận nghiệp vụ | Operations; MaintenanceWorker; /me/notifications. Inbox, consent và outbox; push/email giao dịch chưa có adapter, nhắc lịch chỉ inbox |
| FR-MOB-01 | Splash onboarding và khởi tạo | Đã có một phần hoặc cần xác nhận nghiệp vụ | API dùng chung; /auth /orders /appointments. Phần lớn là trách nhiệm frontend; backend có session, idempotency, đồng bộ và privacy; OAuth, device token và remote version policy chưa có |
| FR-MOB-02 | Deep link và quay lại thanh toán | Đã có một phần hoặc cần xác nhận nghiệp vụ | API dùng chung; /auth /orders /appointments. Phần lớn là trách nhiệm frontend; backend có session, idempotency, đồng bộ và privacy; OAuth, device token và remote version policy chưa có |
| FR-MOB-03 | Mạng yếu và đồng bộ | Đã có một phần hoặc cần xác nhận nghiệp vụ | API dùng chung; /auth /orders /appointments. Phần lớn là trách nhiệm frontend; backend có session, idempotency, đồng bộ và privacy; OAuth, device token và remote version policy chưa có |
| FR-MOB-04 | Quyền thiết bị và cập nhật | Đã có một phần hoặc cần xác nhận nghiệp vụ | API dùng chung; /auth /orders /appointments. Phần lớn là trách nhiệm frontend; backend có session, idempotency, đồng bộ và privacy; OAuth, device token và remote version policy chưa có |

## Các phần cần làm tiếp để nghiệm thu đầy đủ

1. Chốt nhà cung cấp và hoàn thiện payment/refund/query/đối soát thật, SMS/push, OAuth Apple/Google và hãng vận chuyển thực tế.
2. Hoàn thiện quyền tác vụ chi tiết, calendars/ngày nghỉ/tài nguyên, tạo lịch tại quầy, các bộ lọc/map, các báo cáo xuất bổ sung và cấu hình nghiệp vụ có version.
3. Hoàn thiện sàng lọc ẩn danh và câu hỏi điều kiện, yêu cầu đổi trả theo dòng, bằng chứng file riêng có quét tệp, quy trình dữ liệu và thay contact.
4. Hoàn thiện kê đơn theo D07, tài liệu y khoa/rule đã được duyệt theo D03, nội dung chuẩn và quy trình công bố bản thay thế.
5. Chứng minh hiệu năng, backup/restore, threat review, key encryption, monitoring/alert và UAT thực tế trước production.

SRS gốc được giữ nguyên trong docs/SRS-v1.1.md; mã nguồn không tự thay đổi các yêu cầu chưa triển khai.

## Quyết định bổ sung ngày 08 tháng 11 năm 2026

Người dùng chọn VietQR và xác nhận chỉ mô phỏng. Đã triển khai QR offline chứa payload thử nghiệm không có tài khoản ngân hàng, giả lập kết quả thanh toán và hoàn; chỉ ánh xạ route simulation trong Development/Testing. Production chặn cấu hình simulation. Đã bổ sung vai trò phụ và role context từng phiên, quyền Export riêng, CSV lịch khám và demo seed tùy chọn. Các phần này không biến adapter ngân hàng thật, SMS hoặc push thành đã tích hợp.
