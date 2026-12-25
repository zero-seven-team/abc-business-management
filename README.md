# ABC Business Management

> **Hệ thống Quản lý Hoạt động Kinh doanh & Hợp đồng Thương mại — Công ty ABC Logistics**  
> Ứng dụng web số hóa toàn diện quy trình kinh doanh: quản lý khách hàng 360°, hợp đồng và vòng đời tự động, bảng giá dịch vụ đa phiên bản chống chồng lấn, ghi nhận & khóa kỳ sản lượng thực tế, phân quyền 6 phòng ban, quy trình phê duyệt động 2 tầng, kiến trúc sự kiện bền vững (Outbox Pattern), cảnh báo sắp hết hạn tự động, thông báo bất đồng bộ và nhật ký kiểm toán tập trung.

---

## 1. Tổng quan Dự án & Tiến độ Hiện tại

Hệ thống được phát triển theo mô hình Scrum theo lộ trình **7 Sprints phát triển + 1 Giai đoạn Tổng duyệt & Nghiệm thu**, bảo toàn 100% **32 Product Backlog Items / 172 Story Points** theo `QTKD_DATH.pdf`. Tính đến hết **Sprint 05** (Milestone `#1..#5` đã hoàn thiện), nhóm đã hoàn thành **22 / 32 Product Backlog Items (`PB-01` .. `PB-20`, `PB-27`, `PB-28`, tổng 112 / 172 Story Points — 65.1%)**:

| Giai đoạn | Phạm vi nghiệp vụ trọng tâm | Các PB | Độ lớn | Trạng thái |
| :---: | :--- | :--- | :---: | :---: |
| **Sprint 01** | Khởi tạo nền tảng Clean Architecture & tạo hợp đồng Draft 2 bước tải tệp | `PB-01` | 8 SP | Hoàn thành |
| **Sprint 02** | Xác thực JWT, RBAC 6 vai trò, Khách hàng, Hợp đồng (`CTR-01`) & Audit Log append-only | `PB-02` .. `PB-07` | 26 SP | Hoàn thành |
| **Sprint 03** | Quy trình phê duyệt động 2 tầng, Gửi duyệt chống double-submit, Nhân bản `CTR-04`, Phê duyệt `APR-01..05` & chốt phạm vi AI (`PB-15`) | `PB-08` .. `PB-10`, `PB-15` | 24 SP | Hoàn thành |
| **Sprint 04** | Tiến độ phê duyệt dùng chung, Vòng đời HĐ tự động `UTC+7` (`CTR-05/06`), Outbox Pattern (`APR-07`) & Thông báo bất đồng bộ chống IDOR | `PB-11` .. `PB-14`, `PB-27` | 25 SP | Hoàn thành |
| **Sprint 05** | Bảng giá dịch vụ & chống chồng lấn (`PRC-01..06`), Sản lượng thực tế & khóa kỳ (`PAY-02`), Khách hàng 360° & Cảnh báo sắp hết hạn (`30/15/7` ngày) | `PB-16` .. `PB-20`, `PB-28` | 29 SP | **Hoàn thành** |
| **Sprint 06** | Phụ lục & Hủy hợp đồng (`CTR-06/07`) kết hợp Engine lập, tính cước lưu Snapshot & đối soát/duyệt Bảng thanh toán (`PAY-01..05`) | `PB-29`, `PB-30`, `PB-21`, `PB-22` | 27 SP | Kế hoạch |
| **Sprint 07** | Ký điện tử E-Sign (Outbox + Webhook HMAC idempotent), Phát hành chứng từ (`Issued`), Công nợ khách hàng, Truy vết 5 chứng từ & Trợ lý AI `ABC Ops Copilot` | `PB-24` .. `PB-26`, `PB-32`, `PB-23`, `PB-31` | 33 SP | Kế hoạch |

Chi tiết các tính năng đã hoàn thiện trên nhánh `main` (Sprint 01 – Sprint 05):

