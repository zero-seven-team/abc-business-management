# Báo cáo Tổng kết Sprint 02 (Sprint 02 Completion Report)
## Dự án: Hệ thống Quản trị Kinh doanh — Công ty ABC Logistics (`ABC Business Management`)

| Thuộc tính | Nội dung chi tiết |
| :--- | :--- |
| **Tên dự án** | Hệ thống Quản trị Kinh doanh — Công ty ABC Logistics (`ABC Business Management`) |
| **Thuộc giai đoạn** | **Sprint 02** (Xác thực JWT, Phân quyền RBAC 6 phòng ban, Khách hàng, Danh sách/Chi tiết/Chỉnh sửa Hợp đồng `CTR-01` & Nhật ký Append-Only) |
| **Hạng mục Product Backlog** | `PB-02` (5 SP), `PB-03` (5 SP), `PB-04` (5 SP), `PB-05` (3 SP), `PB-06` (3 SP), `PB-07` (5 SP) |
| **Điểm độ phức tạp (Story Points)** | **26 SP** *(Lũy kế dự án đến hết Sprint 02: **34 / 172 SP**)* |
| **Tổng khối lượng công việc** | **18 Tasks** (`TASK-20` đến `TASK-37`) — **116 giờ công (116h)** |
| **Liên kết GitHub Milestone & Issues** | Milestone `#2` (`Sprint 02`), 6 Parent User Story Issues (`#23..#28`) và 18 Task Issues (`#29..#46`) |
| **Người lập báo cáo** | Nguyễn Khả Như (`KN12345N`) — Phân tích Nghiệp vụ (BA) & Quản lý Dự án (PM) |
| **Trạng thái Sprint** | **HOÀN THÀNH 100% (18/18 Tasks — 26/26 Story Points)** |

---

## 1. Mục tiêu Sprint 02 (Sprint Goal)

Sau khi hoàn thiện nền tảng kiến trúc và luồng tạo hợp đồng Bản nháp (`PB-01`) ở Sprint 01, **Sprint 02** tập trung chuyển hóa hệ thống sang mô hình vận hành đa phòng ban thực thụ với 4 mục tiêu trọng tâm:

1. **Xác thực JWT & Phân quyền RBAC 6 Phòng ban (`PB-02`, `PB-03`)**:
   - Thay thế hoàn toàn danh tính người tạo mặc định của Sprint 01 bằng xác thực **JWT Bearer (HS256)** và băm mật khẩu **PBKDF2**.
   - Khởi tạo đầy đủ 6 vai trò phòng ban (`Sales`, `Operations`, `Accounting`, `Legal`, `Management`, `Admin`), kiểm soát phân quyền nhất quán ở cả Backend API (`401`/`403`) và giao diện Frontend (`ProtectedRoute`, `Sidebar`, `Header`), bảo đảm khóa tài khoản thu hồi hiệu lực token tức thì và chặn Admin tự khóa (`422 SELF_LOCK_FORBIDDEN`).
2. **Hoàn thiện Quản lý Khách hàng & Danh mục Đối tác (`PB-04`)**:
   - Cho phép Kinh doanh & Quản trị tạo, chỉnh sửa, tìm kiếm, tạm ngưng và kích hoạt lại khách hàng; chặn trùng mã khách hàng (`409`) và chặn lập/sửa hợp đồng cho khách hàng đang tạm ngưng (`422 CUSTOMER_INACTIVE`).
3. **Tra cứu Hợp đồng, Tải/Xóa Tệp & Chỉnh sửa theo Quy tắc `CTR-01` (`PB-05`, `PB-06`)**:
   - Nâng cấp Trang chủ (`/`) sang dữ liệu thật từ `GET /api/contracts`, xây dựng Danh sách hợp đồng có tìm kiếm/lọc/phân trang, Chi tiết hợp đồng có tải xuống tệp đính kèm thật, và màn hình Chỉnh sửa hợp đồng bảo vệ nghiêm ngặt quy tắc **`CTR-01`** (chỉ sửa được ở `Draft` hoặc `RevisionRequested`).
