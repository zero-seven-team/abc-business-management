# ABC Business Management

> **Hệ thống Quản lý Hoạt động Kinh doanh & Hợp đồng Thương mại — Công ty ABC Logistics**  
> Ứng dụng web hỗ trợ số hóa toàn diện quy trình kinh doanh, quản lý khách hàng, vòng đời hợp đồng, phân quyền 6 phòng ban, quy trình phê duyệt động 2 tầng và nhật ký kiểm toán tập trung.

---

## 1. Tổng quan Dự án & Tiến độ Hiện tại

Hệ thống được phát triển theo mô hình Scrum gồm 8 Sprints. Tính đến hết **Sprint 03**, nhóm đã hoàn thành **11 Product Backlog Items (`PB-01` .. `PB-10`, `PB-15`, tổng 58 / 172 Story Points — 33.7%)**:

- **Sprint 01 (`PB-01` — 8 SP)**: Khởi tạo nền tảng Clean Architecture (.NET 10 + PostgreSQL + React/Vite), tạo hợp đồng mới ở trạng thái Bản nháp (`Draft`) kèm sinh mã tự động `HD-YYYY-NNN` (chống trùng đồng thời) và quy trình lưu 2 bước tải tệp đính kèm (`.pdf`, `.docx`, `.xlsx`, tối đa `20 MB/tệp`) có phục hồi lỗi từng phần.
- **Sprint 02 (`PB-02` .. `PB-07` — 26 SP)**: Xác thực **JWT Bearer (HS256)** & băm mật khẩu **PBKDF2**, quản trị người dùng & phân quyền **RBAC 6 phòng ban**, quản lý khách hàng (chống trùng mã `409`, chặn khách hàng `Inactive` `422`), danh sách/chi tiết/chỉnh sửa hợp đồng tuân thủ `CTR-01`, và nhật ký kiểm toán **Append-Only (`audit_logs`)** lưu snapshot `jsonb`.
- **Sprint 03 (`PB-08`, `PB-09`, `PB-10`, `PB-15` — 24 SP)**:
  - `PB-08`: Danh mục **Loại hồ sơ (`document_types`)** và **Động cơ Quy trình Phê duyệt Động 2 tầng** (`workflow_definitions` / `workflow_step_definitions` tách biệt với bản chụp thực thi `workflow_instances` / `workflow_step_instances`), cho phép cấu hình số bước tùy biến (1, 2, 3+ bước) và người duyệt mặc định theo vai trò mà không sửa mã nguồn.
  - `PB-09`: Gửi duyệt hợp đồng (`POST /api/contracts/{id}/submit`) tuân thủ `CTR-02/03/04`, chống gửi trùng đồng thời bằng header `Idempotency-Key` + `pg_advisory_xact_lock` + 2 partial unique indexes PostgreSQL; hỗ trợ nhân bản hợp đồng `Rejected` sang bản nháp mới (`POST /api/contracts/{id}/clone`).
  - `PB-10`: Hộp việc **Chờ tôi duyệt (`/approvals`)** và xử lý *Phê duyệt / Từ chối / Yêu cầu chỉnh sửa* bảo vệ **phân quyền theo ngữ cảnh `APR-01`** (chỉ đúng `AssigneeUserId` bước hiện tại được xử lý, Manager B không duyệt thay được Manager A dù cùng vai trò), chống nhảy bước/duyệt lại (`APR-02`), bắt buộc lý do ≥ 5 ký tự (`APR-03`), khóa hàng PostgreSQL `SELECT ... FOR UPDATE` + optimistic `Version` chống race condition.
  - `PB-15`: Đề xuất và chốt phương án kỹ thuật cho **AI Agent (`PB-31` Sprint 08 — Trợ lý AI Rà soát Hồ sơ & Tra cứu Nghiệp vụ Read-Only có RBAC)** cùng quy chuẩn lưu trữ mã nguồn.

