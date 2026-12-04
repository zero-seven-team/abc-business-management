# Báo cáo Kết quả Kiểm thử Hệ thống & Nghiệm thu End-to-End (Test Execution Report)
## Hạng mục: Sprint 02 — `PB-02`, `PB-03`, `PB-04`, `PB-05`, `PB-06`, `PB-07`

| Thuộc tính | Nội dung chi tiết |
| :--- | :--- |
| **Phạm vi Product Backlog** | `PB-02` (JWT Auth — 5 SP), `PB-03` (Users & RBAC — 5 SP), `PB-04` (Khách hàng — 5 SP), `PB-05` (Danh sách & Chi tiết HĐ — 3 SP), `PB-06` (Chỉnh sửa HĐ `CTR-01` — 3 SP), `PB-07` (Audit Log Append-Only — 5 SP) — Tổng **26 Story Points** |
| **Thuộc Sprint** | `Sprint 02` (Milestone `#2`) |
| **Mã công việc (Task)** | `TASK-35` — Kiểm thử End-to-End (E2E) toàn bộ luồng Sprint 02 và lập Báo cáo kết quả kiểm thử |
| **Liên kết GitHub Issues** | Issues `#23..#28` (`PB-02..PB-07`), `#36` (`TASK-27`), `#43` (`TASK-34`), `#44` (`TASK-35`) |
| **Người thực hiện** | Đặng Hữu Phú (`PhuHuuDang`) — Đảm bảo Chất lượng & Kiểm thử (QA/QC) |
| **Tài liệu đối chiếu** | `docs/specs/sprint-02-spec.md`, `docs/design/sprint-02/UI-UX-Design-Spec-Sprint02.md`, `docs/testing/test-cases-sprint-02.md` |
| **Kết luận nghiệm thu QA** | **ĐẠT (PASSED — Sẵn sàng nghiệm thu Sprint 02 Review)** |

---

## 1. Mục tiêu & Phạm vi Kiểm thử Sprint 02

Báo cáo này tổng hợp kết quả kiểm thử đa tầng và kiểm thử End-to-End (E2E) cho toàn bộ **6 Product Backlog Items (26 SP)** của **Sprint 02** kết hợp kiểm thử hồi quy (Regression Testing) trên nền tảng `PB-01` của Sprint 01:

1. **Kiểm thử Đơn vị (Backend Unit Tests & Frontend Helpers Tests)**:
   - Kiểm tra độc lập các lớp validation `UserValidator`, `CustomerValidator`, `CreateContractValidator` (cả tạo mới và cập nhật `UpdateContractRequest`), quy tắc trạng thái cho phép chỉnh sửa `ContractStatusConstants.IsEditable` (`CTR-01`), dịch vụ băm mật khẩu `PasswordHashService` (PBKDF2) và bộ kiểm thử hồi quy Frontend (`contractSchema.test.cjs`, `sprint02Helpers.test.cjs`).
2. **Kiểm thử Xử lý Lỗi Chuẩn hóa & Ràng buộc CSDL (API Error Handling & Infrastructure Schema Tests)**:
   - Xác minh toàn bộ mã lỗi Sprint 02 (`INVALID_CREDENTIALS`, `UNAUTHORIZED`, `TOKEN_EXPIRED`, `ACCOUNT_LOCKED`, `FORBIDDEN`, `USER_NOT_FOUND`, `USER_CONFLICT`, `CUSTOMER_CODE_EXISTS`, `CUSTOMER_INACTIVE`, `CONTRACT_EDIT_FORBIDDEN`, `SELF_LOCK_FORBIDDEN`, `ATTACHMENT_NOT_FOUND`) tuân thủ chuẩn RFC 7807 `ProblemDetails`.
   - Xác minh Migration `20261204111250_AddSprint02AuthUsersAndAuditLogs`, dữ liệu khởi tạo 6 tài khoản phòng ban và 3 khách hàng mẫu, cùng việc chuẩn hóa `PostgresFixture` hỗ trợ biến môi trường `TEST_POSTGRES_CONNECTION` (hoàn tất hạng mục cải tiến `AI-S01-01` từ Sprint 01 Retrospective).
3. **Kiểm thử Tích hợp API trên PostgreSQL thật (`AbcBusinessManagement.IntegrationTests`)**:
   - Kiểm thử đầy đủ các luồng API từ đầu đến cuối qua `WebApplicationFactory<Program>` kết hợp PostgreSQL thật (`ApiDatabaseFixture`): xác thực JWT, ma trận phân quyền RBAC 6 vai trò, quản trị người dùng & thu hồi phiên ngay khi khóa tài khoản, vòng đời khách hàng, tìm kiếm/lọc/phân trang hợp đồng, tải xuống/xóa tệp đính kèm, ma trận 9 trạng thái `CTR-01` và kiểm chứng bất biến `append-only` cho bảng `audit_logs`.