- **Sprint 01 (`PB-01` — 8 SP)**: Khởi tạo nền tảng Clean Architecture (`.NET 10` + `PostgreSQL` + `React/Vite`), tạo hợp đồng mới ở trạng thái Bản nháp (`Draft`) kèm sinh mã tự động `HD-YYYY-NNN` và quy trình lưu 2 bước tải tệp đính kèm (`.pdf`, `.docx`, `.xlsx`, tối đa `20 MB/tệp`) có phục hồi lỗi từng phần.
- **Sprint 02 (`PB-02` .. `PB-07` — 26 SP)**: Xác thực **JWT Bearer (HS256)** & băm mật khẩu **PBKDF2**, quản trị người dùng & phân quyền **RBAC 6 phòng ban**, quản lý khách hàng (chống trùng mã `409`, chặn khách hàng `Inactive` `422`), danh sách/chi tiết/chỉnh sửa hợp đồng tuân thủ `CTR-01`, và nhật ký kiểm toán **Append-Only (`audit_logs`)** lưu snapshot `jsonb`.
- **Sprint 03 (`PB-08` .. `PB-10`, `PB-15` — 24 SP)**: Danh mục **Loại hồ sơ (`document_types`)**, **Động cơ Quy trình Phê duyệt Động 2 tầng**, gửi duyệt chống double-submit (`Idempotency-Key` + `pg_advisory_xact_lock`), nhân bản hợp đồng `Rejected` (`CTR-04`), hộp duyệt `/approvals` bảo vệ phân quyền ngữ cảnh `APR-01..05`, và đề xuất phương án **AI Agent (`PB-15` → `PB-31` Sprint 07)**.
- **Sprint 04 (`PB-11` .. `PB-14`, `PB-27` — 25 SP)**: Tiến độ phê duyệt dùng chung đa chứng từ (`GET /api/approvals/progress` & `<ApprovalProgressTimeline />`), tự động hóa vòng đời hợp đồng theo lịch Việt Nam `UTC+7` (`CTR-05`), bảo vệ xóa `CTR-06` & `document_code_sequences`, **Transactional Outbox Pattern** (`FOR UPDATE SKIP LOCKED`, Exponential Backoff, cô lập lỗi `APR-07`, `/admin/outbox`), **Thông báo bất đồng bộ chống IDOR** (`<NotificationBell />` & `/notifications`) và gói gia cố bảo mật (thu hồi JWT tức thì `401 TOKEN_REVOKED`, kiểm magic bytes tệp đính kèm).
- **Sprint 05 (`PB-16` .. `PB-20`, `PB-28` — 29 SP)**:
  - `PB-16` & `PB-17`: Quản lý **Bảng giá Dịch vụ** (`price_lists`, `price_list_items`, mã tự sinh `BG-YYYY-NNN`, khóa thống nhất tiền tệ `VND`, 4 nhóm dịch vụ & 5 đơn vị đo chuẩn ABC Logistics); bảo vệ chống chồng lấn thời gian hiệu lực `PRC-03` 2 tầng (`pg_advisory_xact_lock` + ràng buộc PostgreSQL `btree_gist` `ex_price_lists_no_overlapping_effective`); tích hợp quy trình phê duyệt động `PRICE_LIST` cho phép sửa & gửi duyệt lại khi bị Từ chối (`PRC-06`: `Rejected → Draft`); quản lý nhiều phiên bản (`PRC-04`) tự động hạ phiên bản cũ sang `Superseded` kèm cắt gọn `v1.valid_to = v2.valid_from - 1` để bảo toàn đơn giá lịch sử tính cước; khóa chỉnh sửa bảng giá đã dùng tính phí (`PRC-05`: `422 PRICE_LIST_BILLING_LOCKED`).
  - `PB-18` & `PB-19`: Quản lý **Sản lượng Thực tế** (`actual_volume_records`, `actual_volume_items`, mã `SL-YYYY-NNN`, duy nhất theo `(contract_id, billing_period)`); API gợi ý dịch vụ `suggested-services` ưu tiên chặt **`Contract > Customer > Catalog`** theo `asOfDate`; quy trình 3 trạng thái **`Draft → Reconciled → Locked`** (`PAY-02`, khóa hàng `FOR UPDATE` + `row_version`, hỗ trợ chốt sổ kỳ cuối khi hợp đồng vừa hết hạn); phân quyền **mở khóa kỳ đặc biệt** chỉ `Management`/`Admin` bắt buộc lý do ≥ 10 ký tự kèm reset cờ đối soát/khóa, ghi `AuditLog` (`UNLOCK_PERIOD`) và phát thông báo bất đồng bộ (`actual_volume.unlocked`) cho Phòng Khai thác.
  - `PB-20`: Trang **Hồ sơ Khách hàng 360° (`/customers/:id`)** hiển thị 4 chỉ số KPI thực tế từ PostgreSQL (`GET /api/customers/{id}/overview`) cùng 3 tab tra cứu trực tiếp (*Hợp đồng*, *Bảng giá*, *Sản lượng thực tế*) và nhãn cảnh báo sắp hết hạn.
  - `PB-28`: Nâng cấp vòng đời đa chứng từ **`IDocumentLifecycleService`** (`POST /api/admin/jobs/document-lifecycle/run`) kết hợp quét cảnh báo sắp hết hạn tự động theo 3 mốc cấu hình **`30 / 15 / 7` ngày** (`Info` / `Warning` / `Danger`) cho Hợp đồng `Active` và Bảng giá `Effective` qua Outbox với cơ chế lọc batch `idempotency_key` chống trùng lặp và chống lỗi `23505`, gửi tới người phụ trách (`Sales`) và toàn bộ `Management` đang hoạt động.
  - **Đồng bộ Trải nghiệm ERP `1366×768`**: Tối ưu chiều cao Sidebar `Admin` (`453px` thu gọn / `557px` mở rộng, `0.00px` cuộn dọc), bổ sung 4 biến thể `<Badge />` ngữ nghĩa (`Effective`, `Superseded`, `Reconciled`, `PeriodLocked`), hộp duyệt đa chứng từ hiển thị quy mô hạng mục giá, lưu nháp `sessionStorage` + xác nhận hủy trên modal Khách hàng/Người dùng (không lưu mật khẩu) và **100% màn hình đạt `0.00px` tràn ngang tại `1366×768`**.