4. **Nhật ký Kiểm toán Append-Only & Đảm bảo Chất lượng (`PB-07`, `AI-S01-01..03`)**:
   - Xây dựng bảng `audit_logs` tách biệt, chỉ ghi thêm (không sửa/xóa), lưu snapshot `jsonb` trước và sau thay đổi trong cùng transaction nghiệp vụ; cung cấp màn hình tra cứu chỉ đọc cho Ban Giám đốc & Quản trị viên.
   - Mở rộng bộ kiểm thử tự động lên **160 bài kiểm thử** chạy 100% xanh trên GitHub Actions CI với PostgreSQL 16.

---

## 2. Bảng Theo dõi Trạng thái Hoàn thành 18 Công việc (`TASK-20` .. `TASK-37`)

| Mã Task | GitHub Issue | PR | Tên công việc chi tiết | Phụ trách | Chặng | Giờ ước lượng | Giờ thực tế | Trạng thái | Sản phẩm bàn giao chính (Deliverables) |
| :---: | :---: | :---: | :--- | :--- | :---: | :---: | :---: | :---: | :--- |
| `TASK-20` | `#29` | `#52` | Cập nhật `Sprint_Plan.xlsx` (rà soát đủ 32 PBs & lập Sprint 02 Backlog 18 tasks), tạo Milestone `#2` & 24 Issues (`#23..#46`) | Trần Ngọc Long (`LONGTRAN2700`) | Chặng 1 | 3h | 3h | **Done** | `docs/planning/Sprint_Plan.xlsx`, Milestone `#2`, Issues `#23..#46` |
| `TASK-21` | `#30` | `#48` | Phân tích nghiệp vụ & chốt Tài liệu Đặc tả và API Contract Sprint 02 | Nguyễn Khả Như (`KN12345N`) | Chặng 1 | 6h | 6h | **Done** | `docs/specs/sprint-02-spec.md` |
| `TASK-22` | `#31` | `#49` | Thiết kế sơ đồ Use Case tổng hợp và đặc tả chi tiết `UC-02`..`UC-11` | Nguyễn Khả Như (`KN12345N`) | Chặng 1 | 5h | 5h | **Done** | `docs/uml/use-case-sprint-02.md` |
| `TASK-23` | `#32` | `#47` | Thiết kế bảng `users`, `audit_logs`, mở rộng `customers`/`contracts`, Migration Sprint 02 & Seed 6 tài khoản PBKDF2 | Lê Quang Linh (`linh285`) | Chặng 2 | 8h | 8h | **Done** | Entities, EF Configurations, Migration `AddSprint02AuthUsersAndAuditLogs`, `UserSeedData` |
| `TASK-24` | `#33` | `#50` | Hạ tầng JWT Bearer (HS256), `ITokenService`, `ICurrentUserService`, `PasswordHashService`, RBAC 6 vai trò & Swagger Bearer | Lê Quang Linh (`linh285`) | Chặng 2 | 8h | 8h | **Done** | `JwtTokenService`, `CurrentUserService`, `JwtAuthenticationExtensions`, `GlobalExceptionHandler` |
| `TASK-25` | `#34` | `#55` | Lõi dịch vụ `AuditLogService` append-only lưu snapshot JSON và endpoint tra cứu `GET /api/audit-logs` | Lê Quang Linh (`linh285`) | Chặng 2 | 6h | 6h | **Done** | `IAuditLogService`, `AuditLogService`, `AuditLogsController` |
| `TASK-26` | `#35` | `#53` | Thiết kế giao diện & lập Đặc tả UI/UX Design Spec Sprint 02 cho 6 màn hình trọng tâm | Trần Ngọc Long (`LONGTRAN2700`) | Chặng 2 | 5h | 5h | **Done** | `docs/design/sprint-02/UI-UX-Design-Spec-Sprint02.md` |
| `TASK-27` | `#36` | `#51` | Thiết kế bộ 50 kịch bản kiểm thử chi tiết Sprint 02 (`TC-PB02-01`..`TC-PB07-06`) áp dụng `AI-S01-02` | Đặng Hữu Phú (`PhuHuuDang`) | Chặng 2 | 6h | 6h | **Done** | `docs/testing/test-cases-sprint-02.md` |
| `TASK-28` | `#37` | `#56` | Thiết kế Class Diagram mở rộng & Sequence Diagrams các luồng Sprint 02 | Thạch Ý (`ThachY-23120411`) | Chặng 3 | 5h | 5h | **Done** | `docs/uml/class-sequence-sprint-02.md` |
| `TASK-29` | `#38` | `#57` | Xây dựng API Xác thực (`POST /api/auth/login`, `GET /api/auth/me`) và Quản trị Người dùng (`/api/users/**`) | Thạch Ý (`ThachY-23120411`) | Chặng 3 | 7h | 7h | **Done** | `AuthController`, `AuthService`, `UsersController`, `UserService`, `UserValidator` |
| `TASK-30` | `#39` | `#60` | Mở rộng API Khách hàng (CRUD, `409` trùng mã, tạm ngưng/kích hoạt, RBAC, AuditLog) & cập nhật JWT cho test Sprint 01 | Thạch Ý (`ThachY-23120411`) | Chặng 3 | 6h | 6h | **Done** | `CustomersController`, `CustomerService`, `CustomerValidator`, `ApiDatabaseFixture` |
| `TASK-31` | `#40` | `#61` | Mở rộng API Hợp đồng: danh sách phân trang/lọc, sửa theo `CTR-01`, tải/xóa tệp, lấy danh tính JWT & ghi AuditLog | Thạch Ý (`ThachY-23120411`) | Chặng 3 | 8h | 8h | **Done** | `ContractsController`, `ContractService`, `ContractAttachmentService` |
| `TASK-32` | `#41` | `#58` | Frontend Xác thực JWT (`AuthContext`, `LoginPage`, `ProtectedRoute`, Axios Bearer), `Sidebar`/`Header` động & `/admin/users` | Trần Ngọc Long (`LONGTRAN2700`) | Chặng 4 | 8h | 8h | **Done** | `LoginPage.tsx`, `UsersAdminPage.tsx`, `AuthContext.tsx`, `ProtectedRoute.tsx`, `Sidebar.tsx`, `Header.tsx` |
| `TASK-33` | `#42` | `#59` | Frontend Khách hàng, Danh sách/Chi tiết/Chỉnh sửa HĐ (`CTR-01`), Nhật ký `/audit-logs`, Dashboard thật & test FE | Trần Ngọc Long (`LONGTRAN2700`) | Chặng 4 | 10h | 10h | **Done** | `CustomersPage`, `ContractsListPage`, `ContractDetailPage`, `EditContractPage`, `AuditLogsPage`, `DashboardPage`, `sprint02Helpers.test.cjs` |
| `TASK-34` | `#43` | `#62` | Viết Unit Tests & PostgreSQL Integration Tests cho `PB-02..PB-07`, chuẩn hóa `PostgresFixture` (`AI-S01-01`) & CI xanh | Đặng Hữu Phú (`PhuHuuDang`) | Chặng 4 | 10h | 10h | **Done** | 9 file kiểm thử mới/cập nhật trong `tests/backend/` (nâng tổng lên 160 tests, CI xanh) |
| `TASK-35` | `#44` | `#63` | Kiểm thử E2E toàn bộ luồng Sprint 02 theo 6 vai trò và lập Báo cáo Kết quả Kiểm thử Sprint 02 | Đặng Hữu Phú (`PhuHuuDang`) | Chặng 5 | 6h | 6h | **Done** | `docs/testing/test-report-sprint-02.md` |
| `TASK-36` | `#45` | Chặng 6 | Cập nhật `README.md` (6 tài khoản mẫu, JWT, `TEST_POSTGRES_CONNECTION`) & lập Báo cáo Tổng kết Sprint 02 | Nguyễn Khả Như (`KN12345N`) | Chặng 6 | 5h | 5h | **Done** | `README.md`, `docs/reports/sprint-02-report.md` |
| `TASK-37` | `#46` | Chặng 6 | Chuẩn bị kịch bản demo trực tiếp & lập Biên bản Sprint 02 Review & Sprint Retrospective | Nguyễn Khả Như (`KN12345N`) | Chặng 6 | 4h | 4h | **Done** | `docs/reports/sprint-02-review-retrospective.md` |
| **Tổng** | **#23..#46** | **18 PRs** | **Toàn bộ 18 công việc của Sprint 02 (`PB-02` .. `PB-07`)** | **5 thành viên** | **6 Chặng** | **116h** | **116h** | **100% Done** | **Đầy đủ tài liệu, mã nguồn FE/BE/DB, 160 tests CI xanh** |

