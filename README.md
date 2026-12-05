# ABC Business Management

> **Hệ thống Quản lý Hoạt động Kinh doanh & Hợp đồng Thương mại — Công ty ABC Logistics**  
> Ứng dụng web hỗ trợ số hóa toàn diện quy trình kinh doanh, quản lý khách hàng, vòng đời hợp đồng, phân quyền 6 phòng ban và nhật ký kiểm toán tập trung.

---

## 1. Tổng quan Dự án & Tiến độ Hiện tại

Hệ thống được phát triển theo mô hình Scrum gồm 8 Sprints. Tính đến hết **Sprint 02**, nhóm đã hoàn thành **7 Product Backlog Items (`PB-01` .. `PB-07`, tổng 34 Story Points)**:

- **Sprint 01 (`PB-01` — 8 SP)**: Khởi tạo nền tảng Clean Architecture (.NET 10 + PostgreSQL + React/Vite), tạo hợp đồng mới ở trạng thái Bản nháp (`Draft`) kèm sinh mã tự động `HD-YYYY-NNN` (chống trùng đồng thời) và quy trình lưu 2 bước tải tệp đính kèm (`.pdf`, `.docx`, `.xlsx`, tối đa `20 MB/tệp`) có phục hồi lỗi từng phần.
- **Sprint 02 (`PB-02` .. `PB-07` — 26 SP)**:
  - `PB-02`: Xác thực **JWT Bearer (HS256)**, băm mật khẩu **PBKDF2**, tự động thu hồi phiên khi token hết hạn (`401`) hoặc tài khoản bị khóa (`403`).
  - `PB-03`: Quản trị người dùng & phân quyền **RBAC 6 vai trò phòng ban** (`Sales`, `Operations`, `Accounting`, `Legal`, `Management`, `Admin`), chặn quản trị viên tự khóa (`422`).
  - `PB-04`: Quản lý danh mục **Khách hàng & Đối tác** (tạo, cập nhật, kiểm tra trùng mã `409`, tạm ngưng/kích hoạt lại; chặn lập/sửa hợp đồng với khách hàng tạm ngưng `422`).
  - `PB-05`: Danh sách hợp đồng phân trang, tìm kiếm, lọc theo khách hàng/trạng thái, xem chi tiết hợp đồng kèm tải xuống tệp đính kèm thật và Trang chủ kết nối dữ liệu thật.
  - `PB-06`: Chỉnh sửa hợp đồng tuân thủ quy tắc **`CTR-01`** (chỉ cho phép chỉnh sửa và quản lý tệp ở trạng thái `Draft` hoặc `RevisionRequested`; các trạng thái khác trả `422 CONTRACT_EDIT_FORBIDDEN`).
  - `PB-07`: Nhật ký hệ thống **Append-Only (`audit_logs`)** lưu snapshot JSON trước/sau thay đổi độc lập với dữ liệu hiển thị, cho phép Ban Giám đốc & Quản trị viên tra cứu chỉ đọc.

### Thành viên Nhóm Phát triển (`zero-seven-team`)
1. **Trần Ngọc Long** (`LONGTRAN2700`) — Thiết lập Repo/Board, Thiết kế UI/UX Figma, Phát triển Frontend React.
2. **Nguyễn Khả Như** (`KN12345N`) — Phân tích Nghiệp vụ (BA), Sơ đồ Use Case UML, Quản lý Dự án (PM) & Tài liệu tổng hợp.
3. **Lê Quang Linh** (`linh285`) — Kiến trúc Backend Core, Thiết kế CSDL PostgreSQL, Migrations/Seed, JWT/RBAC Core, Audit Log Core & `ProblemDetails`.
4. **Thạch Ý** (`ThachY-23120411`) — Thiết kế Class/Sequence UML, Xây dựng RESTful APIs (Auth, Users, Customers, Contracts & Attachments).
5. **Đặng Hữu Phú** (`PhuHuuDang`) — Thiết kế Test Cases, Kiểm thử Tự động (Unit & Integration Tests PostgreSQL), GitHub Actions CI & Kiểm thử E2E.

---

## 2. Công nghệ Sử dụng (Tech Stack)