4. **Kiểm thử End-to-End (E2E) Giao diện React + API + PostgreSQL (`TASK-35`)**:
   - Đối chiếu toàn bộ **50 kịch bản kiểm thử (`TC-PB02-01` đến `TC-PB07-06`)** trong `docs/testing/test-cases-sprint-02.md` trên đầy đủ 6 màn hình mới của Sprint 02 (`/login`, `/admin/users`, `/customers`, `/contracts`, `/contracts/:id`, `/contracts/:id/edit`, `/audit-logs`) và Trang chủ (`/`) kết nối dữ liệu thật.

---

## 2. Môi trường Kiểm thử & Bộ Tài khoản Kiểm chứng

### 2.1. Thông số Môi trường Kiểm thử

| Thành phần | Phiên bản / Cấu hình sử dụng | Ghi chú |
| :--- | :--- | :--- |
| **Hệ điều hành** | Windows 11 64-bit (Local) & Ubuntu Latest (GitHub Actions CI) | Chạy đồng bộ trên máy phát triển và pipeline `.github/workflows/ci.yml` |
| **Backend Runtime** | .NET SDK `10.0.x` (ASP.NET Core Web API, EF Core `10.0.14`, JwtBearer `10.0.14`) | Kiến trúc 4 tầng: `Domain`, `Application`, `Infrastructure`, `Api` |
| **Cơ sở dữ liệu** | PostgreSQL `16-alpine` (CI) / PostgreSQL `16–17` (Local) | Áp dụng 2 Migration: `InitContractDraftSchema` & `AddSprint02AuthUsersAndAuditLogs` |
| **Frontend Runtime** | Node.js `22.x`, React `18`, TypeScript `5.6`, Vite `6`, Tailwind CSS `v4` | Chạy tại `http://localhost:5173`, kết nối API `http://localhost:5000/api` |
| **Công cụ Kiểm thử** | `xUnit 2.9.3`, `Microsoft.AspNetCore.Mvc.Testing`, `Testcontainers.PostgreSql`, `node --test` | Tự động hóa trong `tests/backend/*` và `frontend/tests/*` |

### 2.2. Danh sách 6 Tài khoản Phòng ban Dùng để Kiểm chứng E2E & Ma trận RBAC

| Vai trò (`Role`) | Tài khoản (`username`) | Email | Mã NV | Phòng ban hiển thị | Phạm vi quyền kiểm chứng |
| :--- | :--- | :--- | :---: | :--- | :--- |
| `Admin` | `admin` | `admin@abclogistics.vn` | `QT-001` | Quản trị hệ thống (`QT`) | Toàn quyền: Người dùng, Khách hàng, Hợp đồng, Nhật ký hệ thống |
| `Sales` | `an.nguyen` | `an.nguyen@abclogistics.vn` | `NV-KD-001` | Phòng Kinh doanh (`KD`) | Tạo/Sửa/Tạm ngưng Khách hàng; Tạo/Sửa/Xóa tệp Hợp đồng (`Draft`/`RevisionRequested`); bị chặn `/users` và `/audit-logs` (`403`) |
| `Operations` | `binh.tran` | `binh.tran@abclogistics.vn` | `NV-KT-001` | Phòng Khai thác (`KT`) | Chỉ xem Hợp đồng, Khách hàng và tải tệp đính kèm; bị chặn thao tác ghi (`403`) |
| `Accounting` | `chi.le` | `chi.le@abclogistics.vn` | `NV-KE-001` | Phòng Kế toán (`KE`) | Chỉ xem Hợp đồng, Khách hàng và tải tệp đính kèm; bị chặn thao tác ghi (`403`) |
| `Legal` | `dung.pham` | `dung.pham@abclogistics.vn` | `NV-PC-001` | Phòng Pháp chế (`PC`) | Chỉ xem Hợp đồng, Khách hàng và tải tệp đính kèm; bị chặn thao tác ghi (`403`) |
| `Management` | `huy.vo` | `huy.vo@abclogistics.vn` | `BGD-001` | Ban Giám đốc (`BGD`) | Xem Hợp đồng, Khách hàng và tra cứu Nhật ký hệ thống (`/audit-logs`); bị chặn `/users` và thao tác ghi (`403`) |

---

## 3. Tổng hợp Kết quả Kiểm thử Tự động (Automated Test Suites Summary)

So với **81 bài kiểm thử tự động** ở Sprint 01, Sprint 02 bổ sung thêm **79 bài kiểm thử mới**, nâng tổng số lên **160 bài kiểm thử tự động** (`154 Backend + 6 Frontend`), đảm bảo biên dịch sạch (**0 Warning, 0 Error**) và **100% Pass**:

