# Biên bản Họp Sprint Review & Sprint Retrospective — Sprint 02
## Dự án: Hệ thống Quản trị Kinh doanh — Công ty ABC Logistics (`ABC Business Management`)

| Thuộc tính | Nội dung chi tiết |
| :--- | :--- |
| **Giai đoạn nghiệm thu** | **Sprint 02** (`PB-02` .. `PB-07` — Tổng **26 Story Points**) |
| **Mã công việc (Task)** | `TASK-37` — Chuẩn bị kịch bản demo trực tiếp, tổ chức nghiệm thu và lập Biên bản Sprint 02 Review & Sprint Retrospective |
| **Liên kết GitHub Issues** | Milestone `#2`, Parent Issues `#23..#28` (`PB-02..PB-07`), Issue `#46` (`TASK-37`) |
| **Người chủ trì & thư ký** | Nguyễn Khả Như (`KN12345N`) — Phân tích Nghiệp vụ (BA) & Quản lý Dự án (PM) |
| **Thành viên tham dự** | Trần Ngọc Long (`LONGTRAN2700`), Nguyễn Khả Như (`KN12345N`), Lê Quang Linh (`linh285`), Thạch Ý (`ThachY-23120411`), Đặng Hữu Phú (`PhuHuuDang`) |
| **Kết quả nghiệm thu** | **ĐỒNG Ý NGHIỆM THU 100% (`PB-02..PB-07` — 26/26 SP Đạt toàn bộ Acceptance Criteria & Definition of Done)** |

---

# PHẦN I — BIÊN BẢN HỌP SPRINT 02 REVIEW (NGHIỆM THU SẢN PHẨM)

## 1. Mục tiêu Buổi Sprint 02 Review

1. Trình diễn trực tiếp (Live Demo) luồng vận hành hoàn chỉnh trên giao diện Web (`React + Vite`), kết nối RESTful API (`.NET 10 Web API`) và cơ sở dữ liệu `PostgreSQL` thật với đầy đủ 6 vai trò phòng ban.
2. Đối chiếu kết quả sản phẩm với toàn bộ Tiêu chí Chấp nhận của **6 User Stories (`PB-02` .. `PB-07`)**, **50 kịch bản kiểm thử E2E (`TC-PB02-01` .. `TC-PB07-06`)**, **160 bài kiểm thử tự động trên CI** và tiêu chuẩn Hoàn thành (*Definition of Done — DoD*).

---

## 2. Kịch bản Trình diễn Trực tiếp trên Hệ thống (Live Demo Walkthrough)