---

## 3. Thống kê Đóng góp & Khối lượng Công việc theo Thành viên

| STT | Họ và tên thành viên | Tài khoản GitHub | Vai trò đảm nhiệm trong Sprint 02 | Các Task phụ trách | Số lượng Task | Tổng số giờ | Tỷ trọng nỗ lực |
| :-: | :--- | :--- | :--- | :--- | :-: | :-: | :-: |
| 1 | **Trần Ngọc Long** | `LONGTRAN2700` | Lập kế hoạch Backlog, UI/UX Design Spec Sprint 02, Phát triển toàn bộ Frontend 6 màn hình mới & nâng cấp Dashboard | `TASK-20, 26, 32, 33` | 4 | **26h** | 22.41% |
| 2 | **Thạch Ý** | `ThachY-23120411` | Thiết kế Class/Sequence UML, Xây dựng toàn bộ RESTful APIs Auth, Users, Customers, Contracts & Attachments | `TASK-28, 29, 30, 31` | 4 | **26h** | 22.41% |
| 3 | **Lê Quang Linh** | `linh285` | Thiết kế CSDL mở rộng, Migration/Seed 6 tài khoản PBKDF2, Hạ tầng JWT Bearer/RBAC & Lõi Audit Log Append-Only | `TASK-23, 24, 25` | 3 | **22h** | 18.97% |
| 4 | **Đặng Hữu Phú** | `PhuHuuDang` | Thiết kế 50 Test Cases, Xây dựng bộ Unit & PostgreSQL Integration Tests (+79 tests), sửa `PostgresFixture` & Báo cáo E2E | `TASK-27, 34, 35` | 3 | **22h** | 18.97% |
| 5 | **Nguyễn Khả Như** | `KN12345N` | Phân tích Nghiệp vụ & API Contract Sprint 02, Sơ đồ Use Case UML, Cập nhật `README.md`, Báo cáo Tổng kết & Review/Retro | `TASK-21, 22, 36, 37` | 4 | **20h** | 17.24% |
| **Tổng** | **5 thành viên** | `zero-seven-team` | **Nhóm Scrum liên chức năng — phân bổ tải cân bằng** | **`TASK-20` .. `TASK-37`** | **18** | **116h** | **100%** |