### Thành viên Nhóm Phát triển (`zero-seven-team`)
1. **Trần Ngọc Long** (`LONGTRAN2700`) — Thiết lập Repo/Board, Thiết kế UI/UX Figma, Phát triển Frontend React & Hệ thống Thiết kế ERP.
2. **Nguyễn Khả Như** (`KN12345N`) — Phân tích Nghiệp vụ (BA), Sơ đồ Use Case UML, Đề xuất `PB-15`, Quản lý Dự án (PM) & Tài liệu tổng hợp.
3. **Lê Quang Linh** (`linh285`) — Kiến trúc Backend Core, Thiết kế CSDL PostgreSQL, Migrations/Seed, JWT/RBAC, Audit Log Core, `WorkflowEngineService`, `ContractDocumentApprovalHandler` & `ProblemDetails`.
4. **Thạch Ý** (`ThachY-23120411`) — Thiết kế Class/Sequence UML, Xây dựng RESTful APIs (Auth, Users, Customers, Contracts, DocumentTypes, WorkflowDefinitions & Approvals).
5. **Đặng Hữu Phú** (`PhuHuuDang`) — Thiết kế Test Cases, Kiểm thử Tự động (Unit, Schema, Integration & Concurrency Tests `Task.WhenAll`), GitHub Actions CI & Kiểm thử E2E.

---

## 2. Công nghệ Sử dụng (Tech Stack)