| STT | Bộ kiểm thử (Test Suite) | Tệp kiểm thử chính | Số lượng Test | Thay đổi so với Sprint 01 | Kết quả | Trọng tâm kiểm chứng |
| :-: | :--- | :--- | :-: | :-: | :-: | :--- |
| 1 | `AbcBusinessManagement.UnitTests` | `ContractValidationTests`, `UserValidationTests`, `CustomerValidationTests`, `ContractUpdateValidationTests` | **58** | `+34` | **58 / 58 Pass** | Toàn bộ luật kiểm tra đầu vào cho User, Customer, Create/Update Contract và ma trận 9 trạng thái `CTR-01` |
| 2 | `AbcBusinessManagement.Api.Tests` | `ErrorHandlingTests` | **16** | `+3` | **16 / 16 Pass** | Ánh xạ ngoại lệ sang RFC 7807 `ProblemDetails` (`400`, `401`, `403`, `404`, `405`, `409`, `413`, `415`, `422`, `500`), ẩn stack trace và bảo mật log |
| 3 | `AbcBusinessManagement.Infrastructure.Tests` | `ContractSchemaTests`, `PasswordHashServiceTests`, `PostgresFixture` | **20** | `+5` | **20 / 20 Pass** | Migration kép, ràng buộc `UNIQUE`/`CHECK`/`FK` PostgreSQL, kiểm thử PBKDF2 hash/verify & hỗ trợ `TEST_POSTGRES_CONNECTION` (`AI-S01-01`) |
| 4 | `AbcBusinessManagement.IntegrationTests` | `ContractsApiTests` (17), `AttachmentsApiTests` (9), `AuthAndUsersApiTests` (20), `CustomersApiTests` (2), `ContractsSprint02ApiTests` (10), `AuditLogsApiTests` (2) | **60** | `+34` | **60 / 60 Pass** | Hồi quy `PB-01` qua JWT + Toàn bộ luồng API `PB-02..PB-07` trên PostgreSQL thật (đăng nhập 6 vai trò, thu hồi token khóa, tự khóa `422`, CRUD KH `409`/`422`, tìm kiếm/phân trang/tải/xóa tệp, 7 trạng thái khóa `CTR-01`, AuditLog append-only) |
| 5 | `frontend/tests/*.test.cjs` + Build | `contractSchema.test.cjs` (3), `sprint02Helpers.test.cjs` (3), `tsc -b && vite build` | **6** + Build | `+3` | **6 / 6 Pass** | Chính xác `DECIMAL(18,2)`, luật `isContractEditableStatus`, metadata 6 vai trò phòng ban, nhãn Audit Log tiếng Việt và biên dịch TypeScript/Vite sạch (`0 errors`) |
| **Tổng** | **Toàn bộ Test Suites (Sprint 01 + Sprint 02)** | **5 Test Projects / Suites** | **160** | **`+79`** | **160 / 160 (100% Pass)** | **Vượt qua toàn bộ cổng chất lượng CI (`Backend` & `Frontend`)** |

---

## 4. Kết quả Thực thi Chi tiết 50 Kịch bản Kiểm thử Sprint 02 (`TC-PB02-01` .. `TC-PB07-06`)

### 4.1. Phân hệ `PB-02` — Đăng nhập & Xác thực JWT (8/8 PASS)