| Bước Demo | Phân hệ / Màn hình Trình diễn | Người trình bày | Thao tác thực hiện & Kết quả quan sát thực tế |
| :---: | :--- | :--- | :--- |
| **Bước 1** | **Đăng nhập JWT (`/login`) & Ứng dụng đa phòng ban (`PB-02`)** | Trần Ngọc Long & Lê Quang Linh | - Truy cập `http://localhost:5173` khi chưa đăng nhập → Tự động điều hướng về `/login`. <br>- Nhập sai mật khẩu → Trả `401 INVALID_CREDENTIALS`, hiện cảnh báo đỏ rõ ràng. <br>- Đăng nhập tài khoản `admin / Admin@123` → Cấp JWT Bearer, chuyển sang `/`, `Header` hiển thị **Quản trị hệ thống (`QT-001`)**, `Sidebar` hiển thị đầy đủ menu Quản trị và Nhật ký. |
| **Bước 2** | **Quản trị Người dùng, Khóa tức thì & Chặn tự khóa (`/admin/users` — `PB-03`)** | Trần Ngọc Long & Thạch Ý | - Trên `/admin/users`, quan sát 3 thẻ KPI (*Tổng*, *Đang hoạt động*, *Đang bị khóa*) và dòng tài khoản đang đăng nhập gắn nhãn `Bạn` kèm nút *Khóa* bị vô hiệu hóa (`422 SELF_LOCK_FORBIDDEN` ở Backend). <br>- Tạo người dùng mới vai trò `Operations`, đăng nhập thử trên tab ẩn danh thành công. <br>- Admin bấm **Khóa** tài khoản vừa tạo kèm lý do → Ngay thao tác tiếp theo ở tab ẩn danh bị chặn `403 ACCOUNT_LOCKED`, tự đăng xuất về `/login?reason=locked`. |
| **Bước 3** | **Quản lý Khách hàng & Chặn khách hàng tạm ngưng (`/customers` — `PB-04`)** | Trần Ngọc Long & Thạch Ý | - Đăng nhập bằng Chuyên viên Kinh doanh `an.nguyen / Sales@123` → `Sidebar` tự động đổi nhãn **Phòng Kinh doanh (`KD`)** và ẩn menu *Quản trị*, *Nhật ký hệ thống*. <br>- Tạo mới khách hàng đủ *Người đại diện pháp luật*, thử nhập trùng mã `KH-ABC-001` → Báo lỗi `409 CUSTOMER_CODE_EXISTS` ngay dưới trường Mã khách hàng. <br>- Tạm ngưng khách hàng vừa tạo → Khách hàng chuyển sang tab *Tạm ngưng*, biến mất khỏi dropdown Tạo hợp đồng và bị chặn `422 CUSTOMER_INACTIVE` nếu gọi API trực tiếp. |
| **Bước 4** | **Trang chủ dữ liệu thật (`/`), Danh sách & Chi tiết Hợp đồng (`/contracts`, `/contracts/:id` — `PB-05`)** | Trần Ngọc Long | - Tạo hợp đồng nháp kèm tệp `.pdf` → Trường người tạo tự động ghi `NV-KD-001 \| Nguyễn Văn An` từ JWT. <br>- Về Trang chủ (`/`) và `/contracts`: KPI và bảng dữ liệu hiển thị trực tiếp từ `GET /api/contracts`, thử tìm kiếm từ thanh Search trên `Header`, lọc theo khách hàng/trạng thái, phân trang và kiểm tra trạng thái rỗng. <br>- Mở `/contracts/:id` và bấm **Tải xuống** tệp `.pdf` → Tải về đúng tệp gốc qua API có gắn Bearer Token. |
| **Bước 5** | **Chỉnh sửa Hợp đồng theo `CTR-01` (`/contracts/:id/edit` — `PB-06`)** | Trần Ngọc Long & Thạch Ý | - Mở `/contracts/:id/edit` cho hợp đồng `Draft`: cập nhật giá trị, điều khoản, xóa tệp cũ, tải thêm tệp mới và kiểm chứng tính năng tự lưu tạm `sessionStorage` + Modal xác nhận *Hủy*. <br>- Kiểm chứng trạng thái khóa (VD: `Submitted` / `Approved` / `Active` / `Rejected`): Backend trả `422 CONTRACT_EDIT_FORBIDDEN`, giao diện ẩn nút sửa và hiển thị cảnh báo khóa rõ ràng nếu mở trực tiếp URL chỉnh sửa. |
| **Bước 6** | **Nhật ký Hệ thống Append-Only (`/audit-logs` — `PB-07`) & Bằng chứng CI (`160 tests`)** | Lê Quang Linh & Đặng Hữu Phú | - Đăng nhập Ban Giám đốc `huy.vo / Director@123` → Mở `/audit-logs`, kiểm tra toàn bộ vết `LOGIN`, `CREATE`, `UPDATE`, `UPLOAD_ATTACHMENT`, `DELETE_ATTACHMENT`, `STATUS_CHANGE` vừa thao tác ở các bước trên; mở Modal so sánh dữ liệu JSON Trước/Sau thay đổi. <br>- Trình diễn kết quả chạy CI GitHub Actions xanh 100% với **160 / 160 bài kiểm thử** trên PostgreSQL 16 (`60 IntegrationTests`, `20 Infrastructure.Tests`, `58 UnitTests`, `16 Api.Tests`, `6 Frontend tests`). |

---

## 3. Bảng Đối chiếu Nghiệm thu 6 User Stories (`PB-02` .. `PB-07`) & DoD