### Thành viên Nhóm Phát triển (`zero-seven-team`)
1. **Trần Ngọc Long** (`LONGTRAN2700`) — Thiết lập Repo/Board, Thiết kế UI/UX Figma, Phát triển Frontend React & Hệ thống Thiết kế ERP (`1366×768`).
2. **Nguyễn Khả Như** (`KN12345N`) — Phân tích Nghiệp vụ (BA), Sơ đồ Use Case UML, Đề xuất `PB-15`, Quản lý Dự án (PM) & Tài liệu tổng hợp.
3. **Lê Quang Linh** (`linh285`) — Kiến trúc Backend Core, Thiết kế CSDL PostgreSQL (`btree_gist`), Migrations/Seed, JWT/RBAC, Audit Log Core, `WorkflowEngineService`, `OutboxProcessor`, `PriceListService`, `ActualVolumeService` & `ProblemDetails`.
4. **Thạch Ý** (`ThachY-23120411`) — Thiết kế Class/Sequence UML, Xây dựng RESTful APIs (Auth, Users, Customers 360°, Contracts, Workflows, Approvals, Notifications, Outbox Admin, `DocumentLifecycleService` & `ExpiryAlertScanner` `PB-28`).
5. **Đặng Hữu Phú** (`PhuHuuDang`) — Thiết kế Test Cases, Kiểm thử Tự động (Unit, Schema `btree_gist`, Integration, Concurrency `Task.WhenAll`, Fault-Injection `APR-07`), GitHub Actions CI & Kiểm thử E2E.

---

## 2. Công nghệ Sử dụng (Tech Stack)