---

## 4. Biểu đồ Tiến độ (Sprint Burndown) & So sánh Vận tốc (Velocity)

### 4.1. Tiến độ Giải quyết Công việc theo 6 Chặng (Wave Execution Summary)

| Chặng thực hiện | Các Task hoàn thành trong chặng | Số Task | Giờ hoàn thành | Giờ còn lại | Tỷ lệ tích lũy |
| :--- | :--- | :-: | :-: | :-: | :-: |
| **Khởi đầu Sprint 02** | — | 0 | 0h | **116h** | 0.0% |
| **Chặng 1 (Kế hoạch, Đặc tả & Use Case)** | `TASK-20` (3h), `TASK-21` (6h), `TASK-22` (5h) | 3 | 14h | **102h** | 12.1% |
| **Chặng 2 (DB, JWT/RBAC, Audit Core, UI Spec & Test Cases)** | `TASK-23` (8h), `TASK-24` (8h), `TASK-25` (6h), `TASK-26` (5h), `TASK-27` (6h) | 5 | 33h | **69h** | 40.5% |
| **Chặng 3 (UML Kỹ thuật & Backend APIs)** | `TASK-28` (5h), `TASK-29` (7h), `TASK-30` (6h), `TASK-31` (8h) | 4 | 26h | **43h** | 62.9% |
| **Chặng 4 (Frontend 6 màn hình & Automated Tests)** | `TASK-32` (8h), `TASK-33` (10h), `TASK-34` (10h) | 3 | 28h | **15h** | 87.1% |
| **Chặng 5 (Kiểm thử E2E & Báo cáo QA)** | `TASK-35` (6h) | 1 | 6h | **9h** | 92.2% |
| **Chặng 6 (README, Báo cáo Sprint 02 & Review/Retro)** | `TASK-36` (5h), `TASK-37` (4h) | 2 | 9h | **0h** | **100.0%** |

### 4.2. So sánh Chỉ số Vận tốc & Chất lượng Kỹ thuật (Sprint 01 vs Sprint 02)