### Backend
- **Nền tảng**: .NET 10 (C# 13), ASP.NET Core Web API theo kiến trúc Clean Architecture (`Domain`, `Application`, `Infrastructure`, `Api`).
- **Xác thực & Bảo mật**: `Microsoft.AspNetCore.Authentication.JwtBearer 10.0.14` (HS256), `PasswordHasher<User>` (PBKDF2-HMAC-SHA512), kiểm tra trạng thái tài khoản trực tiếp trên DB trong `OnTokenValidated`, phân quyền RBAC 6 vai trò và phân quyền ngữ cảnh theo `AssigneeUserId`.
- **ORM, Cơ sở dữ liệu & An toàn Đồng thời**: Entity Framework Core `10.0.14`, PostgreSQL 16/17 (`Npgsql`), cột `jsonb` cho `audit_logs`, khóa `pg_advisory_xact_lock`, khóa hàng `FOR UPDATE`, `IsConcurrencyToken()` trên `Version` và partial unique indexes chống double-submit.
- **Chuẩn hóa API & Giám sát**: RFC 7807 `ProblemDetails` / `ValidationProblemDetails` kèm `errorCode` và `traceId`, Request Logging ẩn thông tin nhạy cảm, Swagger UI hỗ trợ Bearer Token.

### Frontend
- **Nền tảng**: React 18, TypeScript 5.6, Vite 6, React Router v6 (`AuthProvider` & `ProtectedRoute`).
- **Giao diện ERP**: Tailwind CSS v4, phối cặp font `Inter` + `JetBrains Mono` (`tabular-nums`), biểu trưng SVG `AbcBrandMark`, bộ UI components chuẩn (`Button`, `Card`, `Badge`, `Alert`, `Input`, `Select`, `Textarea`), biểu tượng `lucide-react`.
- **Biểu mẫu & Giao tiếp API**: React Hook Form + Zod schema validation, lưu tạm biểu mẫu vào `sessionStorage`, sinh `Idempotency-Key` (UUID v4) chống gửi duyệt trùng, Axios interceptor tự động gắn Bearer Token và xử lý thu hồi phiên `401`/`403`.

### Kiểm thử & CI/CD
- **202 bài kiểm thử tự động**: `70` Backend Unit Tests + `31` API Error Handling Tests + `23` Infrastructure Schema/Security Tests + `68` PostgreSQL Integration & Concurrency Tests (`Task.WhenAll`) + `10` Frontend Regression Tests.
- **GitHub Actions CI** (`.github/workflows/ci.yml`): Tự động build Release, chạy toàn bộ 4 dự án test Backend trên container `postgres:16-alpine` (qua `TEST_POSTGRES_CONNECTION`) và kiểm tra `tsc -b && vite build` + `npm test` cho Frontend trên mọi Pull Request.

---

## 3. Cấu trúc Thư mục

```text
.
├── backend/                                        # Mã nguồn Backend .NET 10 Web API
│   ├── AbcBusinessManagement.sln                   # Solution chính gồm 4 project nguồn + 4 project test
│   └── src/
│       ├── AbcBusinessManagement.Api/              # Controllers (Auth, Users, Customers, Contracts, AuditLogs, DocumentTypes, WorkflowDefinitions, Approvals), GlobalExceptionHandler
│       ├── AbcBusinessManagement.Application/      # DTOs (Auth, Users, Customers, Contracts, AuditLogs, Workflows), Interfaces (IDocumentApprovalHandler, IWorkflowEngineService...), Validators
│       ├── AbcBusinessManagement.Domain/           # Entities (10 bảng: User, Customer, Contract, ContractAttachment, AuditLog, DocumentType, WorkflowDefinition/Steps, WorkflowInstance/Steps), Constants
│       └── AbcBusinessManagement.Infrastructure/   # DbContext, 10 EF Configurations, 3 Migrations, Seed Data, Services (WorkflowEngineService, ContractDocumentApprovalHandler, DocumentTypeService, WorkflowDefinitionService...)
├── frontend/                                       # Mã nguồn Giao diện React + TypeScript + Vite
│   ├── src/
│   │   ├── components/
│   │   │   ├── approvals/                          # SubmitContractModal (Idempotency-Key), ApprovalDecisionModal (APR-03)
│   │   │   ├── auth/                               # ProtectedRoute (kiểm soát đăng nhập & vai trò)
│   │   │   ├── brand/                              # AbcBrandMark (biểu trưng SVG ABC Logistics)
│   │   │   ├── contracts/                          # AttachmentDropzone
│   │   │   ├── layout/                             # AppLayout, Sidebar (badge đếm cá nhân chờ duyệt), Header
│   │   │   └── ui/                                 # Button, Card, Badge, Alert, Input, Select, Textarea
│   │   ├── context/                                # AuthContext (phiên JWT & tự làm mới /api/auth/me)
│   │   ├── pages/                                  # LoginPage, DashboardPage, UsersAdminPage, WorkflowsAdminPage, ApprovalsInboxPage,
│   │   │                                           # CustomersPage, ContractsListPage, CreateContractPage, ContractDetailPage, EditContractPage, AuditLogsPage
│   │   ├── services/                               # apiClient, authService, userService, customerService, contractService, auditLogService, workflowService, approvalService
│   │   ├── types/                                  # common, auth, user, customer, contract, auditLog, workflow
│   │   └── lib/                                    # contractSchema (Zod + DECIMAL(18,2)), utils (định dạng tiền/ngày VN)
│   └── tests/                                      # contractSchema.test.cjs, sprint02Helpers.test.cjs, sprint03Helpers.test.cjs
├── tests/backend/
│   ├── AbcBusinessManagement.UnitTests/            # 70 Unit Tests (Contract, User, Customer, WorkflowConstants & CTR-01/04)
│   ├── AbcBusinessManagement.Api.Tests/            # 31 Error Handling & Sprint 01–03 RFC 7807 ProblemDetails Tests
│   ├── AbcBusinessManagement.Infrastructure.Tests/ # 23 Schema Constraints, Partial Unique Indexes, Migrations & PBKDF2 Tests
│   └── AbcBusinessManagement.IntegrationTests/     # 68 PostgreSQL Integration & Task.WhenAll Concurrency Tests (PB-01..PB-10)
├── docs/
│   ├── requirements/                               # Quy trình nghiệp vụ gốc (QTKD_DATH.pdf)
│   ├── planning/                                   # Sprint_Plan.xlsx (Product Backlog 32 PBs, Sprint 01–03 Backlogs)
│   ├── specs/                                      # Đặc tả nghiệp vụ & API Contract (Sprint 01–03) & Đề xuất AI Agent (PB-15)
│   ├── design/                                     # UI/UX Design Spec & Figma (sprint-01, sprint-02, sprint-03)
│   ├── uml/                                        # Sơ đồ Use Case, Class Diagram, Sequence Diagram & State Machine (Sprint 01–03)
│   ├── testing/                                    # Test Cases & E2E Test Execution Reports (Sprint 01–03)
│   └── reports/                                    # Sprint Completion Reports & Sprint Review/Retrospective (Sprint 01–03)
└── .github/workflows/ci.yml                        # GitHub Actions CI Pipeline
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
2. Kiểm tra/cập nhật chuỗi kết nối trong `backend/src/AbcBusinessManagement.Api/appsettings.Development.json`:
   ```json
   {
     "ConnectionStrings": {
       "DefaultConnection": "Host=localhost;Port=5432;Database=abc_business_management;Username=postgres;Password=postgres"
     }
   }
   ```
3. Áp dụng toàn bộ 3 EF Core Migrations (tự động tạo đủ 10 bảng nghiệp vụ & nạp toàn bộ dữ liệu mẫu):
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

**3 khách hàng mẫu:**
- `KH-ABC-001`: Công ty Cổ phần Chuỗi Cung Ứng Á Châu (`Active`)
- `KH-ABC-002`: Công ty TNHH Xuất Nhập Khẩu Tân Cảng (`Active`)
- `KH-ABC-004`: Công ty TNHH Dịch vụ Kho vận Biển Đông (`Inactive` — dùng kiểm chứng chặn tạo/sửa/gửi duyệt hợp đồng)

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
- Tài liệu Swagger UI (có nút **Authorize** để dán `Bearer <accessToken>`): **`http://localhost:5000/swagger`**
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

## 6. Danh mục RESTful API Chính (Sprint 01 – Sprint 03)

| Nhóm API | Endpoint | Quyền truy cập (`RBAC`) | Mô tả chính |
| :--- | :--- | :--- | :--- |
| **Hệ thống** | `GET /api/health` | Công khai | Kiểm tra tình trạng dịch vụ Backend |
| **Xác thực** | `POST /api/auth/login`, `GET /api/auth/me` | Công khai / 6 vai trò | Đăng nhập cấp JWT Bearer; lấy hồ sơ hiện tại & kiểm tra trạng thái `Active` |
| **Người dùng** | `GET/POST/PUT /api/users`, `PATCH /api/users/{id}/status` | Chỉ `Admin` | Quản trị tài khoản 6 phòng ban, khóa/mở khóa tức thì (chặn tự khóa `422`) |
| **Khách hàng** | `GET /api/customers`, `POST/PUT/PATCH /api/customers/**` | 6 vai trò (đọc) / `Sales`, `Admin` (ghi) | Danh mục khách hàng, chặn trùng mã (`409`), tạm ngưng/kích hoạt lại |
| **Hợp đồng** | `GET/POST/PUT /api/contracts/**`, `.../attachments/**` | 6 vai trò (đọc) / `Sales`, `Admin` (ghi) | Tạo nháp (`HD-YYYY-NNN`), phân trang/lọc, tải/xóa tệp, chỉnh sửa theo `CTR-01` |
| **Gửi duyệt & Nhân bản** | `POST /api/contracts/{id}/submit`, `POST /api/contracts/{id}/clone` | `Sales`, `Admin` | Gửi duyệt kèm header `Idempotency-Key` (`201`/`200` chống double-submit, `CTR-02/03/04`); nhân bản bản `Rejected` thành `Draft` mới |
| **Loại hồ sơ** | `GET /api/document-types`, `POST/PUT /api/document-types/**` | 6 vai trò (đọc) / `Admin` (ghi) | Cấu hình danh mục loại hồ sơ (`CONTRACT`, `ADDENDUM`, `PRICE_LIST`, `PAYMENT_STATEMENT`) |
| **Quy trình Động** | `GET /api/workflow-definitions/**`, `POST/PUT/PATCH .../activate` | 6 vai trò (đọc & `/assignees`) / `Admin` (ghi) | Cấu hình động các bước phê duyệt, kích hoạt phiên bản áp dụng (1 bản active/loại hồ sơ) |
| **Phê duyệt** | `GET /api/approvals/pending`, `GET .../instances/{id}`, `GET .../by-document` | Đã đăng nhập (6 vai trò) | Hộp việc chờ duyệt cá nhân và lịch sử đa vòng phê duyệt của hồ sơ |
| **Quyết định Duyệt** | `POST /api/approvals/instances/{id}/steps/{stepId}/approve`, `.../reject`, `.../request-revision` | Đúng `AssigneeUserId` (`APR-01`) | Phê duyệt chuyển bước/hoàn tất (`APR-05`), từ chối/yêu cầu sửa bắt buộc lý do (`APR-03`), chống nhảy bước (`APR-02`) & khóa `FOR UPDATE` chống race condition |
| **Nhật ký** | `GET /api/audit-logs` | `Management`, `Admin` | Tra cứu nhật ký thao tác append-only phân trang/lọc (chỉ đọc, không sửa/xóa) |

---

## 7. Hướng dẫn Chạy Toàn bộ Bộ Kiểm thử Tự động (202 Tests)

### 1. Chạy Unit Tests & API Error Handling Tests (không cần PostgreSQL)
```bash
dotnet test tests/backend/AbcBusinessManagement.UnitTests/AbcBusinessManagement.UnitTests.csproj
dotnet test tests/backend/AbcBusinessManagement.Api.Tests/AbcBusinessManagement.Api.Tests.csproj
```

### 2. Chạy Infrastructure Tests & Integration/Concurrency Tests trên PostgreSQL thật
Cả hai bộ kiểm thử `Infrastructure.Tests` và `IntegrationTests` đều ưu tiên đọc biến môi trường `TEST_POSTGRES_CONNECTION` (tự tạo database thử nghiệm tạm, chạy migration và tự xóa sau khi kết thúc; nếu không đặt biến sẽ tự khởi chạy Testcontainers qua Docker):

```powershell
# Trên Windows PowerShell (thay Password theo cấu hình PostgreSQL máy cá nhân):
$env:TEST_POSTGRES_CONNECTION="Host=localhost;Port=5432;Database=postgres;Username=postgres;Password=postgres"
dotnet test tests/backend/AbcBusinessManagement.Infrastructure.Tests/AbcBusinessManagement.Infrastructure.Tests.csproj
dotnet test tests/backend/AbcBusinessManagement.IntegrationTests/AbcBusinessManagement.IntegrationTests.csproj
```

```bash
# Trên Linux / macOS:
export TEST_POSTGRES_CONNECTION="Host=localhost;Port=5432;Database=postgres;Username=postgres;Password=postgres"
dotnet test tests/backend/AbcBusinessManagement.Infrastructure.Tests/AbcBusinessManagement.Infrastructure.Tests.csproj
dotnet test tests/backend/AbcBusinessManagement.IntegrationTests/AbcBusinessManagement.IntegrationTests.csproj
```

### 3. Chạy Kiểm thử & Kiểm tra Build Frontend
```bash
cd frontend
npm run lint
npm run build
npm test
```

---

## 8. Luồng Trải nghiệm Chính trên Giao diện Web

1. **Đăng nhập (`/login`)**: Đăng nhập bằng một trong 7 tài khoản mẫu phòng ban; sai thông tin hiển thị lỗi chuẩn, phiên hết hạn hoặc bị khóa tự điều hướng về `/login`.
2. **Tổng quan công việc (`/`)**: Dải KPI liền khối 4 chỉ số (gồm `Chờ tôi duyệt` liên kết thẳng `/approvals`), bảng hợp đồng gần đây và cột tác vụ ưu tiên theo vai trò.
3. **Quản trị Hệ thống (`/admin/users`, `/admin/workflows` — chỉ `Admin`)**: Quản lý tài khoản 6 phòng ban và cấu hình động Danh mục loại hồ sơ & Quy trình phê duyệt nhiều bước (`Step Builder`) kèm kích hoạt phiên bản áp dụng.
4. **Khách hàng & Đối tác (`/customers`)**: Quản lý hồ sơ doanh nghiệp, lọc nhanh theo trạng thái và tạm ngưng/kích hoạt lại khách hàng (`Sales`/`Admin`).
5. **Quản lý Hợp đồng (`/contracts`, `/contracts/new`, `/contracts/:id`, `/contracts/:id/edit`)**: Lập hợp đồng nháp, đính kèm tệp, gửi duyệt chọn người xử lý theo bước (`Idempotency-Key`), theo dõi tiến độ đa vòng, chỉnh sửa khi `Draft`/`RevisionRequested` và nhân bản bản nháp mới khi bị `Rejected` (`CTR-04`).
6. **Chờ tôi duyệt (`/approvals`)**: Hộp thư tập trung các hồ sơ đang giao đích danh cho người đăng nhập; phê duyệt, yêu cầu chỉnh sửa hoặc từ chối kèm lý do bắt buộc (`APR-01..05`).
7. **Nhật ký hệ thống (`/audit-logs` — chỉ `Management`/`Admin`)**: Tra cứu chỉ đọc toàn bộ lịch sử nghiệp vụ Sprint 01–03 với nhãn tiếng Việt và so sánh dữ liệu JSON Trước/Sau thay đổi.