| Mã TC | Tên kịch bản kiểm thử | Phương thức kiểm chứng | Kết quả thực tế ghi nhận | Trạng thái |
| :---: | :--- | :--- | :--- | :---: |
| **TC-PB02-01** | Đăng nhập bằng `username` hợp lệ (`an.nguyen`) | `AuthAndUsersApiTests.LoginAndGetMe_AllSixSeededAccounts_SucceedsWithExpectedRole` & E2E `/login` | Trả `200 OK`, cấp JWT HS256 (`tokenType: "Bearer"`), trả đủ `user` (`role: "Sales"`, `employeeCode: "NV-KD-001"`), UI điều hướng sang `/` và hiển thị đúng danh tính ở `Header`/`Sidebar`. | **PASS** |
| **TC-PB02-02** | Đăng nhập bằng `email` không phân biệt hoa thường (`ADMIN@abclogistics.vn`) | `AuthAndUsersApiTests.LoginAndGetMe_AllSixSeededAccounts_SucceedsWithExpectedRole` | Chuẩn hóa lowercase phía Server, trả `200 OK` và JWT vai trò `Admin`. | **PASS** |
| **TC-PB02-03** | Sai mật khẩu trả `401 INVALID_CREDENTIALS` | `AuthAndUsersApiTests.Login_InvalidPassword_Returns401InvalidCredentials` & E2E `/login` | Trả `401 Unauthorized` (`ProblemDetails`, `errorCode: "INVALID_CREDENTIALS"`); `LoginPage` hiển thị thông báo đỏ chung không tiết lộ trường sai. | **PASS** |
| **TC-PB02-04** | Tài khoản không tồn tại trả `401 INVALID_CREDENTIALS` | `AuthService` & E2E `/login` | Trả cùng mã lỗi `401 INVALID_CREDENTIALS` và cùng nội dung thông báo với `TC-PB02-03` để chống dò tìm tài khoản. | **PASS** |
| **TC-PB02-05** | Tài khoản bị khóa (`Locked`) không đăng nhập được | `AuthAndUsersApiTests.AdminUserManagement_CreateUpdateLockRevokesTokenAndUnlock_WorksEndToEnd` | Trả `403 Forbidden` (`errorCode: "ACCOUNT_LOCKED"`); UI hiển thị cảnh báo tài khoản đang bị khóa. | **PASS** |
| **TC-PB02-06** | Thiếu hoặc sai JWT trên API bảo vệ | `AuthAndUsersApiTests.ProtectedEndpoints_WithoutToken_Return401` (5 endpoints) | Toàn bộ `/api/auth/me`, `/api/contracts`, `/api/customers`, `/api/users`, `/api/audit-logs` trả `401 Unauthorized` chuẩn `ProblemDetails`. | **PASS** |
| **TC-PB02-07** | Token hết hạn trả `401 TOKEN_EXPIRED` & tự điều hướng `/login` | `JwtAuthenticationExtensions.OnChallenge` + `apiClient.ts` interceptor + `AuthContext` | Backend gắn `errorCode: "TOKEN_EXPIRED"`; interceptor Frontend xóa token, kích hoạt `notifyAuthRevoked('expired')` và điều hướng `/login?reason=expired` hiển thị banner vàng. | **PASS** |
| **TC-PB02-08** | Backend lấy danh tính người tạo hoàn toàn từ JWT (bỏ qua body client) | `ContractsApiTests.CreateDraft_IgnoresClientSuppliedAuditAndStatusFields` | Trường `createdBy` luôn ghi theo `ICurrentUserService.ActorDisplay` từ JWT, bỏ qua `createdBy`/`status`/`contractCode` gửi từ client. | **PASS** |

---

### 4.2. Phân hệ `PB-03` — Quản trị Người dùng & Phân quyền RBAC (11/11 PASS)