| Chỉ số đo lường | Sprint 01 (`PB-01`) | Sprint 02 (`PB-02..PB-07`) | Lũy kế đến hết Sprint 02 |
| :--- | :-: | :-: | :-: |
| **Số User Stories (PBs) hoàn thành** | 1 PB | **6 PBs** | **7 / 32 PBs** |
| **Story Points hoàn thành (Velocity)** | 8 SP | **26 SP** | **34 / 172 SP (19.8%)** |
| **Số lượng Tasks hoàn thành** | 19 / 19 (100%) | **18 / 18 (100%)** | **37 Tasks** |
| **Tổng giờ công thực hiện** | 99h | **116h** | **215h** |
| **Số kịch bản kiểm thử chi tiết (Test Cases)** | 25 | **50** | **75 Test Cases (100% Pass)** |
| **Số bài kiểm thử tự động chạy xanh trên CI** | 81 tests | **+79 tests mới** | **160 / 160 tests (100% Pass)** |
| **Tỷ lệ lỗi nghiêm trọng tồn đọng cuối Sprint** | 0 | **0** | **0** |

---

## 5. Tổng kết Các Hạng mục Kỹ thuật Đã Bàn giao

1. **Tài liệu Phân tích, Kế hoạch & Mô hình hóa (`docs/`)**:
   - Cập nhật tổng thể `docs/planning/Sprint_Plan.xlsx` (3 sheets, 32 PBs across 8 Sprints, 18 Sprint 02 tasks).
   - Tài liệu Đặc tả nghiệp vụ & API Contract: `docs/specs/sprint-02-spec.md` (`TASK-21`).
   - Mô hình UML đầy đủ: `docs/uml/use-case-sprint-02.md` (`TASK-22`) và `docs/uml/class-sequence-sprint-02.md` (`TASK-28`).
   - Đặc tả thiết kế giao diện 6 màn hình trọng tâm: `docs/design/sprint-02/UI-UX-Design-Spec-Sprint02.md` (`TASK-26`).

2. **Cơ sở dữ liệu & Backend API (`backend/`)**:
   - Migration `20261204111250_AddSprint02AuthUsersAndAuditLogs` bổ sung 2 bảng `users`, `audit_logs` (`jsonb`), mở rộng `customers.legal_representative`, `contracts.updated_by`, `ck_contracts_status` và nạp sẵn 6 tài khoản phòng ban với mật khẩu băm PBKDF2 (`TASK-23`).
   - Hạ tầng xác thực JWT Bearer (HS256) kèm kiểm tra trạng thái tài khoản tức thì trong `OnTokenValidated`, trích xuất danh tính người dùng từ `HttpContext.User` và chuẩn hóa lỗi `401`/`403` RFC 7807 `ProblemDetails` (`TASK-24`).
   - Dịch vụ `AuditLogService` bất biến (append-only) cùng bộ RESTful APIs hoàn chỉnh cho Xác thực, Quản trị Người dùng, Khách hàng, Hợp đồng (tìm kiếm/phân trang/chỉnh sửa `CTR-01`/tải & xóa tệp) và Tra cứu Nhật ký (`TASK-25, 29, 30, 31`).

3. **Giao diện Web Frontend (`frontend/`)**:
   - Triển khai đầy đủ 6 màn hình mới (`/login`, `/admin/users`, `/customers`, `/contracts`, `/contracts/:id`, `/contracts/:id/edit`, `/audit-logs`), nâng cấp Trang chủ (`/`) dùng dữ liệu thật từ API và `Sidebar`/`Header` phân quyền động cho 6 vai trò phòng ban (`TASK-32, 33`).
   - Tuân thủ 100% chuẩn UI/UX: ngôn ngữ nghiệp vụ tiếng Việt tự nhiên, tối ưu hiển thị zoom 100%, lưu tạm `sessionStorage` + hộp thoại xác nhận khi hủy trên mọi biểu mẫu.

4. **Kiểm thử Tự động, E2E & Tài liệu Hướng dẫn (`tests/`, `docs/testing/`, `README.md`)**:
   - 50 Test Cases (`TASK-27`), nâng tổng bộ test tự động lên **160 / 160 tests** chạy xanh 100% trên GitHub Actions CI PostgreSQL 16 (`TASK-34`), Báo cáo E2E (`TASK-35`) và `README.md` cập nhật toàn diện cho Sprint 02 (`TASK-36`).