### Backend
- **Nền tảng**: .NET 10 (C# 13), ASP.NET Core Web API theo kiến trúc Clean Architecture (`Domain`, `Application`, `Infrastructure`, `Api`).
- **Xác thực & Bảo mật**: `Microsoft.AspNetCore.Authentication.JwtBearer 10.0.14` (HS256), `PasswordHasher<User>` (PBKDF2-HMAC-SHA512), kiểm tra trạng thái tài khoản trực tiếp trên DB trong `OnTokenValidated`, phân quyền `[Authorize(Roles = ...)]`.
- **ORM & Cơ sở dữ liệu**: Entity Framework Core `10.0.14`, PostgreSQL 16+ (`Npgsql`), cột `jsonb` cho snapshot `audit_logs`.
- **Chuẩn hóa API & Giám sát**: RFC 7807 `ProblemDetails` / `ValidationProblemDetails` kèm `errorCode` và `traceId`, Request Logging ẩn thông tin nhạy cảm, Swagger UI hỗ trợ nhập Bearer Token.

### Frontend
- **Nền tảng**: React 18, TypeScript 5.6, Vite 6, React Router v6 (`AuthProvider` & `ProtectedRoute`).
- **Giao diện**: Tailwind CSS v4, bộ UI components chuẩn (`Button`, `Card`, `Badge`, `Alert`, `Input`, `Select`, `Textarea`), biểu tượng `lucide-react`.
- **Biểu mẫu & Giao tiếp API**: React Hook Form + Zod schema validation, lưu tạm biểu mẫu vào `sessionStorage`, Axios interceptor tự động gắn Bearer Token và xử lý thu hồi phiên `401`/`403`.

### Kiểm thử & CI/CD
- **160 bài kiểm thử tự động**: `58` Backend Unit Tests + `16` API Error Handling Tests + `20` Infrastructure Schema/Security Tests + `60` PostgreSQL Integration Tests + `6` Frontend Regression Tests.
- **GitHub Actions CI** (`.github/workflows/ci.yml`): Tự động build Release, chạy toàn bộ 4 dự án test Backend trên container `postgres:16-alpine` (qua `TEST_POSTGRES_CONNECTION`) và kiểm tra `tsc -b && vite build` + `npm test` cho Frontend trên mọi Pull Request.

---

## 3. Cấu trúc Thư mục

```text
.
├── backend/                                        # Mã nguồn Backend .NET 10 Web API
│   ├── AbcBusinessManagement.sln                   # Solution chính gồm 4 project nguồn + 4 project test
│   └── src/
│       ├── AbcBusinessManagement.Api/              # Controllers, JWT Extensions, GlobalExceptionHandler, Swagger
│       ├── AbcBusinessManagement.Application/      # DTOs, Interfaces, Validators (User, Customer, Contract), PagedResult
│       ├── AbcBusinessManagement.Domain/           # Entities (User, Customer, Contract, ContractAttachment, AuditLog), Constants
│       └── AbcBusinessManagement.Infrastructure/   # DbContext, EF Configurations, Migrations, Seed, JWT/PBKDF2/Audit/Domain Services
├── frontend/                                       # Mã nguồn Giao diện React + TypeScript + Vite
│   ├── src/
│   │   ├── components/
│   │   │   ├── auth/                               # ProtectedRoute (kiểm soát đăng nhập & vai trò)
│   │   │   ├── contracts/                          # AttachmentDropzone
│   │   │   ├── layout/                             # AppLayout, Sidebar (động theo 6 vai trò), Header (tìm kiếm nhanh & đăng xuất)
│   │   │   └── ui/                                 # Button, Card, Badge (9 trạng thái HĐ), Alert, Input, Select, Textarea
│   │   ├── context/                                # AuthContext (phiên JWT & tự làm mới /api/auth/me)
│   │   ├── pages/                                  # LoginPage, DashboardPage, UsersAdminPage, CustomersPage,
│   │   │                                           # ContractsListPage, CreateContractPage, ContractDetailPage, EditContractPage, AuditLogsPage
│   │   ├── services/                               # apiClient, authStorage, authService, userService, customerService, contractService, auditLogService
│   │   ├── types/                                  # common, auth, user, customer, contract, auditLog
│   │   └── lib/                                    # contractSchema (Zod + DECIMAL(18,2)), utils (định dạng tiền/ngày VN)
│   └── tests/                                      # contractSchema.test.cjs, sprint02Helpers.test.cjs
├── tests/backend/
│   ├── AbcBusinessManagement.UnitTests/            # 58 Unit Tests (Contract, User, Customer validation & CTR-01)
│   ├── AbcBusinessManagement.Api.Tests/            # 16 Error Handling & ProblemDetails Tests
│   ├── AbcBusinessManagement.Infrastructure.Tests/ # 20 Schema Constraints, Migration & PasswordHashService Tests
│   └── AbcBusinessManagement.IntegrationTests/     # 60 PostgreSQL Integration Tests (PB-01..PB-07)
├── docs/
│   ├── requirements/                               # Quy trình nghiệp vụ gốc (QTKD_DATH.pdf)
│   ├── planning/                                   # Sprint_Plan.xlsx (Product Backlog 32 PBs, Sprint 01 & Sprint 02 Backlogs)
│   ├── specs/                                      # Đặc tả nghiệp vụ & API Contract (Sprint 01, Sprint 02)
│   ├── design/                                     # UI/UX Design Spec & Figma (sprint-01, sprint-02)
│   ├── uml/                                        # Sơ đồ Use Case, Class Diagram & Sequence Diagram (Sprint 01, Sprint 02)
│   ├── testing/                                    # Test Cases & E2E Test Execution Reports (Sprint 01, Sprint 02)
│   └── reports/                                    # Sprint Completion Reports & Sprint Review/Retrospective (Sprint 01, Sprint 02)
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
2. Kiểm tra/cập nhật chuỗi kết nối và cấu hình JWT trong `backend/src/AbcBusinessManagement.Api/appsettings.Development.json`:
   ```json
   {
     "ConnectionStrings": {
       "DefaultConnection": "Host=localhost;Port=5432;Database=abc_business_management;Username=postgres;Password=postgres"
     }
   }
   ```
   *(Cấu hình mặc định `Jwt` gồm `Issuer`, `Audience`, `SigningKey` và `AccessTokenMinutes = 60` đã được khai báo sẵn trong `appsettings.json` cho môi trường phát triển; khi triển khai thực tế cần ghi đè `Jwt:SigningKey` qua biến môi trường hoặc Secret Manager.)*
3. Áp dụng toàn bộ EF Core Migrations (tự động tạo 5 bảng `customers`, `contracts`, `contract_attachments`, `users`, `audit_logs` và nạp dữ liệu mẫu):
   ```bash
   cd backend/src/AbcBusinessManagement.Infrastructure
   dotnet ef database update --startup-project ../AbcBusinessManagement.Api -- --environment Development
   ```

#### Dữ liệu mẫu đã nạp sẵn (Seed Data)

**6 tài khoản phòng ban (mật khẩu lưu dạng băm PBKDF2):**

| Vai trò (`Role`) | Tên đăng nhập | Email | Mật khẩu mặc định | Mã NV & Phòng ban |
| :--- | :--- | :--- | :--- | :--- |
| `Admin` | `admin` | `admin@abclogistics.vn` | `Admin@123` | `QT-001` — Quản trị hệ thống |
| `Sales` | `an.nguyen` | `an.nguyen@abclogistics.vn` | `Sales@123` | `NV-KD-001` — Phòng Kinh doanh |
| `Operations` | `binh.tran` | `binh.tran@abclogistics.vn` | `Ops@123` | `NV-KT-001` — Phòng Khai thác |
| `Accounting` | `chi.le` | `chi.le@abclogistics.vn` | `Acc@123` | `NV-KE-001` — Phòng Kế toán |
| `Legal` | `dung.pham` | `dung.pham@abclogistics.vn` | `Legal@123` | `NV-PC-001` — Phòng Pháp chế |
| `Management` | `huy.vo` | `huy.vo@abclogistics.vn` | `Director@123` | `BGD-001` — Ban Giám đốc |

**3 khách hàng mẫu:**
- `KH-ABC-001`: Công ty TNHH Vận tải Nam Việt (`Active`)
- `KH-ABC-002`: Công ty CP Logistics Toàn Cầu (`Active`)
- `KH-ABC-004`: Công ty TNHH Dịch vụ Kho vận Biển Đông (`Inactive` — dùng kiểm chứng chặn tạo/sửa hợp đồng)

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

## 6. Danh mục RESTful API Chính (Sprint 01 & Sprint 02)

| Nhóm API | Endpoint | Quyền truy cập (`RBAC`) | Mô tả chính |
| :--- | :--- | :--- | :--- |
| **Hệ thống** | `GET /api/health` | Công khai | Kiểm tra tình trạng dịch vụ Backend |
| **Xác thực** | `POST /api/auth/login` | Công khai | Đăng nhập bằng username hoặc email, trả JWT Bearer + hồ sơ người dùng |
| **Xác thực** | `GET /api/auth/me` | Đã đăng nhập (6 vai trò) | Lấy thông tin người dùng hiện tại từ JWT & kiểm tra trạng thái `Active` |
| **Người dùng** | `GET/POST/PUT /api/users`, `PATCH /api/users/{id}/status` | Chỉ `Admin` | Danh sách phân trang/lọc, tạo/sửa tài khoản, khóa/mở khóa (chặn tự khóa `422`) |
| **Khách hàng** | `GET /api/customers`, `GET /api/customers/{id}` | Đã đăng nhập (6 vai trò) | Tra cứu danh mục khách hàng (hỗ trợ `activeOnly`, `search`, `status`) |
| **Khách hàng** | `POST/PUT /api/customers`, `PATCH /api/customers/{id}/status` | `Sales`, `Admin` | Tạo, cập nhật (chặn trùng mã `409`), tạm ngưng/kích hoạt lại khách hàng |
| **Hợp đồng** | `GET /api/contracts`, `GET /api/contracts/{id}` | Đã đăng nhập (6 vai trò) | Danh sách phân trang/tìm kiếm/lọc và xem chi tiết hợp đồng |
| **Hợp đồng** | `POST /api/contracts`, `PUT /api/contracts/{id}` | `Sales`, `Admin` | Tạo bản nháp (`HD-YYYY-NNN`) và chỉnh sửa tuân thủ `CTR-01` (`Draft`/`RevisionRequested`) |
| **Tệp đính kèm** | `GET /api/contracts/{id}/attachments/{attId}/download` | Đã đăng nhập (6 vai trò) | Tải xuống tệp đính kèm gốc có xác thực JWT |
| **Tệp đính kèm** | `POST .../attachments`, `DELETE .../attachments/{attId}` | `Sales`, `Admin` | Tải lên/xóa tệp đính kèm (chỉ cho phép ở `Draft`/`RevisionRequested`) |
| **Nhật ký** | `GET /api/audit-logs` | `Management`, `Admin` | Tra cứu nhật ký thao tác append-only phân trang/lọc (chỉ đọc, không sửa/xóa) |

---

## 7. Hướng dẫn Chạy Toàn bộ Bộ Kiểm thử Tự động (160 Tests)

### 1. Chạy Unit Tests & API Error Handling Tests (không cần PostgreSQL)
```bash
dotnet test tests/backend/AbcBusinessManagement.UnitTests/AbcBusinessManagement.UnitTests.csproj
dotnet test tests/backend/AbcBusinessManagement.Api.Tests/AbcBusinessManagement.Api.Tests.csproj
```

### 2. Chạy Infrastructure Tests & Integration Tests trên PostgreSQL thật
Cả hai bộ kiểm thử `Infrastructure.Tests` và `IntegrationTests` đều ưu tiên đọc biến môi trường `TEST_POSTGRES_CONNECTION` (tự tạo database thử nghiệm tạm, chạy migration và tự xóa sau khi kết thúc — không bắt buộc bật Docker Desktop):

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

1. **Đăng nhập (`/login`)**: Đăng nhập bằng một trong 6 tài khoản mẫu phòng ban; sai thông tin hiển thị lỗi rõ ràng, phiên hết hạn hoặc bị khóa tự chuyển về `/login` kèm thông báo cụ thể.
2. **Tổng quan công việc (`/`)**: Hiển thị số liệu KPI và bảng hồ sơ hợp đồng gần đây trực tiếp từ `GET /api/contracts`, thanh `Sidebar` và `Header` tự động điều chỉnh quyền truy cập và nhãn phòng ban theo vai trò đăng nhập.
3. **Quản trị Người dùng (`/admin/users` — chỉ `Admin`)**: Tạo/cập nhật tài khoản theo 6 phòng ban, khóa/mở khóa tài khoản có ghi chú kiểm toán và chống tự khóa tài khoản đang đăng nhập.
4. **Khách hàng & Đối tác (`/customers`)**: Quản lý hồ sơ doanh nghiệp, người đại diện pháp luật, tìm kiếm/lọc theo trạng thái và tạm ngưng/kích hoạt lại khách hàng (`Sales`/`Admin`).
5. **Quản lý Hợp đồng (`/contracts`, `/contracts/new`, `/contracts/:id`, `/contracts/:id/edit`)**: Tra cứu phân trang, tạo mới hợp đồng 2 bước, xem chi tiết và tải xuống tệp đính kèm thật, chỉnh sửa hợp đồng và quản lý tệp khi ở trạng thái *Bản nháp* hoặc *Yêu cầu chỉnh sửa* (có tự động lưu tạm vào `sessionStorage` và hộp thoại xác nhận khi hủy).
6. **Nhật ký hệ thống (`/audit-logs` — chỉ `Management`/`Admin`)**: Tra cứu chỉ đọc toàn bộ lịch sử thao tác và xem so sánh JSON Trước/Sau thay đổi.