| Mã TC | Tên kịch bản kiểm thử | Phương thức kiểm chứng | Kết quả thực tế ghi nhận | Trạng thái |
| :---: | :--- | :--- | :--- | :---: |
| **TC-PB03-01** | Admin xem danh sách, lọc vai trò & trạng thái có phân trang | `AuthAndUsersApiTests` + E2E `/admin/users` | `GET /api/users` trả `PagedResult<UserResponse>` chuẩn; 3 thẻ KPI (*Tổng*, *Đang hoạt động*, *Đang bị khóa*) khớp 100% dữ liệu thực tế. | **PASS** |
| **TC-PB03-02** | Admin tạo mới người dùng hợp lệ & băm mật khẩu PBKDF2 | `AuthAndUsersApiTests` + `PasswordHashServiceTests` | Trả `201 Created`, mật khẩu băm muối ngẫu nhiên qua `PasswordHasher<User>`, người dùng mới đăng nhập ngay được. | **PASS** |
| **TC-PB03-03** | Chặn trùng `username`, `email`, `employeeCode` (`409`) | `AuthAndUsersApiTests` + `UserService` | Trả `409 Conflict` (`errorCode: "USER_CONFLICT"`), không tạo bản ghi trùng trong bảng `users`. | **PASS** |
| **TC-PB03-04** | Kiểm tra validation mật khẩu yếu & vai trò sai | `UserValidationTests` (15 unit tests) + UI Modal `/admin/users` | Trả `400 ValidationProblemDetails` chỉ rõ trường `password`/`role`; UI chặn ngay trước khi gửi nếu mật khẩu thiếu chữ hoa/thường/số hoặc `< 8` ký tự. | **PASS** |
| **TC-PB03-05** | Admin cập nhật thông tin, vai trò & đặt lại mật khẩu | `AuthAndUsersApiTests` + `UserValidationTests` | Trả `200 OK`; lần đăng nhập kế tiếp áp dụng ngay vai trò và mật khẩu mới. | **PASS** |
| **TC-PB03-06** | Khóa tài khoản thu hồi quyền JWT tức thì (`403 ACCOUNT_LOCKED`) | `AuthAndUsersApiTests` + `JwtAuthenticationExtensions.OnTokenValidated` | Token đang hoạt động của tài khoản bị khóa lập tức bị chặn với `403 ACCOUNT_LOCKED` ở ngay request kế tiếp; Frontend tự đăng xuất và chuyển `/login?reason=locked`. | **PASS** |
| **TC-PB03-07** | Mở khóa tài khoản khôi phục quyền truy cập | `AuthAndUsersApiTests` + E2E `/admin/users` | `PATCH /api/users/{id}/status` chuyển về `Active` (`200 OK`), tài khoản đăng nhập lại bình thường. | **PASS** |
| **TC-PB03-08** | Chặn Admin tự khóa chính mình (`422 SELF_LOCK_FORBIDDEN`) | `AuthAndUsersApiTests.Admin_CannotLockOwnAccount_Returns422SelfLockForbidden` + UI `/admin/users` | Backend trả `422 SELF_LOCK_FORBIDDEN`; trên UI dòng tài khoản hiện tại gắn nhãn `Bạn` và vô hiệu hóa nút *Khóa*. | **PASS** |
| **TC-PB03-09** | Chặn 5 vai trò ngoài `Admin` truy cập `/api/users` | `AuthAndUsersApiTests.UsersEndpoint_NonAdminRoles_Return403Forbidden` (5 cases) + `ProtectedRoute` | Toàn bộ 5 vai trò (`Sales`, `Operations`, `Accounting`, `Legal`, `Management`) nhận `403 Forbidden`; UI ẩn menu Quản trị và hiển thị trang *Không có quyền truy cập* nếu gõ URL trực tiếp. | **PASS** |
| **TC-PB03-10** | Chặn `Operations`, `Accounting`, `Legal`, `Management` thao tác ghi | `CustomersApiTests.NonSalesRole_CanReadCustomers_ButGets403OnWrite` + `ContractsSprint02ApiTests` | Trả `403 Forbidden` trên `POST`/`PUT`/`PATCH`/`DELETE` khách hàng & hợp đồng; UI ẩn nút *+ Tạo hợp đồng mới*, *+ Thêm khách hàng*, *Chỉnh sửa*, *Tạm ngưng*. | **PASS** |
| **TC-PB03-11** | Cho phép cả 6 vai trò xem danh sách/chi tiết hợp đồng & khách hàng | `AuthAndUsersApiTests` + `CustomersApiTests` + `ContractsSprint02ApiTests` | Cả 6 vai trò nhận `200 OK` khi gọi `GET /api/contracts`, `GET /api/customers` và tải xuống tệp đính kèm. | **PASS** |

---

### 4.3. Phân hệ `PB-04` — Quản lý Khách hàng (9/9 PASS)

| Mã TC | Tên kịch bản kiểm thử | Phương thức kiểm chứng | Kết quả thực tế ghi nhận | Trạng thái |
| :---: | :--- | :--- | :--- | :---: |
| **TC-PB04-01** | Tạo khách hàng mới đầy đủ thông tin (kèm `legalRepresentative`) | `CustomersApiTests.CustomerLifecycle_CreateDuplicateUpdateSuspendAndReactivate_WorksEndToEnd` | Trả `201 Created`, `status: "Active"`, hiển thị ngay trong bảng `/customers` và dropdown chọn khách hàng tạo hợp đồng. | **PASS** |
| **TC-PB04-02** | Chặn trùng mã `customerCode` (`409 CUSTOMER_CODE_EXISTS`) | `CustomersApiTests` + E2E `/customers` | Trả `409 Conflict` (`CUSTOMER_CODE_EXISTS`); UI hiển thị lỗi trực tiếp dưới ô `Mã khách hàng`. | **PASS** |
| **TC-PB04-03** | Kiểm tra validation thiếu trường / MST / Email / SĐT sai | `CustomerValidationTests` (7 unit tests) + UI Modal `/customers` | Chặn đầy đủ 8 trường dữ liệu khách hàng ở cả Frontend và Backend (`400 ValidationProblemDetails`). | **PASS** |
| **TC-PB04-04** | Cập nhật hồ sơ khách hàng hợp lệ | `CustomersApiTests` + E2E `/customers` | Trả `200 OK`, lưu bền vững trong bảng `customers`, cập nhật `updatedAt` UTC và ghi vết `AuditLog`. | **PASS** |
| **TC-PB04-05** | Chặn đổi `customerCode` trùng mã của khách hàng khác | `CustomerService.UpdateAsync` + `UNIQUE index` | Trả `409 Conflict` (`CUSTOMER_CODE_EXISTS`), bảo toàn tính duy nhất của mã khách hàng. | **PASS** |
| **TC-PB04-06** | Tạm ngưng khách hàng (`Inactive`) | `CustomersApiTests` + E2E `/customers` | Trả `200 OK`, chuyển sang tab *Tạm ngưng*, biến mất khỏi `GET /api/customers?activeOnly=true`. | **PASS** |
| **TC-PB04-07** | Chặn tạo/sửa hợp đồng với khách hàng đang `Inactive` (`422`) | `CustomersApiTests` + `ContractsApiTests.CreateDraft_InactiveCustomer_Returns422` | Trả `422 Unprocessable Entity` (`CUSTOMER_INACTIVE`), không lưu hợp đồng. | **PASS** |
| **TC-PB04-08** | Kích hoạt lại khách hàng (`Active`) | `CustomersApiTests` + E2E `/customers` | Trả `200 OK`, khách hàng trở lại danh sách `activeOnly=true` và sử dụng được khi lập hợp đồng. | **PASS** |
| **TC-PB04-09** | Tìm kiếm & lọc khách hàng theo từ khóa, trạng thái | `CustomersController.GetCustomers` + E2E `/customers` | Lọc chính xác theo mã KH, tên công ty, MST, người đại diện và tab trạng thái *Tất cả / Đang hoạt động / Tạm ngưng*. | **PASS** |