### 3.1. Đối chiếu Nghiệm thu theo Product Backlog

| Mã PB | Story Points | Tiêu chí Chấp nhận Cốt lõi (Acceptance Criteria) | Bằng chứng Nghiệm thu (Code / API / Test) | Kết quả |
| :---: | :---: | :--- | :--- | :---: |
| **PB-02** | 5 SP | Đăng nhập JWT bằng username/email; sai trả `401`; tài khoản khóa trả `403`; token hết hạn tự đăng xuất `/login`; lấy danh tính người thao tác từ JWT thay danh tính cứng Sprint 01. | `AuthController`, `JwtTokenService`, `LoginPage`, `AuthContext`, `TC-PB02-01..08` | **ĐẠT** |
| **PB-03** | 5 SP | Admin tạo/sửa/khóa/mở khóa tài khoản với 6 vai trò phòng ban; chặn trùng (`409`); chặn tự khóa (`422`); khóa tài khoản thu hồi token tức thì; phân quyền RBAC `403` đúng cho đủ 6 vai trò. | `UsersController`, `UserService`, `UsersAdminPage`, `ProtectedRoute`, `AuthAndUsersApiTests` (20 tests), `TC-PB03-01..11` | **ĐẠT** |
| **PB-04** | 5 SP | Sales/Admin tạo/sửa/tạm ngưng/kích hoạt khách hàng đủ `legalRepresentative`; mã khách hàng `UNIQUE` (`409`); khách hàng `Inactive` bị chặn lập/sửa hợp đồng (`422`); vai trò khác chỉ xem. | `CustomersController`, `CustomerService`, `CustomersPage`, `CustomersApiTests`, `CustomerValidationTests`, `TC-PB04-01..09` | **ĐẠT** |
| **PB-05** | 3 SP | Danh sách hợp đồng có tìm kiếm, lọc theo khách hàng/trạng thái, phân trang, trạng thái rỗng; xem chi tiết hợp đồng kèm tải xuống tệp đính kèm thật; Trang chủ dùng dữ liệu thật. | `ContractsController`, `ContractsListPage`, `ContractDetailPage`, `DashboardPage`, `ContractsSprint02ApiTests`, `TC-PB05-01..08` | **ĐẠT** |
| **PB-06** | 3 SP | Chỉnh sửa hợp đồng & quản lý tệp chỉ cho phép khi ở `Draft` hoặc `RevisionRequested` (`CTR-01`); toàn bộ 7 trạng thái còn lại trả `422 CONTRACT_EDIT_FORBIDDEN`; cập nhật `updatedBy`/`updatedAt`. | `ContractService.UpdateAsync`, `EditContractPage`, `ContractUpdateValidationTests` (12 tests), `ContractsSprint02ApiTests` (7 locked statuses), `TC-PB06-01..08` | **ĐẠT** |
| **PB-07** | 5 SP | Tự động ghi nhận lịch sử bất biến (`audit_logs` append-only) kèm actor, thời điểm UTC, trạng thái trước/sau, snapshot JSON độc lập; chỉ `Management`/`Admin` xem; không tồn tại API sửa/xóa. | `AuditLogService`, `AuditLogsController`, `AuditLogsPage`, `AuditLogsApiTests`, `TC-PB07-01..06` | **ĐẠT** |

### 3.2. Kiểm tra Tiêu chuẩn Hoàn thành Chung (Definition of Done — DoD)
- [x] Đầy đủ tài liệu Đặc tả & API Contract (`TASK-21`), Use Case UML (`TASK-22`), UI/UX Design Spec (`TASK-26`), Class & Sequence Diagrams (`TASK-28`), Test Cases (`TASK-27`) và Báo cáo E2E (`TASK-35`).
- [x] Toàn bộ mã nguồn Backend (`.NET 10`) và Frontend (`React + TypeScript`) biên dịch sạch (`0 errors, 0 warnings`).
- [x] Cơ sở dữ liệu PostgreSQL áp dụng tự động 2 Migration và Seed đủ 6 tài khoản phòng ban + 3 khách hàng mẫu, bảo toàn 100% dữ liệu và kiểm thử hồi quy Sprint 01.
- [x] **160 / 160 bài kiểm thử tự động** và **50 / 50 kịch bản kiểm thử E2E Sprint 02** vượt qua 100% trên GitHub Actions CI.
- [x] Đóng đủ 18 Task Issues (`#29..#46`) và cập nhật đầy đủ `README.md`, Báo cáo Tổng kết Sprint 02.

