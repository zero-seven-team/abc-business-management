# ABC Business Management

> **Hệ thống Quản lý Hoạt động Kinh doanh & Hợp đồng Thương mại — Công ty ABC Logistics**  
> Ứng dụng web hỗ trợ số hóa toàn diện quy trình kinh doanh, quản lý khách hàng, vòng đời hợp đồng tự động, phân quyền 6 phòng ban, quy trình phê duyệt động 2 tầng, kiến trúc sự kiện bền vững (Outbox Pattern), thông báo bất đồng bộ và nhật ký kiểm toán tập trung.

---

## 1. Tổng quan Dự án & Tiến độ Hiện tại

Hệ thống được phát triển theo mô hình Scrum (tái hoạch định Backlog Refinement từ đầu Sprint 05 thành **7 Sprints phát triển + 1 Giai đoạn Tổng duyệt & Nghiệm thu**, bảo toàn 100% **32 Product Backlog Items / 172 Story Points** theo `QTKD_DATH.pdf`). Tính đến hết **Sprint 04** (Milestone `#1..#4` đã đóng), nhóm đã hoàn thành **16 / 32 Product Backlog Items (`PB-01` .. `PB-15`, `PB-27`, tổng 83 / 172 Story Points — 48.3%)** và đang triển khai **Sprint 05 (`29 SP`)**:

| Giai đoạn | Phạm vi nghiệp vụ trọng tâm | Các PB | Độ lớn | Trạng thái |
| :---: | :--- | :--- | :---: | :---: |
| **Sprint 01** | Khởi tạo nền tảng Clean Architecture & tạo hợp đồng Draft 2 bước tải tệp | `PB-01` | 8 SP | Hoàn thành |
| **Sprint 02** | Xác thực JWT, RBAC 6 vai trò, Khách hàng, Hợp đồng (`CTR-01`) & Audit Log append-only | `PB-02` .. `PB-07` | 26 SP | Hoàn thành |
| **Sprint 03** | Quy trình phê duyệt động 2 tầng, Gửi duyệt chống double-submit, Nhân bản `CTR-04`, Phê duyệt `APR-01..05` & chốt phạm vi AI (`PB-15`) | `PB-08` .. `PB-10`, `PB-15` | 24 SP | Hoàn thành |
| **Sprint 04** | Tiến độ phê duyệt dùng chung, Vòng đời HĐ tự động `UTC+7` (`CTR-05/06`), Outbox Pattern (`APR-07`) & Thông báo bất đồng bộ chống IDOR | `PB-11` .. `PB-14`, `PB-27` | 25 SP | Hoàn thành |
| **Sprint 05** | Bảng giá dịch vụ & chống chồng lấn (`PRC-01..06`), Sản lượng thực tế & khóa kỳ (`PAY-02`), Khách hàng 360° & Cảnh báo sắp hết hạn (`30/15/7` ngày) | `PB-16` .. `PB-20`, `PB-28` | 29 SP | Đang triển khai |
| **Sprint 06** | Phụ lục & Hủy hợp đồng (`CTR-06/07`) kết hợp Engine lập, tính cước lưu Snapshot & đối soát/duyệt Bảng thanh toán (`PAY-01..05`) | `PB-29`, `PB-30`, `PB-21`, `PB-22` | 27 SP | Kế hoạch |
| **Sprint 07** | Ký điện tử E-Sign (Outbox + Webhook HMAC idempotent), Phát hành chứng từ (`Issued`), Công nợ khách hàng, Truy vết 5 chứng từ & Trợ lý AI `ABC Ops Copilot` | `PB-24` .. `PB-26`, `PB-32`, `PB-23`, `PB-31` | 33 SP | Kế hoạch |

Chi tiết các tính năng đã hoàn thiện trên nhánh `main` (Sprint 01 – Sprint 04):