---

### 4.4. Phân hệ `PB-05` — Danh sách, Tìm kiếm, Phân trang & Chi tiết Hợp đồng (8/8 PASS)

| Mã TC | Tên kịch bản kiểm thử | Phương thức kiểm chứng | Kết quả thực tế ghi nhận | Trạng thái |
| :---: | :--- | :--- | :--- | :---: |
| **TC-PB05-01** | Phân trang chuẩn (`page`, `pageSize`, `totalItems`, `totalPages`) | `ContractsSprint02ApiTests.GetContracts_SearchFilterAndPagination_ReturnsExpectedPage` | Trả đúng số dòng mỗi trang, không lặp bản ghi giữa các trang, hiển thị chính xác *"Hiển thị X–Y trong tổng số Z hợp đồng"* trên `/contracts`. | **PASS** |
| **TC-PB05-02** | Tìm kiếm chính xác theo mã hợp đồng | `ContractsSprint02ApiTests` + Header Quick Search `/contracts?search=...` | Trả chính xác hồ sơ khớp `contractCode`; gõ từ khóa ở ô tìm kiếm trên `Header` nhấn Enter tự điều hướng và lọc đúng trên `/contracts`. | **PASS** |
| **TC-PB05-03** | Tìm kiếm theo tên hợp đồng / tên khách hàng không phân biệt hoa thường | `ContractsSprint02ApiTests` (`EF.Functions.ILike`) | Khớp chính xác chuỗi không phân biệt hoa thường trên tên hợp đồng, mã hợp đồng và tên doanh nghiệp. | **PASS** |
| **TC-PB05-04** | Lọc kết hợp theo `customerId` và `status` | `ContractsSprint02ApiTests` + E2E `/contracts` | Mọi bản ghi trả về thỏa đồng thời cả khách hàng và trạng thái đã chọn. | **PASS** |
| **TC-PB05-05** | Trạng thái rỗng khi không có bản ghi khớp | `ContractsSprint02ApiTests` + E2E `/contracts` | API trả `items = []`, `totalItems = 0`; UI hiển thị thông báo rõ ràng kèm nút *Xóa bộ lọc*. | **PASS** |
| **TC-PB05-06** | Boundary tham số phân trang (`page <= 0`, `pageSize > 100`) | `ContractService.GetContractsAsync` | Backend tự chuẩn hóa an toàn (`page >= 1`, `1 <= pageSize <= 100`), không phát sinh lỗi `500`. | **PASS** |
| **TC-PB05-07** | Xem chi tiết hợp đồng đầy đủ metadata & danh sách tệp | `ContractsApiTests.GetById_ReturnsSavedDraftWithoutAttachments` + E2E `/contracts/:id` | Hiển thị đủ thông tin thương mại, thông tin pháp lý khách hàng (`MST`, `Người đại diện`), điều khoản, lịch sử người tạo/cập nhật và danh sách tệp đính kèm. | **PASS** |
| **TC-PB05-08** | Tải xuống tệp đính kèm thật kèm xác thực Bearer Token | `ContractsSprint02ApiTests.Attachments_DownloadAndDelete_WorksAndRespectsCtr01` + `downloadContractAttachment` | Trả `200 OK` đúng từng byte nội dung tệp gốc và đúng `Content-Type`; trình duyệt tải về đúng tên tệp gốc qua Blob URL. | **PASS** |

---

### 4.5. Phân hệ `PB-06` — Chỉnh sửa Hợp đồng theo Quy tắc `CTR-01` (8/8 PASS)