---

# PHẦN II — BIÊN BẢN HỌP SPRINT 02 RETROSPECTIVE (CẢI TIẾN QUY TRÌNH)

## 1. Đánh giá Kết quả Thực thi Action Items từ Sprint 01

| Mã hành động | Nội dung đề ra cuối Sprint 01 | Kết quả thực hiện trong Sprint 02 | Trạng thái |
| :---: | :--- | :--- | :---: |
| **AI-S01-01** | Chuẩn hóa `TEST_POSTGRES_CONNECTION` và hướng dẫn test nhanh cho PostgreSQL. | Đã cập nhật `PostgresFixture.cs` (`Infrastructure.Tests`) đồng bộ với `ApiDatabaseFixture.cs` và cập nhật chi tiết mục 7 của `README.md`; toàn bộ `Infrastructure.Tests` (20 tests) chạy trong 1s trực tiếp với PostgreSQL 16 mà không cần Docker. | **Hoàn thành 100%** |
| **AI-S01-02** | Duy trì quy trình *API Contract First* và viết đủ Boundary/RBAC test cases từ Chặng 2. | `docs/specs/sprint-02-spec.md` (`TASK-21`) và 50 test cases (`TASK-27`) được chốt ngay Chặng 1–2 giúp khớp 100% DTO/mã lỗi giữa BE, FE và QA. | **Hoàn thành 100%** |
| **AI-S01-03** | Tái sử dụng `ProblemDetails`, `AttachmentDropzone`, `ApiDatabaseFixture`. | Tái sử dụng triệt để trên 6 màn hình mới và 4 lớp Integration Tests, nâng tốc độ hoàn thành từ 8 SP (Sprint 01) lên **26 SP** (Sprint 02). | **Hoàn thành 100%** |

---

## 2. Những Điểm Nhóm Đã Thực hiện Tốt (What Went Well)

1. **Tăng tốc Vận tốc vượt trội (`8 SP → 26 SP`) nhưng giữ nguyên độ ổn định 100%**:
   - Nhờ nền tảng Clean Architecture và bộ Design System đã chuẩn hóa từ Sprint 01, cả 6 PBs với độ phức tạp cao (JWT, RBAC, `CTR-01`, AuditLog JSONB) đều về đích đúng chuẩn, không có lỗi nghiêm trọng tồn đọng.
2. **Chất lượng Bộ Kiểm thử Tự động đạt độ tin cậy cao ngay lần chạy CI đầu tiên**:
   - Việc thiết kế Integration Tests có cơ chế dọn dẹp dữ liệu thử nghiệm trong khối `finally` (`CustomersApiTests`, `AuthAndUsersApiTests`) và tách biệt khỏi dữ liệu seed gốc giúp toàn bộ **160 / 160 tests** chạy xanh ngay từ lần đầu trên GitHub Actions PostgreSQL 16 mà không xảy ra lỗi thứ tự chạy (flaky tests).
3. **Chiến lược Tách nhánh & Merge Thông minh**:
   - Nhánh Frontend (`TASK-32`, `TASK-33`) được triển khai song song dựa trên API Contract đã chốt ở Chặng 1 và vượt qua CI độc lập trong khi chờ các nhánh Backend Chặng 3.
   - Áp dụng thống nhất `--merge` (Merge Commit) cho chuỗi PR phụ thuộc (`TASK-23 → 24 → 25`, `TASK-29 → 30 → 31`, `TASK-32 → 33`) giúp giữ nguyên lịch sử đóng góp của từng thành viên và không phát sinh xung đột hash.

---

## 3. Những Điểm Cần Cải thiện (What Could Be Improved)