- **Sprint 01 (`PB-01` — 8 SP)**: Khởi tạo nền tảng Clean Architecture (`.NET 10` + `PostgreSQL` + `React/Vite`), tạo hợp đồng mới ở trạng thái Bản nháp (`Draft`) kèm sinh mã tự động `HD-YYYY-NNN` và quy trình lưu 2 bước tải tệp đính kèm (`.pdf`, `.docx`, `.xlsx`, tối đa `20 MB/tệp`) có phục hồi lỗi từng phần.
- **Sprint 02 (`PB-02` .. `PB-07` — 26 SP)**: Xác thực **JWT Bearer (HS256)** & băm mật khẩu **PBKDF2**, quản trị người dùng & phân quyền **RBAC 6 phòng ban**, quản lý khách hàng (chống trùng mã `409`, chặn khách hàng `Inactive` `422`), danh sách/chi tiết/chỉnh sửa hợp đồng tuân thủ `CTR-01`, và nhật ký kiểm toán **Append-Only (`audit_logs`)** lưu snapshot `jsonb`.
- **Sprint 03 (`PB-08`, `PB-09`, `PB-10`, `PB-15` — 24 SP)**:
  - `PB-08`: Danh mục **Loại hồ sơ (`document_types`)** và **Động cơ Quy trình Phê duyệt Động 2 tầng** (`workflow_definitions` / `workflow_step_definitions` tách biệt với bản chụp thực thi `workflow_instances` / `workflow_step_instances`), hỗ trợ cấu hình 1, 2, 3+ bước động mà không sửa mã nguồn.
  - `PB-09`: Gửi duyệt hợp đồng (`POST /api/contracts/{id}/submit`) tuân thủ `CTR-02/03/04`, chống gửi trùng đồng thời bằng `Idempotency-Key` + `pg_advisory_xact_lock` + partial unique indexes; hỗ trợ nhân bản hợp đồng `Rejected` sang bản nháp mới (`POST /api/contracts/{id}/clone`).
  - `PB-10`: Hộp việc **Chờ tôi duyệt (`/approvals`)** bảo vệ phân quyền ngữ cảnh `APR-01` (Manager B không duyệt thay Manager A), chống nhảy bước/duyệt lại (`APR-02`), bắt buộc lý do ≥ 5 ký tự (`APR-03`), khóa hàng `FOR UPDATE` + `Version` chống race condition.
  - `PB-15`: Đề xuất và hoàn thiện phương án kỹ thuật nội bộ cho **AI Agent (`PB-31` Sprint 07 — `ABC Ops Copilot`, Read-Only Tool Calling có kiểm soát RBAC)**, sẵn sàng xác nhận cùng giảng viên hướng dẫn.
- **Sprint 04 (`PB-11`, `PB-12`, `PB-13`, `PB-14`, `PB-27` — 25 SP)**:
  - `PB-11`: Endpoint dùng chung `GET /api/approvals/progress` và thành phần `<ApprovalProgressTimeline />` tách bạch 3 nhóm bước (*đã hoàn thành*, *đang chờ xử lý*, *chưa tới lượt*) cùng lịch sử đa vòng; mở rộng `GET /api/contracts` (1 batch query) hiển thị người đang giữ hồ sơ ngay dưới trạng thái trên `/contracts`.
  - `PB-12`: Tự động hóa vòng đời hợp đồng theo lịch Việt Nam (`UTC+7`, `IDateTimeProvider`): `Approved → Active`, `Approved → Expired`, `Active → Expired` (`CTR-05`), khóa `pg_try_advisory_xact_lock`, `AuditLog` tác nhân tường minh `SYSTEM | Tác vụ tự động`; bảo vệ xóa `DELETE /api/contracts/{id}` chỉ cho xóa bản nháp chưa trình duyệt và chặn `Active` (`422 CONTRACT_DELETE_FORBIDDEN`, `CTR-06`); bảng `document_code_sequences` đảm bảo mã hồ sơ tăng đơn điệu không tái sử dụng sau khi xóa nháp.
  - `PB-13` & `PB-14`: Áp dụng **Transactional Outbox Pattern** (`outbox_events` ghi nguyên tử cùng transaction nghiệp vụ, `OutboxProcessor` khóa hàng `FOR UPDATE SKIP LOCKED` + lease chống ghi đè, Exponential Backoff `5s..300s`, dead-letter `Failed`, trang quản trị `/admin/outbox` cho `Admin` xử lý ngay và thử gửi lại); **Dịch vụ Thông báo bất đồng bộ** xử lý đủ 7 loại sự kiện với `UNIQUE(dedup_key)` chống sinh thông báo trùng khi retry và cô lập hoàn toàn lỗi kênh gửi khỏi giao dịch phê duyệt chính (`APR-07`).
  - `PB-27`: **Chuông thông báo trên Header (`<NotificationBell />`)** tự đồng bộ số chưa đọc (giới hạn `99+`) kèm dropdown xem nhanh và trang `/notifications` cho toàn bộ 6 vai trò, lọc chưa đọc, đánh dấu đã đọc từng mục/tất cả, bảo vệ chống IDOR nghiêm ngặt (`404 NOTIFICATION_NOT_FOUND`).
  - **Gia cố Bảo mật & Trải nghiệm**: Thu hồi JWT tức thì khi đổi vai trò/mật khẩu (`401 TOKEN_REVOKED`), chặn Admin tự hạ quyền hoặc khóa Admin cuối cùng, kiểm tra magic bytes tệp đính kèm (`400 INVALID_ATTACHMENT`) & khóa `CTR-01` khi tải/xóa tệp, vá cảnh báo bảo mật NuGet (`0 Warning(s)`), và tối ưu toàn bộ 6 bảng danh sách đạt **`0.00px` tràn ngang** tại độ phân giải `1366×768`.