| Mã TC | Tên kịch bản kiểm thử | Phương thức kiểm chứng | Kết quả thực tế ghi nhận | Trạng thái |
| :---: | :--- | :--- | :--- | :---: |
| **TC-PB06-01** | Chỉnh sửa thành công hợp đồng ở trạng thái `Draft` | `ContractsSprint02ApiTests.UpdateContract_DraftAndRevisionRequested_SucceedsAndUpdatesAuditFields` | Trả `200 OK`, cập nhật dữ liệu mới, giữ nguyên `contractCode`/`status`/`createdBy`, ghi đúng `updatedBy` từ JWT và `updatedAt` UTC. | **PASS** |
| **TC-PB06-02** | Chỉnh sửa thành công hợp đồng ở trạng thái `RevisionRequested` | `ContractsSprint02ApiTests.UpdateContract_DraftAndRevisionRequested_SucceedsAndUpdatesAuditFields` | Trả `200 OK`, cho phép hoàn thiện hồ sơ sau yêu cầu chỉnh sửa và giữ nguyên trạng thái `RevisionRequested`. | **PASS** |
| **TC-PB06-03** | Chặn chỉnh sửa ở `Submitted`, `UnderReview`, `Approved`, `Active`, `Expired`, `Cancelled` | `ContractsSprint02ApiTests.UpdateContract_NonEditableStatus_Returns422ContractEditForbidden` (7 cases) + `ContractUpdateValidationTests` | Toàn bộ 6 trạng thái trả **`422 CONTRACT_EDIT_FORBIDDEN`**; UI ẩn nút sửa trên danh sách và hiển thị thông báo khóa rõ ràng nếu truy cập trực tiếp URL `/contracts/:id/edit`. | **PASS** |
| **TC-PB06-04** | Chặn chỉnh sửa trực tiếp hợp đồng đã bị `Rejected` | `ContractsSprint02ApiTests` (`InlineData(Rejected)`) | Trả **`422 CONTRACT_EDIT_FORBIDDEN`**, bảo vệ dữ liệu hồ sơ đã từ chối. | **PASS** |
| **TC-PB06-05** | Chặn tải thêm hoặc xóa tệp ngoài trạng thái cho phép | `ContractAttachmentService` + `ContractStatusConstants.IsEditable` | Trả **`422 CONTRACT_EDIT_FORBIDDEN`** khi hợp đồng không ở `Draft` hoặc `RevisionRequested`. | **PASS** |
| **TC-PB06-06** | Xóa tệp đính kèm hợp lệ trên hợp đồng `Draft` | `ContractsSprint02ApiTests.Attachments_DownloadAndDelete_WorksAndRespectsCtr01` + E2E `/contracts/:id/edit` | Trả `204 No Content`, xóa bản ghi khỏi DB và tệp vật lý, yêu cầu tải xuống sau đó trả `404 ATTACHMENT_NOT_FOUND`. | **PASS** |
| **TC-PB06-07** | Validation khi sửa (ngày sai, giá trị `<= 0` hoặc `> 2` chữ số thập phân) | `ContractUpdateValidationTests.ValidateUpdate_InvalidDatesAndValue_IsRejected` + Zod schema | Trả `400 ValidationProblemDetails`, dữ liệu hợp đồng gốc trong DB giữ nguyên không bị ghi đè. | **PASS** |
| **TC-PB06-08** | Lưu tạm form chỉnh sửa trên `sessionStorage` & Modal xác nhận `Hủy` | E2E `EditContractPage.tsx` (`abc_edit_contract_draft_<id>`) | Dữ liệu đang sửa được tự động lưu tạm vào `sessionStorage`, khôi phục khi quay lại, kích hoạt `beforeunload` và hiện Modal xác nhận khi nhấn *Hủy*. | **PASS** |

---

### 4.6. Phân hệ `PB-07` — Nhật ký & Truy vết Thao tác `audit_logs` (6/6 PASS)