### Backend
- **Nền tảng**: .NET 10 (C# 13), ASP.NET Core Web API theo kiến trúc Clean Architecture (`Domain`, `Application`, `Infrastructure`, `Api`).
- **Xác thực & Bảo mật**: `Microsoft.AspNetCore.Authentication.JwtBearer 10.0.14` (HS256), `PasswordHasher<User>` (PBKDF2-HMAC-SHA512), xác thực `Status`, `Role` và `auth_stamp` trực tiếp trên DB trong `OnTokenValidated` (thu hồi phiên tức thì), phân quyền RBAC 6 vai trò và phân quyền ngữ cảnh `AssigneeUserId`.
- **ORM, Cơ sở dữ liệu & An toàn Đồng thời**: Entity Framework Core `10.0.14`, PostgreSQL 17 (`Npgsql`), mở rộng `btree_gist` (partial Exclusion Constraint `ex_price_lists_no_overlapping_effective`), cột `jsonb` cho `audit_logs` & `outbox_events`, khóa `pg_advisory_xact_lock` / `pg_try_advisory_xact_lock`, khóa hàng `FOR UPDATE` & `FOR UPDATE SKIP LOCKED`, `IsConcurrencyToken()` trên `RowVersion`/`Version`, `document_code_sequences` tăng đơn điệu và partial unique indexes.
- **Xử lý Bất đồng bộ & Tác vụ Nền**: Transactional Outbox Pattern (`OutboxWorkerBackgroundService` + `IOutboxProcessor`), 3 trình xử lý Outbox phân tách theo nguyên tắc Open/Closed (`NotificationOutboxEventHandler`, `ActualVolumeNotificationOutboxEventHandler`, `DocumentLifecycleNotificationOutboxEventHandler`), `IDocumentLifecycleService` (múi giờ Việt Nam `Asia/Ho_Chi_Minh` qua `IDateTimeProvider`).
- **Chuẩn hóa API & Giám sát**: RFC 7807 `ProblemDetails` / `ValidationProblemDetails` kèm `errorCode` và `traceId`, Request Logging ẩn thông tin nhạy cảm, Swagger UI hỗ trợ Bearer Token.

### Frontend
- **Nền tảng**: React `18.3`, TypeScript `5.6`, Vite `6`, React Router v6 (`AuthProvider` & `ProtectedRoute`).
- **Giao diện ERP**: Tailwind CSS v4, phối cặp font `Inter` + `JetBrains Mono` (`tabular-nums`), biểu trưng SVG `AbcBrandMark`, bộ UI components chuẩn (`Button`, `Card`, `Badge`, `Alert`, `Input`, `Select`, `Textarea`), biểu tượng `lucide-react`, đạt `0.00px` tràn ngang trên toàn bộ 13 tuyến màn hình tại `1366×768`.
- **Biểu mẫu & Giao tiếp API**: React Hook Form + Zod schema validation, lưu tạm biểu mẫu vào `sessionStorage` + hộp thoại xác nhận hủy (tuyệt đối không lưu mật khẩu), sinh `Idempotency-Key` (UUID v4), Axios interceptor tự gắn Bearer Token và giải mã lỗi RFC 7807 trên cả phản hồi `Blob`.

### Kiểm thử & CI/CD
- **330 bài kiểm thử tự động**: `93` Backend Unit Tests + `59` API RFC 7807 Error Tests + `69` Infrastructure Core/Schema/`btree_gist` Tests + `86` PostgreSQL Integration, Concurrency (`Task.WhenAll` cho `PRC-03` & `PAY-02`), Fault-Injection (`APR-07`) & Idempotency (`PB-28`) Tests + `23` Frontend Regression Tests.
- **GitHub Actions CI** (`.github/workflows/ci.yml`): Build Release (`0 Warning(s), 0 Error(s)`), chạy 4 dự án test Backend (`--no-build`) trên container `postgres:17-alpine` và kiểm tra `tsc -b && vite build` + `npm test` cho Frontend trên mọi Pull Request.

---

## 3. Cấu trúc Thư mục

```text
.
├── backend/                                        # Mã nguồn Backend .NET 10 Web API
│   ├── AbcBusinessManagement.sln                   # Solution chính gồm 4 project nguồn + 4 project test
│   └── src/
│       ├── AbcBusinessManagement.Api/              # 13 Controllers (Auth, Users, Customers, Contracts, PriceLists, ActualVolumes, AuditLogs, DocumentTypes, WorkflowDefinitions, Approvals, Notifications, OutboxAdmin, AdminJobs), GlobalExceptionHandler
│       ├── AbcBusinessManagement.Application/      # DTOs, Interfaces, Validators (Contracts, Customers, Users, Workflows, Outbox, Notifications, PriceLists, ActualVolumes)
│       ├── AbcBusinessManagement.Domain/           # 17 Entities (User, Customer, Contract, ContractAttachment, AuditLog, DocumentType, Workflow*, OutboxEvent, Notification, DocumentCodeSequence, PriceList, PriceListItem, ActualVolumeRecord, ActualVolumeItem), Constants
│       └── AbcBusinessManagement.Infrastructure/   # DbContext, 17 EF Configurations, 5 Migrations (gồm btree_gist & 4 Default Workflows), Seed Data, Services (WorkflowEngineService, OutboxProcessor, PriceListService, ActualVolumeService, DocumentLifecycleService, 3 OutboxEventHandlers...)
├── frontend/                                       # Mã nguồn Giao diện React + TypeScript + Vite
│   ├── src/
│   │   ├── components/
│   │   │   ├── approvals/                          # ApprovalProgressTimeline, SubmitDocumentModal, ApprovalDecisionModal
│   │   │   ├── auth/                               # ProtectedRoute
│   │   │   ├── brand/                              # AbcBrandMark
│   │   │   ├── contracts/                          # AttachmentDropzone
│   │   │   ├── layout/                             # AppLayout, Sidebar, Header, NotificationBell
│   │   │   └── ui/                                 # Button, Card, Badge, Alert, Input, Select, Textarea
│   │   ├── context/                                # AuthContext
│   │   ├── pages/                                  # LoginPage, DashboardPage, CustomersPage, CustomerDetailPage (360°),
│   │   │                                           # ContractsListPage, CreateContractPage, ContractDetailPage, EditContractPage,
│   │   │                                           # PriceListsPage, PriceListFormPage, PriceListDetailPage,
│   │   │                                           # ActualVolumesPage, ActualVolumeFormPage, ActualVolumeDetailPage,
│   │   │                                           # ApprovalsInboxPage, NotificationsPage, AuditLogsPage, UsersAdminPage, WorkflowsAdminPage, OutboxAdminPage
│   │   ├── services/                               # apiClient, authService, userService, customerService, contractService, priceListService, actualVolumeService, auditLogService, workflowService, approvalService, notificationService, outboxAdminService
│   │   ├── types/                                  # common, auth, user, customer, contract, priceList, actualVolume, auditLog, workflow, notification, outbox
│   │   └── lib/                                    # contractSchema, utils (định dạng tiền tệ VND & múi giờ Việt Nam Asia/Ho_Chi_Minh)
│   └── tests/                                      # contractSchema.test.cjs, sprint02Helpers.test.cjs, sprint03Helpers.test.cjs, sprint04Helpers.test.cjs, sprint05Helpers.test.cjs
├── tests/backend/
│   ├── AbcBusinessManagement.UnitTests/            # 93 Unit Tests (Contract, User, Customer, Workflow, Outbox, PriceList, ActualVolume & Catalog)
│   ├── AbcBusinessManagement.Api.Tests/            # 59 Error Handling & Sprint 01–05 RFC 7807 ProblemDetails Tests
│   ├── AbcBusinessManagement.Infrastructure.Tests/ # 69 Schema Constraints, btree_gist 23P01, 4 Seeded Workflows, Backoff, UTC+7, Expiry Buckets & Handlers Tests
│   └── AbcBusinessManagement.IntegrationTests/     # 86 PostgreSQL Integration, Concurrency (PRC-03, PAY-02), Fault-Injection APR-07, PB-28 Idempotency, Customer 360° & Security Tests
├── docs/
│   ├── requirements/                               # Quy trình nghiệp vụ gốc (QTKD_DATH.pdf)
│   ├── planning/                                   # Sprint_Plan.xlsx (Product Backlog 32 PBs, lộ trình 7 Sprints, Sprint 01–05 Backlogs)
│   ├── specs/                                      # Đặc tả nghiệp vụ & API Contract (Sprint 01–05) & Đề xuất AI Agent (PB-15)
│   ├── design/                                     # UI/UX Design Spec & Figma (sprint-01 .. sprint-05)
│   ├── uml/                                        # Sơ đồ Use Case, Class Diagram, Sequence Diagram & State Machine (Sprint 01–05)
│   ├── testing/                                    # Test Cases & E2E Test Execution Reports (Sprint 01–05)
│   └── reports/                                    # Sprint Completion Reports & Sprint Review/Retrospective (Sprint 01–05)
└── .github/workflows/ci.yml                        # GitHub Actions CI Pipeline (PostgreSQL 17 + .NET 10 + Node 22)
```

---

## 4. Yêu cầu Môi trường Cài đặt

- **.NET SDK**: Phiên bản `10.0` trở lên (`dotnet --version`).
- **Node.js**: Phiên bản `20.x` hoặc `22.x LTS` và npm 10+ (`node -v`, `npm -v`).
- **PostgreSQL**: Phiên bản `16` hoặc `17+` đang hoạt động (có sẵn extension chuẩn `btree_gist`).
- **EF Core CLI**: Phiên bản `10.0.14` (`dotnet tool install --global dotnet-ef --version 10.0.14`).

---

## 5. Hướng dẫn Khởi chạy Hệ thống

### Bước 1: Khởi tạo Cơ sở Dữ liệu PostgreSQL & Chạy Migration

1. Tạo database cho dự án:
   ```bash
   createdb -U postgres abc_business_management
   ```
2. Kiểm tra/cập nhật cấu hình kết nối, tác vụ nền và mốc cảnh báo trong `backend/src/AbcBusinessManagement.Api/appsettings.Development.json`:
   ```json
   {
     "ConnectionStrings": {
       "DefaultConnection": "Host=localhost;Port=5432;Database=abc_business_management;Username=postgres;Password=postgres"
     },
     "BackgroundWorkers": {
       "EnableOutboxWorker": true,
       "OutboxPollIntervalSeconds": 5,
       "EnableContractLifecycleWorker": true,
       "ContractLifecyclePollIntervalMinutes": 60
     },
     "ExpiryAlerts": {
       "ThresholdDays": [30, 15, 7]
     }
   }
   ```
   > **Lưu ý cho môi trường `Testing` / CI**: Cả `EnableOutboxWorker` và `EnableContractLifecycleWorker` tự động tắt (`false`) khi `ASPNETCORE_ENVIRONMENT=Testing` để các bộ kiểm thử tích hợp gọi trực tiếp `IOutboxProcessor` và `IDocumentLifecycleService` hoàn toàn tất định (deterministic).
3. Áp dụng toàn bộ **5 EF Core Migrations** (tự động tạo 17 bảng nghiệp vụ, cài `btree_gist`, ràng buộc chống chồng lấn hiệu lực bảng giá và nạp dữ liệu mẫu):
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
- `KH-ABC-002`: Công ty TNHH Thương mại & Xuất nhập khẩu Thái Bình Dương (`Active`)
- `KH-ABC-004`: Công ty TNHH Vận tải Minh Phát (`Inactive` — dùng kiểm chứng chặn tạo/sửa/gửi duyệt hồ sơ)

**4 loại hồ sơ & 4 quy trình phê duyệt động mặc định đang kích hoạt (`v1`):**
- `CONTRACT` (`HD`): Bước 1 *Rà soát pháp chế* (`Legal` → `dung.pham`) → Bước 2 *Phê duyệt Ban Giám đốc* (`Management` → `huy.vo`).
- `PRICE_LIST` (`BG`): Bước 1 *Thẩm định tài chính & đơn giá* (`Accounting` → `chi.le`) → Bước 2 *Phê duyệt Ban Giám đốc* (`Management` → `huy.vo`).
- `PAYMENT_STATEMENT` (`BTT`): Bước 1 *Đối chiếu sản lượng Khai thác* (`Operations` → `binh.tran`) → Bước 2 *Phê duyệt Ban Giám đốc* (`Management` → `huy.vo`).
- `ADDENDUM` (`PL`): Bước 1 *Rà soát pháp chế* (`Legal` → `dung.pham`) → Bước 2 *Phê duyệt Ban Giám đốc* (`Management` → `huy.vo`).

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

## 6. Danh mục RESTful API Chính (Sprint 01 – Sprint 05)

| Nhóm API | Endpoint | Quyền truy cập (`RBAC`) | Mô tả chính |
| :--- | :--- | :--- | :--- |
| **Hệ thống** | `GET /api/health` | Công khai | Kiểm tra tình trạng dịch vụ Backend |
| **Xác thực** | `POST /api/auth/login`, `GET /api/auth/me` | Công khai / 6 vai trò | Đăng nhập cấp JWT Bearer; xác thực `Status`/`Role`/`auth_stamp` |
| **Người dùng** | `GET/POST/PUT /api/users`, `PATCH /api/users/{id}/status` | Chỉ `Admin` | Quản trị tài khoản 6 phòng ban, thu hồi phiên tức thì, bảo vệ Admin cuối cùng |
| **Khách hàng & 360°** | `GET /api/customers`, `GET /api/customers/{id}/overview`, `POST/PUT/PATCH /api/customers/**` | 6 vai trò (đọc) / `Sales`, `Admin` (ghi) | Danh mục khách hàng và API Khách hàng 360° trả về 8 chỉ số KPI thực tế từ DB (`PB-20`) |
| **Hợp đồng** | `GET/POST/PUT/DELETE /api/contracts/**`, `.../attachments/**`, `.../submit`, `.../clone` | 6 vai trò (đọc) / `Sales`, `Admin` (ghi) | Quản lý hợp đồng, `CTR-01..06`, mã tăng đơn điệu, gửi duyệt `Idempotency-Key`, nhân bản `Rejected` |
| **Bảng giá Dịch vụ** | `GET /api/price-lists`, `/service-catalog`, `/{id}`, `POST/PUT/DELETE`, `/{id}/submit`, `/{id}/new-version` | 6 vai trò (đọc) / `Sales`, `Admin` (ghi) | Bảng giá theo HĐ/KH (`PRC-01..06`), chống chồng lấn `btree_gist`, duyệt lại `Rejected`, tạo phiên bản `v2+` tự hạ `Superseded` |
| **Sản lượng Thực tế** | `GET /api/actual-volumes`, `/contracts/{id}/suggested-services`, `/{id}`, `POST/PUT/DELETE`, `reconcile`, `reopen-draft`, `lock`, `unlock` | 6 vai trò (đọc) / `Operations` (tạo/sửa/xóa/khóa) / `Accounting` (đối soát) / `Management`, `Admin` (mở khóa) | Ghi nhận sản lượng kỳ `YYYY-MM`, gợi ý đơn giá `Contract > Customer > Catalog`, khóa kỳ `PAY-02` và mở khóa đặc biệt có lý do ≥ 10 ký tự |
| **Loại hồ sơ & Quy trình** | `GET/POST/PUT /api/document-types/**`, `/api/workflow-definitions/**` | 6 vai trò (đọc) / `Admin` (ghi) | Quản lý loại hồ sơ và cấu hình động các bước phê duyệt |
| **Phê duyệt & Tiến độ** | `GET /api/approvals/pending`, `/progress`, `POST .../approve`, `.../reject`, `.../request-revision` | 6 vai trò / Đúng `AssigneeUserId` (`APR-01`) | Hộp duyệt đa chứng từ (`CONTRACT`, `PRICE_LIST`), tiến độ dùng chung đa vòng, khóa `FOR UPDATE` + Outbox nguyên tử |
| **Thông báo Cá nhân** | `GET /api/notifications`, `/unread-count`, `PATCH /{id}/read`, `PATCH /read-all` | Đã đăng nhập (cá nhân) | Chuông & hộp thông báo chống IDOR (`404 NOTIFICATION_NOT_FOUND`), phủ đủ 12 loại sự kiện |
| **Giám sát Outbox** | `GET /api/admin/outbox-events`, `POST /{id}/retry`, `POST /process-now` | Chỉ `Admin` | Giám sát hàng đợi sự kiện (`summary` 4 trạng thái), thử gửi lại sự kiện lỗi (`RETRY_OUTBOX`) và xử lý ngay |
| **Vòng đời & Cảnh báo** | `POST /api/admin/jobs/document-lifecycle/run`, `.../contract-lifecycle/run` | Chỉ `Admin` | Đối soát đồng bộ vòng đời Hợp đồng + Bảng giá và quét cảnh báo sắp hết hạn `30/15/7` ngày chống trùng (`PB-28`) |
| **Nhật ký** | `GET /api/audit-logs` | `Management`, `Admin` | Tra cứu nhật ký append-only với bảng so sánh tiếng Việt Trước/Sau và liên kết mở hồ sơ |

---

## 7. Hướng dẫn Chạy Toàn bộ Bộ Kiểm thử Tự động (330 Tests)

### 1. Chạy Unit Tests & API RFC 7807 Tests (không cần PostgreSQL)
```bash
dotnet test tests/backend/AbcBusinessManagement.UnitTests/AbcBusinessManagement.UnitTests.csproj
dotnet test tests/backend/AbcBusinessManagement.Api.Tests/AbcBusinessManagement.Api.Tests.csproj
```

### 2. Chạy Infrastructure Tests & Integration Tests trên PostgreSQL thật
Cả hai bộ kiểm thử tự ưu tiên biến môi trường `TEST_POSTGRES_CONNECTION` (tạo DB tạm, chạy đủ 5 Migrations và tự xóa sau khi kết thúc; nếu không đặt biến sẽ tự khởi chạy `postgres:17-alpine` bằng Testcontainers qua Docker):

```powershell
# Windows PowerShell (thay Password theo PostgreSQL cục bộ):
$env:TEST_POSTGRES_CONNECTION="Host=localhost;Port=5432;Database=postgres;Username=postgres;Password=postgres"
dotnet test tests/backend/AbcBusinessManagement.Infrastructure.Tests/AbcBusinessManagement.Infrastructure.Tests.csproj
dotnet test tests/backend/AbcBusinessManagement.IntegrationTests/AbcBusinessManagement.IntegrationTests.csproj
```

> **Kiểm chứng nhanh các quy tắc trọng tâm Sprint 05**:
> - **Bảng giá (`PRC-01..06`, `v1 -> Superseded` + cắt `valid_to`, test sớm `PRC-05` & `Task.WhenAll` chống chồng lấn)**: `dotnet test tests/backend/AbcBusinessManagement.IntegrationTests --filter "FullyQualifiedName~Sprint05PriceListsAndActualVolumesTests"`
> - **Ràng buộc `btree_gist` (`23P01`) & 4 Workflows seed**: `dotnet test tests/backend/AbcBusinessManagement.Infrastructure.Tests --filter "FullyQualifiedName~Sprint05"`
> - **Vòng đời đa chứng từ, Cảnh báo `PB-28` chạy lặp không nổ `23505`, Khách hàng 360° & `suggested-services`**: `dotnet test tests/backend/AbcBusinessManagement.IntegrationTests --filter "FullyQualifiedName~Sprint05LifecycleCustomer360AndSuggestedServicesTests"`

### 3. Chạy Kiểm thử & Kiểm tra Build Frontend (23 Tests)
```bash
cd frontend
npm run lint
npm run build
npm test
```

---

## 8. Luồng Trải nghiệm Chính trên Giao diện Web (`1366×768`)

1. **Đăng nhập (`/login`) & Tổng quan công việc (`/`)**: Đăng nhập theo 6 phòng ban; thẻ KPI bấm lọc trực tiếp theo vai trò, bảng hợp đồng gần đây và cột nhắc việc/cảnh báo sắp hết hạn theo lịch Việt Nam `UTC+7`.
2. **Khách hàng 360° (`/customers`, `/customers/:id`)**: Quản lý đối tác (lưu nháp `sessionStorage` + xác nhận hủy) và trang Hồ sơ Khách hàng 360° với 4 chỉ số KPI thực tế từ DB + 3 tab tra cứu trực tiếp (*Hợp đồng*, *Bảng giá*, *Sản lượng thực tế*).
3. **Quản lý Hợp đồng (`/contracts/**`)**: Tạo nháp 2 bước đính kèm tệp, xóa bản nháp `CTR-06`, gửi duyệt `Idempotency-Key`, theo dõi người giữ hồ sơ và `<ApprovalProgressTimeline />` đa vòng.
4. **Bảng giá Dịch vụ (`/price-lists/**`)**: Danh mục đơn giá `VND`, gửi duyệt đa vòng (`PRC-06` sửa trực tiếp bản bị từ chối về `Bản nháp`), tạo phiên bản mới `v2+` kèm bảng **Lịch sử phiên bản** và tự động chuyển `Superseded`.
5. **Sản lượng Thực tế (`/actual-volumes/**`)**: Tự gợi ý dịch vụ từ bảng giá hiệu lực (`HĐ` > `KH`), định dạng số lượng gọn không dư `,000`, thanh tiến trình 3 bước (`Đang nhập liệu` → `Đã đối soát` → `Đã khóa kỳ` xanh chàm Indigo), mở khóa đặc biệt chỉ `Management`/`Admin` (lý do ≥ 10 ký tự) kèm thông báo bất đồng bộ.
6. **Chờ tôi duyệt (`/approvals`) & Thông báo (`/notifications`)**: Hộp duyệt đa chứng từ (`CONTRACT` + `PRICE_LIST`) hiển thị giá trị / số hạng mục giá; chuông `<NotificationBell />` đồng bộ thời gian thực, lọc chưa đọc và chống IDOR.
7. **Nhật ký hệ thống (`/audit-logs`) & Quản trị (`/admin/users`, `/admin/workflows`, `/admin/outbox`)**: Nhật ký tiếng Việt 100% kèm liên kết mở thẳng hồ sơ, quản lý người dùng (lưu nháp modal không lưu mật khẩu), cấu hình quy trình động và kích hoạt đồng bộ *Kiểm tra vòng đời & cảnh báo hết hạn*.