1. **Quy trình Kiểm tra Chiều nhánh & Nội dung PR khi Mở Pull Request**:
   - Trong quá trình đẩy nhánh ở Chặng 2, có phát sinh một PR bị mở ngược chiều (`base` chọn nhánh feature thay vì `main`) và nhầm vị trí ghi từ khóa `Closes #<id>` vào tiêu đề thay vì phần mô tả. Nhóm cần duy trì checklist kiểm tra nhanh trước khi bấm *Create pull request*.
2. **Đồng bộ Lịch trình Liên lạc ở các Chặng Đường găng (Critical Path)**:
   - Ở Chặng 3 (Backend APIs), việc chậm kết nối tạm thời giữa các thành viên có thể ảnh hưởng tới thời điểm đẩy bộ Integration Tests (`TASK-34`). Nhóm cần thống nhất khung giờ check-in ngắn hằng ngày trên nhóm chat để bàn giao sớm khi có lịch bận cá nhân.
3. **Chuẩn bị Kiến trúc Nghiệp vụ Sớm cho Sprint 03 (Workflow Phê duyệt Động)**:
   - Sprint 03 gồm `PB-08` (Cấu hình loại hồ sơ & quy trình phê duyệt động 2 tầng — 8 SP), `PB-09` (Gửi duyệt hợp đồng & chống double-submit `CTR-02/03/04` — 5 SP), `PB-10` (Duyệt/Từ chối/Yêu cầu sửa có locking chống race condition `APR-01..05` — 8 SP) và `PB-15` (Chốt phạm vi AI Agent với giảng viên — 3 SP). Đây là chặng có độ phức tạp logic cao nhất, cần thiết kế lược đồ CSDL `WorkflowDefinition/Steps` & `WorkflowInstance/StepInstances` thật kỹ ngay đầu Chặng 1.

---

## 4. Kế hoạch Hành động Cụ thể cho Sprint 03 (Action Items for Sprint 03)

| Mã hành động | Nội dung cải tiến áp dụng cho Sprint 03 (`PB-08, PB-09, PB-10, PB-15` — 24 SP) | Người phụ trách chính | Thời hạn áp dụng |
| :---: | :--- | :--- | :---: |
| **AI-S02-01** | Đưa vào sử dụng Checklist chuẩn 4 bước trước khi mở PR (`git pull origin main` → kiểm tra `base: main <- compare: <branch>` → ghi `Closes #<id>` vào **Description** → kiểm tra không lẫn file cấu hình cục bộ). | Toàn bộ 5 thành viên nhóm | Xuyên suốt Sprint 03 |
| **AI-S02-02** | Thiết kế sớm kiến trúc quy trình phê duyệt động 2 tầng (`DocumentType`, `WorkflowDefinition`/`Steps`, `WorkflowInstance`/`StepInstances`), cơ chế `Idempotency-Key` chống double-submit (`PB-09`) và transaction locking chống race condition duyệt đồng thời (`PB-10`) ngay ở Chặng 1 Sprint 03. | Nguyễn Khả Như (`KN12345N`), Lê Quang Linh (`linh285`), Thạch Ý (`ThachY-23120411`) | Chặng 1 Sprint 03 |
| **AI-S02-03** | Làm việc sớm với giảng viên hướng dẫn trong đầu Sprint 03 để chốt văn bản phạm vi tính năng AI Agent (`PB-15`) và yêu cầu đồng bộ kho mã nguồn (GitHub/GitLab), tránh rủi ro dồn việc cuối kỳ. | Nguyễn Khả Như (`KN12345N`) & Trần Ngọc Long (`LONGTRAN2700`) | Tuần 1 Sprint 03 |
| **AI-S02-04** | Tiếp tục duy trì kỷ luật tự dọn dữ liệu thử nghiệm trong `finally` của Integration Tests và mở rộng kiểm thử đồng thời (Concurrency Tests) cho luồng `Submit` (`PB-09`) và `Approve/Reject` (`PB-10`). | Đặng Hữu Phú (`PhuHuuDang`) | Chặng 2 & 4 Sprint 03 |