### Thành viên Nhóm Phát triển (`zero-seven-team`)
1. **Trần Ngọc Long** (`LONGTRAN2700`) — Thiết lập Repo/Board, Thiết kế UI/UX Figma, Phát triển Frontend React & Hệ thống Thiết kế ERP.
2. **Nguyễn Khả Như** (`KN12345N`) — Phân tích Nghiệp vụ (BA), Sơ đồ Use Case UML, Đề xuất `PB-15`, Quản lý Dự án (PM) & Tài liệu tổng hợp.
3. **Lê Quang Linh** (`linh285`) — Kiến trúc Backend Core, Thiết kế CSDL PostgreSQL, Migrations/Seed, JWT/RBAC, Audit Log Core, `WorkflowEngineService`, `OutboxProcessor`, `ContractLifecycleService`, `NotificationOutboxEventHandler` & `ProblemDetails`.
4. **Thạch Ý** (`ThachY-23120411`) — Thiết kế Class/Sequence UML, Xây dựng RESTful APIs (Auth, Users, Customers, Contracts, DocumentTypes, WorkflowDefinitions, Approvals, Progress, Lifecycle Jobs, Notifications & Outbox Admin).
5. **Đặng Hữu Phú** (`PhuHuuDang`) — Thiết kế Test Cases, Kiểm thử Tự động (Unit, Schema, Integration, Concurrency `Task.WhenAll`, Fault-Injection `APR-07`), GitHub Actions CI & Kiểm thử E2E.

---

## 2. Công nghệ Sử dụng (Tech Stack)