| Mã TC | Tên kịch bản kiểm thử | Phương thức kiểm chứng | Kết quả thực tế ghi nhận | Trạng thái |
| :---: | :--- | :--- | :--- | :---: |
| **TC-PB07-01** | Tự động ghi `AuditLog` khi tạo hợp đồng mới | `AuditLogsApiTests.ContractCreateAndUpdate_AppendsDistinctAuditLogsWithSnapshots` | Sinh bản ghi `entityType = "Contract"`, `action = "CREATE"`, `newStatus = "Draft"`, đúng `actorName`/`actorRole` và `newValuesJson`. | **PASS** |
| **TC-PB07-02** | Tự động ghi `AuditLog` trước/sau khi chỉnh sửa hợp đồng | `AuditLogsApiTests.ContractCreateAndUpdate_AppendsDistinctAuditLogsWithSnapshots` | Thêm bản ghi `action = "UPDATE"` chứa đủ `oldValuesJson`, `newValuesJson` và `note`, không sửa bản ghi `CREATE` trước đó. | **PASS** |
| **TC-PB07-03** | Snapshot `audit_logs` độc lập hoàn toàn với dữ liệu hiển thị hiện tại | `AuditLogService` (`jsonb` snapshot) + E2E Modal xem chi tiết `/audit-logs` | Mỗi lần sửa lưu nguyên vẹn cặp JSON trước/sau độc lập, hiển thị rõ ràng trong Modal so sánh 2 cột trên `/audit-logs`. | **PASS** |
| **TC-PB07-04** | Tự động ghi `AuditLog` cho tải/xóa tệp, khách hàng, người dùng & đăng nhập | `ContractAttachmentService`, `CustomerService`, `UserService`, `AuthService` | Mọi hành động `CREATE`, `UPDATE`, `UPLOAD_ATTACHMENT`, `DELETE_ATTACHMENT`, `STATUS_CHANGE`, `LOGIN` đều được lưu vết đồng bộ trong cùng transaction `SaveChangesAsync`. | **PASS** |
| **TC-PB07-05** | Kiểm chứng phân quyền tra cứu `GET /api/audit-logs` | `AuditLogsApiTests.AuditLogs_EnforcesRoleAccessAndAppendOnlyEndpoints` + `ProtectedRoute` | `Management` (`huy.vo`) và `Admin` (`admin`) nhận `200 OK`; 4 vai trò còn lại bị chặn `403 Forbidden` ở cả API và giao diện. | **PASS** |
| **TC-PB07-06** | Đảm bảo tính chất bất biến Append-Only | `AuditLogsApiTests.AuditLogs_EnforcesRoleAccessAndAppendOnlyEndpoints` + UI `/audit-logs` | `PUT` và `DELETE` tới `/api/audit-logs/{id}` bị từ chối (`404`/`405`); giao diện `/audit-logs` hoàn toàn chỉ đọc, không tồn tại nút sửa/xóa. | **PASS** |

---

## 5. Tổng hợp Kết quả Kiểm thử Hồi quy Sprint 01 & Cải tiến Chất lượng

- **Kiểm thử hồi quy `PB-01` (Sprint 01)**: Toàn bộ 17 test trong `ContractsApiTests`, 9 test trong `AttachmentsApiTests` (bao gồm kiểm thử đồng thời 5 vòng `Task.WhenAll`, biên `20 MB`, lô tệp hỗn hợp và phục hồi lỗi bước 2), 16 test ràng buộc DB `ContractSchemaTests` và 3 test số thập phân lớn `contractSchema.test.cjs` đều **100% PASS** sau khi tích hợp xác thực JWT.
- **Hoàn thành các Action Items từ Sprint 01 Retrospective**:
  - `AI-S01-01`: `PostgresFixture.cs` trong `Infrastructure.Tests` đã đọc biến môi trường `TEST_POSTGRES_CONNECTION` đồng bộ với `ApiDatabaseFixture.cs` và `.github/workflows/ci.yml`, loại bỏ phụ thuộc bắt buộc Docker khi chạy trên môi trường đã cài sẵn PostgreSQL.
  - `AI-S01-02`: Thiết kế trước toàn bộ 50 kịch bản kiểm thử ở Chặng 2 (`TASK-27`) giúp khớp 100% mã lỗi và hành vi API ở Chặng 3–4.
  - `AI-S01-03`: Tái sử dụng triệt để `ProblemDetails`, `AttachmentDropzone`, `ApiDatabaseFixture` và bộ UI components giúp giảm lỗi phát sinh trên toàn bộ 6 màn hình mới.
- **Rà soát chuẩn UI/UX & Bảo mật Frontend**:
  - Toàn bộ giao diện sử dụng 100% ngôn ngữ nghiệp vụ tiếng Việt tự nhiên, không để lộ thuật ngữ quản lý dự án hay mã kỹ thuật ra người dùng cuối.
  - Trang chủ (`/`) đã chuyển hoàn toàn sang dữ liệu thật từ `GET /api/contracts`, bảo đảm số liệu KPI khớp 100% với bảng chi tiết và danh sách việc cần xử lý.

---

## 6. Kết luận Nghiệm thu QA Sprint 02

- **Tỷ lệ hoàn thành kiểm thử**: **50 / 50 kịch bản Sprint 02 PASS (100%)** và **160 / 160 bài kiểm thử tự động PASS (100%)**.
- **Lỗi tồn đọng mức Blocker / Critical / Major**: **0**.
- Toàn bộ 6 hạng mục `PB-02`, `PB-03`, `PB-04`, `PB-05`, `PB-06`, `PB-07` (**26 Story Points**) đáp ứng đầy đủ các tiêu chí trong *Definition of Done (DoD)* và sẵn sàng bàn giao phục vụ buổi **Sprint 02 Review**.
