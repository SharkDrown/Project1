Hệ thống Quản lý Thư viện

Nicebrary là ứng dụng web Full-stack quản lý thư viện theo kiến trúc Single Page Application (SPA) kết hợp RESTful API, tích hợp phân quyền đa vai trò, xuất báo cáo thống kê Excel, thông báo trong ứng dụng và chatbot hỏi đáp ứng dụng RAG.

Kỹ thuật đã áp dụng

- Xác thực & phân quyền nâng cao:Xác thực người dùng bằng JWT kết hợp Refresh Token, áp dụng phân quyền dựa trên vai trò (Role-based) và chính sách (Policy-based Authorization) trên từng endpoint cho 3 nhóm: Reader (Độc giả),Librarian** (Thủ thư) và Admin (Quản trị viên).
- Tối ưu hiệu năng truy vấn: Áp dụng `AsNoTracking` trong Entity Framework Core cho các tác vụ đọc dữ liệu nhằm giảm chi phí theo dõi trạng thái, kết hợp lập trình bất đồng bộ `async/await` để cải thiện khả năng xử lý đồng thời của API.
- Chuẩn hóa & tài liệu hóa API: Thiết kế các endpoint theo chuẩn RESTful và tích hợp Swagger để mô tả, tra cứu và kiểm thử trực tiếp.
- Tích hợp AI với kiến trúc RAG: Triển khai cơ chế mã hóa văn bản (text embeddings) lưu trữ trên cơ sở dữ liệu vector kết hợp LLM, giúp chatbot truy xuất đúng ngữ cảnh nghiệp vụ trước khi sinh câu trả lời.

Tính năng đã hoàn thiện

* Giao diện & Trải nghiệm người dùng
- Giao diện SPA responsive xây dựng với Angular 19 và Angular Material.
- Tách biệt không gian làm việc phù hợp cho từng vai trò: cổng thông tin Độc giả và trang quản trị (Dashboard) dành cho Thủ thư / Quản trị viên.

* Quản lý dữ liệu & Vận hành
- Thực hiện đầy đủ nghiệp vụ CRUD cho dữ liệu sách (đầu sách, bản sao sách) và tài khoản người dùng.
- Hỗ trợ thống kê và xuất báo cáo ra file Excel.
- Hệ thống thông báo trong ứng dụng (in-app notifications) gửi có mục tiêu đến đúng đối tượng người dùng.

* Hỗ trợ tự động & API
- Chatbot hỏi đáp tự động (RAG) giải đáp thông tin thư viện dựa trên dữ liệu văn bản đã được nhúng vector.
- Tài liệu Swagger UI đầy đủ giúp theo dõi và kiểm thử toàn bộ hệ thống API.