### Backend
- **Nền tảng**: .NET 10 (C# 13), ASP.NET Core Web API theo kiến trúc Clean Architecture (`Domain`, `Application`, `Infrastructure`, `Api`).
- **Xác thực & Bảo mật**: `Microsoft.AspNetCore.Authentication.JwtBearer 10.0.14` (HS256), `PasswordHasher<User>` (PBKDF2-HMAC-SHA512), xác thực `Status`, `Role` và `auth_stamp` trực tiếp trên DB trong `OnTokenValidated` (thu hồi phiên tức thì khi khóa, đổi vai trò hoặc đổi mật khẩu), phân quyền RBAC 6 vai trò và phân quyền ngữ cảnh `AssigneeUserId`.
- **ORM, Cơ sở dữ liệu & An toàn Đồng thời**: Entity Framework Core `10.0.14`, PostgreSQL 17 (`Npgsql`), cột `jsonb` cho `audit_logs` & `outbox_events`, khóa `pg_advisory_xact_lock` / `pg_try_advisory_xact_lock`, khóa hàng `FOR UPDATE` & `FOR UPDATE SKIP LOCKED`, `IsConcurrencyToken()` trên `Version`, `document_code_sequences` tăng đơn điệu và các partial unique indexes.
- **Xử lý Bất đồng bộ & Tác vụ Nền**: Transactional Outbox Pattern (`OutboxWorkerBackgroundService` + `IOutboxProcessor`), `ContractLifecycleBackgroundService` (múi giờ Việt Nam `Asia/Ho_Chi_Minh` qua `IDateTimeProvider`), `INotificationDeliveryChannel` tách biệt cho kiểm thử Fault-Injection `APR-07`.
- **Chuẩn hóa API & Giám sát**: RFC 7807 `ProblemDetails` / `ValidationProblemDetails` kèm `errorCode` và `traceId`, Request Logging ẩn thông tin nhạy cảm, Swagger UI hỗ trợ Bearer Token.

### Frontend
- **Nền tảng**: React `18.3`, TypeScript `5.6`, Vite `6`, React Router v6 (`AuthProvider` & `ProtectedRoute`).
- **Giao diện ERP**: Tailwind CSS v4, phối cặp font `Inter` + `JetBrains Mono` (`tabular-nums`), biểu trưng SVG `AbcBrandMark`, bộ UI components chuẩn (`Button`, `Card`, `Badge`, `Alert`, `Input`, `Select`, `Textarea`), biểu tượng `lucide-react`, đạt `0.00px` tràn ngang tại `1366×768`.
- **Biểu mẫu & Giao tiếp API**: React Hook Form + Zod schema validation, lưu tạm biểu mẫu vào `sessionStorage`, sinh `Idempotency-Key` (UUID v4), Axios interceptor tự gắn Bearer Token, giải mã lỗi RFC 7807 trên cả phản hồi `Blob` và xử lý thu hồi phiên `401`/`403`.

### Kiểm thử & CI/CD
- **244 bài kiểm thử tự động**: `72` Backend Unit Tests + `42` API RFC 7807 Error Tests + `37` Infrastructure Core/Schema/Security Tests + `75` PostgreSQL Integration, Concurrency (`Task.WhenAll`) & Fault-Injection (`APR-07`) Tests + `18` Frontend Regression Tests.
- **GitHub Actions CI** (`.github/workflows/ci.yml`): Build Release (`0 Warning(s), 0 Error(s)`), chạy 4 dự án test Backend (`--no-build`, báo cáo `.trx` tách theo project) trên container `postgres:17-alpine` và kiểm tra `tsc -b && vite build` + `npm test` cho Frontend trên mọi Pull Request.

---

## 3. Cấu trúc Thư mục

```text
.
├── backend/                                        # Mã nguồn Backend .NET 10 Web API
│   ├── AbcBusinessManagement.sln                   # Solution chính gồm 4 project nguồn + 4 project test
│   └── src/
│       ├── AbcBusinessManagement.Api/              # Controllers (Auth, Users, Customers, Contracts, AuditLogs, DocumentTypes, WorkflowDefinitions, Approvals, Notifications, OutboxAdmin, AdminJobs), GlobalExceptionHandler
│       ├── AbcBusinessManagement.Application/      # DTOs (Auth, Users, Customers, Contracts, AuditLogs, Workflows, Outbox, Notifications), Interfaces, Validators
│       ├── AbcBusinessManagement.Domain/           # Entities (13 bảng: User, Customer, Contract, ContractAttachment, AuditLog, DocumentType, WorkflowDefinition/Steps, WorkflowInstance/Steps, OutboxEvent, Notification, DocumentCodeSequence), Constants
│       └── AbcBusinessManagement.Infrastructure/   # DbContext, 13 EF Configurations, 4 Migrations, Seed Data, Services (WorkflowEngineService, OutboxService, OutboxProcessor, ContractLifecycleService, NotificationOutboxEventHandler, NotificationService, OutboxAdminService, SystemDateTimeProvider...)
├── frontend/                                       # Mã nguồn Giao diện React + TypeScript + Vite
│   ├── src/
│   │   ├── components/
│   │   │   ├── approvals/                          # ApprovalProgressTimeline, SubmitContractModal, ApprovalDecisionModal
│   │   │   ├── auth/                               # ProtectedRoute
│   │   │   ├── brand/                              # AbcBrandMark
│   │   │   ├── contracts/                          # AttachmentDropzone
│   │   │   ├── layout/                             # AppLayout, Sidebar, Header, NotificationBell
│   │   │   └── ui/                                 # Button, Card, Badge, Alert, Input, Select, Textarea
│   │   ├── context/                                # AuthContext
│   │   ├── pages/                                  # LoginPage, DashboardPage, UsersAdminPage, WorkflowsAdminPage, ApprovalsInboxPage,
│   │   │                                           # NotificationsPage, OutboxAdminPage, CustomersPage, ContractsListPage, CreateContractPage,
│   │   │                                           # ContractDetailPage, EditContractPage, AuditLogsPage
│   │   ├── services/                               # apiClient, authService, userService, customerService, contractService, auditLogService, workflowService, approvalService, notificationService, outboxAdminService
│   │   ├── types/                                  # common, auth, user, customer, contract, auditLog, workflow, notification, outbox
│   │   └── lib/                                    # contractSchema, utils (định dạng tiền tệ & múi giờ Việt Nam Asia/Ho_Chi_Minh)
│   └── tests/                                      # contractSchema.test.cjs, sprint02Helpers.test.cjs, sprint03Helpers.test.cjs, sprint04Helpers.test.cjs
├── tests/backend/
│   ├── AbcBusinessManagement.UnitTests/            # 72 Unit Tests (Contract, User, Customer, Workflow & Outbox/Notification Constants)
│   ├── AbcBusinessManagement.Api.Tests/            # 42 Error Handling & Sprint 01–04 RFC 7807 ProblemDetails Tests
│   ├── AbcBusinessManagement.Infrastructure.Tests/ # 37 Schema Constraints, Indexes, Backoff, UTC+7 DateTime, Notification Drafts & PBKDF2 Tests
│   └── AbcBusinessManagement.IntegrationTests/     # 75 PostgreSQL Integration, Concurrency, Fault-Injection APR-07, Anti-IDOR & Security Tests
├── docs/
│   ├── requirements/                               # Quy trình nghiệp vụ gốc (QTKD_DATH.pdf)
│   ├── planning/                                   # Sprint_Plan.xlsx (Product Backlog 32 PBs, Sprint 01–04 Backlogs)
│   ├── specs/                                      # Đặc tả nghiệp vụ & API Contract (Sprint 01–04) & Đề xuất AI Agent (PB-15)
│   ├── design/                                     # UI/UX Design Spec & Figma (sprint-01 .. sprint-04)
│   ├── uml/                                        # Sơ đồ Use Case, Class Diagram, Sequence Diagram & State Machine (Sprint 01–04)
│   ├── testing/                                    # Test Cases & E2E Test Execution Reports (Sprint 01–04)
│   └── reports/                                    # Sprint Completion Reports & Sprint Review/Retrospective (Sprint 01–04)
└── .github/workflows/ci.yml                        # GitHub Actions CI Pipeline (PostgreSQL 17 + .NET 10 + Node 22)
```

---

## 4. Yêu cầu Môi trường Cài đặt

- **.NET SDK**: Phiên bản `10.0` trở lên (`dotnet --version`).
- **Node.js**: Phiên bản `20.x` hoặc `22.x LTS` và npm 10+ (`node -v`, `npm -v`).
- **PostgreSQL**: Phiên bản `16` hoặc `17+` đang hoạt động (`psql --version`).
- **EF Core CLI**: Phiên bản `10.0.14` (`dotnet tool install --global dotnet-ef --version 10.0.14`).

---

## 5. Hướng dẫn Khởi chạy Hệ thống

### Bước 1: Khởi tạo Cơ sở Dữ liệu PostgreSQL & Chạy Migration

1. Tạo database cho dự án:
   ```bash
   createdb -U postgres abc_business_management
   ```
2. Kiểm tra/cập nhật cấu hình kết nối và tác vụ nền trong `backend/src/AbcBusinessManagement.Api/appsettings.Development.json`:
   ```json
   {
     "ConnectionStrings": {
       "DefaultConnection": "Host=localhost;Port=5432;Database=abc_business_management;Username=postgres;Password=postgres"
     },
     "FileStorage": {
       "UploadPath": "uploads/contracts",
       "MaxFileSizeBytes": 20971520,
       "MaxFilesPerRequest": 10,
       "MaxAttachmentsPerContract": 20
     },
     "BackgroundWorkers": {
       "EnableOutboxWorker": true,
       "OutboxPollingIntervalSeconds": 5,
       "OutboxBatchSize": 20,
       "OutboxLeaseSeconds": 60,
       "OutboxBaseRetryDelaySeconds": 5,
       "OutboxMaxRetryDelaySeconds": 300,
       "OutboxDefaultMaxRetries": 5,
       "EnableContractLifecycleWorker": true,
       "ContractLifecyclePollingIntervalMinutes": 60
     }
   }
   ```
   > **Lưu ý cho môi trường `Testing` / CI**: Cả `EnableOutboxWorker` và `EnableContractLifecycleWorker` tự động tắt (`false`) khi `ASPNETCORE_ENVIRONMENT=Testing` để các bộ test tích hợp gọi trực tiếp `IOutboxProcessor` và `IContractLifecycleService` hoàn toàn tất định (deterministic).
3. Áp dụng toàn bộ **4 EF Core Migrations** (tự động tạo đủ 13 bảng nghiệp vụ & nạp dữ liệu mẫu):
   ```bash
   cd backend/src/AbcBusinessManagement.Infrastructure
   dotnet ef database update --startup-project ../AbcBusinessManagement.Api -- --environment Development
   ```

#### Dữ liệu mẫu đã nạp sẵn (Seed Data)

**7 tài khoản phòng ban (mật khẩu lưu dạng băm PBKDF2):**

| Vai trò (`Role`) | Tên đăng nhập | Email | Mật khẩu mặc định | Mã NV & Phòng ban |
| :--- | :--- | :--- | :--- | :--- |
| `Admin` | `admin` | `admin@abclogistics.vn` | `Admin@123` | `QT-001` — Quản trị hệ thống |
| `Sales` | `an.nguyen` | `an.nguyen@abclogistics.vn` | `Sales@123` | `NV-KD-001` — Phòng Kinh doanh |
| `Operations` | `binh.tran` | `binh.tran@abclogistics.vn` | `Ops@123` | `NV-KT-001` — Phòng Khai thác |
| `Accounting` | `chi.le` | `chi.le@abclogistics.vn` | `Acc@123` | `NV-KE-001` — Phòng Kế toán |
| `Legal` | `dung.pham` | `dung.pham@abclogistics.vn` | `Legal@123` | `NV-PC-001` — Phòng Pháp chế |
| `Management` | `huy.vo` | `huy.vo@abclogistics.vn` | `Director@123` | `BGD-001` — Ban Giám đốc (Manager A) |
| `Management` | `lan.nguyen` | `lan.nguyen@abclogistics.vn` | `Director@123` | `BGD-002` — Ban Giám đốc (Manager B — kiểm chứng `APR-01`) |

**3 khách hàng mẫu (khớp chính xác Migration `20261104090035_InitialContractSchema`):**
- `KH-ABC-001`: Công ty Cổ phần Chuỗi Cung Ứng Á Châu (`Active`)
- `KH-ABC-002`: Công ty TNHH Thương mại & Xuất nhập khẩu Thái Bình Dương (`Active`)
- `KH-ABC-004`: Công ty TNHH Vận tải Minh Phát (`Inactive` — dùng kiểm chứng chặn tạo/sửa/gửi duyệt hợp đồng)

**4 loại hồ sơ & 1 quy trình phê duyệt động mặc định:**
- Loại hồ sơ: `CONTRACT` (`HD`), `ADDENDUM` (`PL`), `PRICE_LIST` (`BG`), `PAYMENT_STATEMENT` (`BTT`).
- Quy trình đang kích hoạt cho `CONTRACT` (`v1`): **Bước 1** — *Rà soát pháp chế* (`Legal`, mặc định `dung.pham`) → **Bước 2** — *Phê duyệt Ban Giám đốc* (`Management`, mặc định `huy.vo`).

---

### Bước 2: Khởi chạy Backend API

```bash
cd backend/src/AbcBusinessManagement.Api
dotnet run
```
- Địa chỉ API: **`http://localhost:5000`**
- Tài liệu Swagger UI (có nút **Authorize** dán `Bearer <accessToken>`): **`http://localhost:5000/swagger`**
- Kiểm tra sức khỏe dịch vụ: **`http://localhost:5000/api/health`**

---

### Bước 3: Khởi chạy Giao diện Frontend Web

Mở Terminal mới từ thư mục gốc dự án:
```bash
cd frontend
npm install
npm run dev
```
- Địa chỉ Web App: **`http://localhost:5173`** (tự chuyển sang `/login` nếu chưa đăng nhập).

---

## 6. Danh mục RESTful API Chính (Sprint 01 – Sprint 04)

| Nhóm API | Endpoint | Quyền truy cập (`RBAC`) | Mô tả chính |
| :--- | :--- | :--- | :--- |
| **Hệ thống** | `GET /api/health` | Công khai | Kiểm tra tình trạng dịch vụ Backend |
| **Xác thực** | `POST /api/auth/login`, `GET /api/auth/me` | Công khai / 6 vai trò | Đăng nhập cấp JWT Bearer; lấy hồ sơ hiện tại & kiểm tra `Status`/`Role`/`auth_stamp` |
| **Người dùng** | `GET/POST/PUT /api/users`, `PATCH /api/users/{id}/status` | Chỉ `Admin` | Quản trị tài khoản 6 phòng ban, thu hồi phiên tức thì khi khóa/đổi vai trò/đổi mật khẩu, bảo vệ Admin cuối cùng |
| **Khách hàng** | `GET /api/customers`, `POST/PUT/PATCH /api/customers/**` | 6 vai trò (đọc) / `Sales`, `Admin` (ghi) | Danh mục khách hàng, chặn trùng mã (`409`), tạm ngưng/kích hoạt lại |
| **Hợp đồng** | `GET/POST/PUT/DELETE /api/contracts/**`, `.../attachments/**` | 6 vai trò (đọc) / `Sales`, `Admin` (ghi) | Tạo nháp (mã tăng đơn điệu `document_code_sequences`), enrich người giữ hồ sơ, sửa `CTR-01`, xóa bản nháp `CTR-06` (`422` cho `Active`), tệp kiểm magic bytes |
| **Gửi duyệt & Nhân bản** | `POST /api/contracts/{id}/submit`, `POST /api/contracts/{id}/clone` | `Sales`, `Admin` | Gửi duyệt kèm `Idempotency-Key` (`201`/`200`, `CTR-02..04`) và enqueue Outbox; nhân bản bản `Rejected` thành `Draft` mới |
| **Loại hồ sơ** | `GET /api/document-types`, `POST/PUT /api/document-types/**` | 6 vai trò (đọc) / `Admin` (ghi) | Cấu hình danh mục loại hồ sơ (`CONTRACT`, `ADDENDUM`, `PRICE_LIST`, `PAYMENT_STATEMENT`) |
| **Quy trình Động** | `GET /api/workflow-definitions/**`, `POST/PUT/PATCH .../activate` | 6 vai trò (đọc & `/assignees`) / `Admin` (ghi) | Cấu hình động các bước phê duyệt, kích hoạt phiên bản áp dụng, chặn ghi đè quy trình đang dùng (`422`) |
| **Phê duyệt & Tiến độ** | `GET /api/approvals/pending`, `/instances/{id}`, `/by-document`, `/progress` | Đã đăng nhập (6 vai trò) | Hộp việc chờ duyệt cá nhân, lịch sử đa vòng và API tiến độ dùng chung đa chứng từ (`PB-11`) |
| **Quyết định Duyệt** | `POST /api/approvals/instances/{id}/steps/{stepId}/approve`, `.../reject`, `.../request-revision` | Đúng `AssigneeUserId` (`APR-01`) | Phê duyệt chuyển bước/hoàn tất (`APR-05`), từ chối/yêu cầu sửa (`APR-03`), khóa `FOR UPDATE` + `Version` & ghi nguyên tử `outbox_events` |
| **Thông báo Cá nhân** | `GET /api/notifications`, `/unread-count`, `PATCH /{id}/read`, `PATCH /read-all` | Đã đăng nhập (cá nhân) | Danh sách thông báo cá nhân, đếm chưa đọc, đánh dấu đọc 1/tất cả, chống IDOR (`404 NOTIFICATION_NOT_FOUND`) |
| **Giám sát Outbox** | `GET /api/admin/outbox-events`, `POST /{id}/retry`, `POST /process-now` | Chỉ `Admin` | Giám sát hàng đợi sự kiện (`summary` 4 trạng thái), thử gửi lại sự kiện lỗi (`RETRY_OUTBOX`) và xử lý lô ngay lập tức |
| **Tác vụ Vòng đời** | `POST /api/admin/jobs/contract-lifecycle/run` | Chỉ `Admin` | Kích hoạt thủ công đối soát hiệu lực hợp đồng theo ngày Việt Nam `UTC+7` (`Approved → Active/Expired`, `Active → Expired`) |
| **Nhật ký** | `GET /api/audit-logs` | `Management`, `Admin` | Tra cứu nhật ký append-only theo đối tượng, hành động, từ khóa và khoảng ngày Việt Nam `UTC+7` |

---

## 7. Hướng dẫn Chạy Toàn bộ Bộ Kiểm thử Tự động (244 Tests) & Kiểm chứng `APR-07` / `CTR-05` / `CTR-06`

### 1. Chạy Unit Tests & API RFC 7807 Tests (không cần PostgreSQL)
```bash
dotnet test tests/backend/AbcBusinessManagement.UnitTests/AbcBusinessManagement.UnitTests.csproj
dotnet test tests/backend/AbcBusinessManagement.Api.Tests/AbcBusinessManagement.Api.Tests.csproj
```

### 2. Chạy Infrastructure Tests & Integration Tests trên PostgreSQL thật
Cả hai bộ kiểm thử tự ưu tiên biến môi trường `TEST_POSTGRES_CONNECTION` (tạo DB tạm, chạy đủ 4 Migrations và tự xóa sau khi kết thúc; nếu không đặt biến sẽ tự khởi chạy `postgres:17-alpine` bằng Testcontainers qua Docker):

```powershell
# Windows PowerShell (thay Password theo PostgreSQL cục bộ):
$env:TEST_POSTGRES_CONNECTION="Host=localhost;Port=5432;Database=postgres;Username=postgres;Password=postgres"
dotnet test tests/backend/AbcBusinessManagement.Infrastructure.Tests/AbcBusinessManagement.Infrastructure.Tests.csproj
dotnet test tests/backend/AbcBusinessManagement.IntegrationTests/AbcBusinessManagement.IntegrationTests.csproj
```

```bash
# Linux / macOS:
export TEST_POSTGRES_CONNECTION="Host=localhost;Port=5432;Database=postgres;Username=postgres;Password=postgres"
dotnet test tests/backend/AbcBusinessManagement.Infrastructure.Tests/AbcBusinessManagement.Infrastructure.Tests.csproj
dotnet test tests/backend/AbcBusinessManagement.IntegrationTests/AbcBusinessManagement.IntegrationTests.csproj
```

> **Kiểm chứng nhanh các quy tắc trọng tâm Sprint 04**:
> - **Fault-Injection `APR-07` + `SKIP LOCKED` + `dedup_key`**: `dotnet test tests/backend/AbcBusinessManagement.IntegrationTests --filter "FullyQualifiedName~Pb13AndPb14_FaultInjectionApr07"`
> - **Vòng đời `CTR-05` (`UTC+7`) & Bảo vệ xóa `CTR-06` + Sequence chống tái sử dụng mã**: `dotnet test tests/backend/AbcBusinessManagement.IntegrationTests --filter "FullyQualifiedName~Pb12_"`
> - **Chống IDOR Thông báo cá nhân `PB-27`**: `dotnet test tests/backend/AbcBusinessManagement.IntegrationTests --filter "FullyQualifiedName~Pb27_PersonalNotificationsApi"`

### 3. Chạy Kiểm thử & Kiểm tra Build Frontend (18 Tests)
```bash
cd frontend
npm run lint
npm run build
npm test
```

---

## 8. Luồng Trải nghiệm Chính trên Giao diện Web (`1366×768`)

1. **Đăng nhập (`/login`)**: Đăng nhập bằng 1 trong 7 tài khoản phòng ban; tự thông báo khi phiên hết hạn hoặc bị thu hồi quyền.
2. **Tổng quan công việc (`/`)**: Dải 4 thẻ KPI bấm lọc trực tiếp theo vai trò, bảng hợp đồng gần đây và cột nhắc việc/hợp đồng sắp hết hạn tính theo lịch Việt Nam `UTC+7`.
3. **Khách hàng & Đối tác (`/customers`)**: Quản lý hồ sơ đối tác (tách bạch *Người đại diện pháp luật* và *Người liên hệ*), điều hướng trực tiếp sang danh sách hợp đồng hoặc tạo hợp đồng mới theo khách hàng.
4. **Quản lý Hợp đồng (`/contracts`, `/contracts/new`, `/contracts/:id`, `/contracts/:id/edit`)**: Tạo nháp kèm tải tệp đính kèm, xóa bản nháp chưa trình duyệt (`CTR-06`), gửi duyệt (`Idempotency-Key`), theo dõi người đang giữ hồ sơ ngay trên danh sách và xem `<ApprovalProgressTimeline />` đa vòng trên chi tiết hồ sơ.
5. **Chờ tôi duyệt (`/approvals`)**: Hộp thư tập trung các hồ sơ đang giao đích danh cho người đăng nhập (`APR-01..05`).
6. **Chuông & Hộp Thông báo (`/notifications`)**: Chuông `<NotificationBell />` trên Header (tối đa `99+`, dropdown 5 mục gần nhất) đồng bộ với trang `/notifications` (lọc *Tất cả* / *Chưa đọc*, bấm mở hồ sơ tự đánh dấu đã đọc, *Đánh dấu tất cả đã đọc*).
7. **Nhật ký hệ thống (`/audit-logs` — `Management`/`Admin`)**: Tra cứu chỉ đọc theo đối tượng, hành động, khoảng ngày Việt Nam; mở chi tiết dạng **bảng so sánh tiếng Việt Trước/Sau thay đổi** kèm chế độ mở rộng dữ liệu kỹ thuật JSON.
8. **Quản trị Hệ thống (`/admin/users`, `/admin/workflows`, `/admin/outbox` — chỉ `Admin`)**: Quản lý tài khoản 6 phòng ban, cấu hình quy trình duyệt động và giám sát hàng đợi sự kiện / thử gửi lại sự kiện lỗi / chạy cập nhật hiệu lực hợp đồng.
