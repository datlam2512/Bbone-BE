# Upload ảnh danh mục

## Luồng upload
Vào Sản phẩm, Phòng khám hoặc Nội dung → Thêm mới/Chỉnh sửa → Tải ảnh lên/Thay ảnh → chọn tệp → chờ xem trước → Lưu thay đổi.

- JPG, PNG hoặc WebP, tối đa 5 MB; tối đa 8192 pixel mỗi chiều và 20 megapixel.
- Backend giải mã ảnh, chuẩn hóa hướng EXIF, bỏ metadata, giảm cạnh dài còn tối đa 2560 pixel, rồi xuất WebP.
- Mỗi lần upload tạo object mới trong Supabase Storage theo đường dẫn `products/{id}.webp`, `clinics/{id}.webp` hoặc `articles/{id}.webp`.
- Backend ghi URL công khai cùng loại ảnh, bucket, object path, kích thước, người upload và thời gian vào bảng PostgreSQL `PublicImages`. Khi biểu mẫu danh mục được lưu, URL cũng được gắn vào sản phẩm, bài viết hoặc hồ sơ phòng khám.
- Ảnh danh mục là tài nguyên công khai. Không tải hồ sơ sức khỏe hay giấy tờ riêng tư ở đây. Bằng chứng riêng tư tiếp tục dùng luồng attachment riêng.
- Lời mời nhân viên và chính sách bài viết vẫn giữ quy trình hiện tại.

## Cấu hình Supabase
1. Trong Supabase Storage, tạo bucket công khai tên `public-media` (hoặc tên đặt trong cấu hình). Bucket cần public read để trình duyệt hiển thị URL; thao tác upload vẫn do backend xác thực.
2. Trên Render API đặt các biến:
   - `SupabaseStorage__Url` — Project URL, ví dụ `https://<project-ref>.supabase.co`.
   - `SupabaseStorage__Bucket` — `public-media` hoặc bucket đã tạo.
   - `SupabaseStorage__SecretKey` — secret key server-side (`sb_secret_...`). Có thể dùng `SupabaseStorage__ServiceRoleKey` nếu đang dùng `service_role` JWT cũ.
3. Không đặt secret key trong frontend, không commit vào appsettings, và không gửi key ra response.
4. Áp migration `20261114103000_PublicImages` lên PostgreSQL trước khi upload ảnh. Dùng migration job hiện có (`Migrate=true` / `--Migrate=true`) hoặc pipeline migration của Render.

Backend gọi Supabase Storage REST API bằng POST tới `/storage/v1/object/{bucket}/{path}`. Ảnh hiển thị qua public object URL của Supabase; frontend lưu URL trả về vào trường `imageUrl`, `coverImageUrl` hoặc gallery khi bấm Lưu.

## API
- POST `/api/v1/admin/media/products|clinics|articles`, multipart/form-data với một trường `file`.
- Response: `{url,width,height,size,contentType}`. URL là link công khai Supabase.
- GET `/api/v1/admin/media` đọc thư viện từ bảng `PublicImages`; ảnh cũ trên ổ đĩa được trả thêm để tương thích.
- Ảnh được lưu trữ (archive) sẽ ẩn khỏi thư viện; object Supabase và URL đã gắn vào bản ghi được giữ lại để tránh hỏng liên kết lịch sử.
- Quyền: products = Admin/Commerce; clinics = Admin; articles = Admin/Editor/Doctor.
- `/media/uploads/{id}.webp` còn phục vụ các ảnh cũ trên ổ đĩa. Ảnh mới không cần proxy `/media` qua Render.
