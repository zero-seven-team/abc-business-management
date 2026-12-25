# Báo cáo Tổng kết Sprint 04 (Sprint 04 Completion Report)
## Dự án: Hệ thống Quản trị Kinh doanh — Công ty ABC Logistics (`ABC Business Management`)

| Thuộc tính | Nội dung chi tiết |
| :--- | :--- |
| **Tên dự án** | Hệ thống Quản trị Kinh doanh — Công ty ABC Logistics (`ABC Business Management`) |
| **Thuộc giai đoạn** | **Sprint 04** (Tiến độ Phê duyệt dùng chung, Vòng đời Hợp đồng tự động `CTR-05/06`, Outbox Pattern & Retry `APR-07`, Thông báo bất đồng bộ, Chuông/Hộp thông báo cá nhân & Gia cố Bảo mật Sprint 01–03) |
| **Hạng mục Product Backlog** | `PB-11` (3 SP), `PB-12` (3 SP), `PB-13` (8 SP), `PB-14` (8 SP), `PB-27` (3 SP) |
| **Điểm độ phức tạp (Story Points)** | **25 SP** *(Lũy kế dự án đến hết Sprint 04: **83 / 172 SP — 48.3%**; **16 / 32 PBs — 50.0%**)* |
| **Tổng khối lượng công việc** | **18 Tasks** (`TASK-56` đến `TASK-73`) — **117 giờ công (117h)** *(kèm 2 PR gia cố kỹ thuật & tinh chỉnh UI E2E `#141`, `#144`)* |
| **Liên kết GitHub Milestone & Issues** | Milestone `#4` (`Sprint 04`), 5 Parent User Story Issues (`#104..#108`) và 18 Task Issues (`#109..#126`) |
| **Người lập báo cáo** | Nguyễn Khả Như (`KN12345N`) — Phân tích Nghiệp vụ (BA) & Quản lý Dự án (PM) |
| **Trạng thái Sprint** | **HOÀN THÀNH 100% (18/18 Tasks — 25/25 Story Points — 244/244 Automated Tests CI Xanh)** |

---

## 1. Mục tiêu Sprint 04 (Sprint Goal)

Sau khi hoàn thiện Động cơ Quy trình Phê duyệt Động 2 tầng ở Sprint 03, **Sprint 04** mở rộng chiều sâu vận hành và tính bền vững kiến trúc của hệ thống qua 5 hạng mục nghiệp vụ (`25 SP`) kết hợp gói kiểm định & gia cố chất lượng Sprint 01–03:

1. **Theo dõi Tiến độ Phê duyệt Dùng chung Đa chứng từ (`PB-11` — 3 SP)**:
   - Xây dựng API dùng chung `GET /api/approvals/progress` (phân tách `completedSteps`, `currentStep`, `remainingSteps`, lịch sử đa vòng `rounds[]` kèm `instanceVersion`) và thành phần Frontend tái sử dụng `<ApprovalProgressTimeline />` phục vụ Hợp đồng (Sprint 04) và sẵn sàng dùng lại cho Bảng giá (Sprint 05), Bảng thanh toán (Sprint 06) và Phụ lục (Sprint 08).
   - Mở rộng `GET /api/contracts` bằng 1 truy vấn theo lô (tránh N+1) để hiển thị người đang giữ hồ sơ ngay dưới trạng thái trên `/contracts`, giữ nguyên 8 cột và `0.00px` tràn ngang ở `1366×768`.
2. **Tự động hóa Vòng đời Hợp đồng & Bảo vệ Xóa (`PB-12` — 3 SP)**:
   - Triển khai `ContractLifecycleService` & `ContractLifecycleBackgroundService` chạy theo lịch Việt Nam (`UTC+7`, `SystemDateTimeProvider`), phủ đủ 3 nhánh `Approved → Active`, `Approved → Expired`, `Active → Expired` (`CTR-05`), dùng khóa giao dịch `pg_try_advisory_xact_lock` và ghi `AuditLog` tác nhân tường minh `SYSTEM | Tác vụ tự động` (hoặc danh tính `Admin` khi kích hoạt thủ công qua `POST /api/admin/jobs/contract-lifecycle/run`).
   - Triển khai `DELETE /api/contracts/{id}` tuân thủ `CTR-06` (chỉ xóa `Draft` chưa có lịch sử phê duyệt, chặn `Active`/trạng thái khác bằng `422 CONTRACT_DELETE_FORBIDDEN`) kết hợp bảng `document_code_sequences` tăng đơn điệu chống tái sử dụng mã hợp đồng sau khi xóa nháp.
3. **Transactional Outbox Pattern & Cô lập Lỗi `APR-07` (`PB-14` — 8 SP)**:
   - Thiết kế bảng `outbox_events` ghi nguyên tử trong cùng transaction DB với mọi sự kiện phê duyệt và vòng đời hợp đồng.
   - Xây dựng `OutboxProcessor` khóa hàng `FOR UPDATE SKIP LOCKED` kèm cơ chế lease chống stale worker, Exponential Backoff (`5s..300s`), dead-letter `Failed`, chốt chặn phát hiện thiếu handler, và bộ API + màn hình quản trị `/admin/outbox` Việt hóa 100% cho phép `Admin` xử lý ngay và thử gửi lại sự kiện lỗi (`RETRY_OUTBOX`).
4. **Dịch vụ Thông báo Bất đồng bộ & Hộp thông báo Cá nhân Chống IDOR (`PB-13` — 8 SP, `PB-27` — 3 SP)**:
   - `NotificationOutboxEventHandler` xử lý đầy đủ 7 loại sự kiện với chỉ mục duy nhất `UNIQUE(dedup_key)` ngăn sinh thông báo trùng khi retry và tách kênh `INotificationDeliveryChannel` để kiểm chứng Fault-Injection `APR-07`.
   - Chuông `<NotificationBell />` trên Header (badge giới hạn `99+`, dropdown 5 mục gần nhất) đồng bộ với trang `/notifications` cho đủ 6 vai trò; API `/api/notifications/**` cô lập tuyệt đối theo `currentUser.UserId` (trả `404 NOTIFICATION_NOT_FOUND` khi truy cập chéo IDOR).
5. **Gói Gia cố Bảo mật, Kiểm thử & Tối ưu Trải nghiệm ERP**:
   - Vá cảnh báo bảo mật NuGet (`Microsoft.Bcl.Cryptography`, gỡ `<NuGetAudit>false</NuGetAudit>` đạt `0 Warning(s)`), thu hồi JWT tức thì khi đổi vai trò/mật khẩu (`401 TOKEN_REVOKED`), bảo vệ Admin cuối cùng (`LAST_ADMIN_LOCK_FORBIDDEN`, `ADMIN_ROLE_CHANGE_FORBIDDEN`), kiểm tra magic bytes & đường dẫn tệp đính kèm an toàn Linux/Windows, nâng cấp `/audit-logs` sang bảng so sánh tiếng Việt trực quan, nâng cấp CI lên `postgres:17-alpine` và kiểm chứng 100% màn hình danh sách đạt `0.00px` tràn ngang tại `1366×768`.

---

## 2. Bảng Theo dõi Trạng thái Hoàn thành 18 Công việc (`TASK-56` .. `TASK-73`)

| Mã Task | GitHub Issue | PR | Tên công việc chi tiết | Phụ trách | Chặng | Giờ ước lượng | Giờ thực tế | Trạng thái | Sản phẩm bàn giao chính (Deliverables) |
| :---: | :---: | :---: | :--- | :--- | :---: | :---: | :---: | :---: | :--- |
| `TASK-56` | `#109` | `#127` | Cập nhật `Sprint_Plan.xlsx` & lập Sprint 04 Backlog (18 tasks), tạo Milestone `#4` & 23 Issues (`#104..#126`) | Trần Ngọc Long (`LONGTRAN2700`) | Chặng 1 | 3h | 3h | **Done** | `docs/planning/Sprint_Plan.xlsx`, Milestone `#4`, Issues `#104..#126` |
| `TASK-57` | `#110` | `#132` | Phân tích nghiệp vụ & chốt Đặc tả và API Contract Sprint 04 (`outbox_events`, `notifications`, 7 sự kiện, `CTR-05/06`, `APR-07`) | Nguyễn Khả Như (`KN12345N`) | Chặng 1 | 6h | 6h | **Done** | `docs/specs/sprint-04-spec.md` |
| `TASK-58` | `#111` | `#133` | Thiết kế sơ đồ Use Case tổng hợp và đặc tả chi tiết `UC-19`..`UC-24` | Nguyễn Khả Như (`KN12345N`) | Chặng 1 | 5h | 5h | **Done** | `docs/uml/use-case-sprint-04.md` |
| `TASK-59` | `#112` | `#131` | Lược đồ `outbox_events`, `notifications`, `document_code_sequences`, Migration Sprint 04, vá NuGet CVE, thu hồi JWT `auth_stamp` & `varchar(200)` | Lê Quang Linh (`linh285`) | Chặng 2 | 7h | 7h | **Done** | Entities, EF Configs, Migration `AddSprint04OutboxAndNotifications`, `JwtAuthenticationExtensions`, `Program.cs` |
| `TASK-60` | `#113` | `#135` | `SystemDateTimeProvider` (`UTC+7`), `DocumentCodeGenerator`, `OutboxService`, `OutboxProcessor` (`SKIP LOCKED`), `OutboxWorkerBackgroundService` & enqueue trong `WorkflowEngineService` | Lê Quang Linh (`linh285`) | Chặng 2 | 9h | 9h | **Done** | `SystemDateTimeProvider`, `OutboxProcessor`, `OutboxService`, `WorkflowEngineService`, `WorkflowDefinitionService` |
| `TASK-61` | `#114` | `#136` | `ContractLifecycleService` (`CTR-05`), `ContractLifecycleBackgroundService`, `NotificationOutboxEventHandler` (7 sự kiện), `InAppNotificationDeliveryChannel` & RFC 7807 Sprint 04 | Lê Quang Linh (`linh285`) | Chặng 2 | 8h | 8h | **Done** | `ContractLifecycleService`, `NotificationOutboxEventHandler`, `AuditLogService`, `UserService`, `GlobalExceptionHandler` |
| `TASK-62` | `#115` | `#130` | Thiết kế UI/UX Design Spec Sprint 04 & khắc phục 4 liên kết ảnh PNG Sprint 01 | Trần Ngọc Long (`LONGTRAN2700`) | Chặng 2 | 5h | 5h | **Done** | `docs/design/sprint-04/UI-UX-Design-Spec-Sprint04.md`, `UI-UX-Design-Spec-PB01.md` |
| `TASK-63` | `#116` | `#134` | Thiết kế bộ 58 Test Cases chi tiết Sprint 04 (`TC-PB11-01`..`TC-SEC-08`, gồm Fault-Injection `APR-07`, IDOR & bảo mật) | Đặng Hữu Phú (`PhuHuuDang`) | Chặng 2 | 6h | 6h | **Done** | `docs/testing/test-cases-sprint-04.md` |
| `TASK-64` | `#117` | `#137` | Vẽ Class Diagram mở rộng & 4 Sequence Diagrams Sprint 04 (`Outbox/Retry`, `Lifecycle`, `Progress`, `Notifications`) | Thạch Ý (`ThachY-23120411`) | Chặng 3 | 5h | 5h | **Done** | `docs/uml/class-sequence-sprint-04.md` |
| `TASK-65` | `#118` | `#138` | Mở rộng `GET /api/contracts` (batch holder), `DELETE /api/contracts/{id}` (`CTR-06`), `GET /api/approvals/progress`, `AdminJobsController` & bảo mật upload tệp | Thạch Ý (`ThachY-23120411`) | Chặng 3 | 7h | 7h | **Done** | `ContractsController`, `ContractService`, `ContractAttachmentService`, `ApprovalsController`, `AdminJobsController` |
| `TASK-66` | `#119` | `#139` | Xây dựng `NotificationService` & `NotificationsController` (`/api/notifications/**`) kiểm soát chống IDOR chặt theo `UserId` | Thạch Ý (`ThachY-23120411`) | Chặng 3 | 7h | 7h | **Done** | `INotificationService`, `NotificationService`, `NotificationsController` |
| `TASK-67` | `#120` | `#140` | Xây dựng `OutboxAdminService` & `OutboxAdminController` (`/api/admin/outbox-events/**`: lọc, retry + AuditLog, process-now) | Thạch Ý (`ThachY-23120411`) | Chặng 3 | 6h | 6h | **Done** | `IOutboxAdminService`, `OutboxAdminService`, `OutboxAdminController` |
| `TASK-68` | `#121` | `#142` | Frontend `<ApprovalProgressTimeline />`, `ContractDetailPage` (xóa bản nháp `CTR-06`, hết lặp `₫ VND`), `ContractsListPage` (holder sub-line & sort), `CustomersPage`, `DashboardPage` & `apiClient` Blob JSON | Trần Ngọc Long (`LONGTRAN2700`) | Chặng 4 | 8h | 8h | **Done** | `ApprovalProgressTimeline.tsx`, nâng cấp 12 tệp Frontend cốt lõi |
| `TASK-69` | `#122` | `#143` | Frontend `<NotificationBell />`, `/notifications`, `/admin/outbox` (100% tiếng Việt), đại tu `/audit-logs` (bảng so sánh tiếng Việt), `UsersAdminPage` & `sprint04Helpers.test.cjs` | Trần Ngọc Long (`LONGTRAN2700`) | Chặng 4 | 10h | 10h | **Done** | `NotificationBell.tsx`, `NotificationsPage.tsx`, `OutboxAdminPage.tsx`, `AuditLogsPage.tsx`, `sprint04Helpers.test.cjs` |
| `TASK-70` | `#123` | `#145` | Bộ kiểm thử tự động Sprint 04 (Unit, RFC 7807, Schema, Integration + Fault-Injection `APR-07`, `SKIP LOCKED`, `CTR-05/06`, Anti-IDOR, `TC-SEC-01..08`) & nâng cấp `ci.yml` (`postgres:17-alpine`) | Đặng Hữu Phú (`PhuHuuDang`) | Chặng 4 | 10h | 10h | **Done** | 4 bộ test Sprint 04, `ApiDatabaseFixture.cs`, `.github/workflows/ci.yml` (244/244 CI Pass) |
| `TASK-71` | `#124` | `#146` | Kiểm thử E2E thực tế 5 kịch bản trên trình duyệt `1366×768` với PostgreSQL 17 thật, xác minh `0.00px` tràn ngang & lập Báo cáo Kiểm thử Sprint 04 | Đặng Hữu Phú (`PhuHuuDang`) | Chặng 5 | 6h | 6h | **Done** | `docs/testing/test-report-sprint-04.md` |
| `TASK-72` | `#125` | Chặng 6 | Cập nhật `README.md`, `Sprint_Plan.xlsx`, đồng bộ `sprint-04-spec.md`, chuẩn hóa metadata báo cáo Sprint 01–03 & lập Báo cáo Tổng kết Sprint 04 | Nguyễn Khả Như (`KN12345N`) | Chặng 6 | 5h | 5h | **Done** | `README.md`, `docs/reports/sprint-04-report.md`, `docs/planning/Sprint_Plan.xlsx`, `docs/specs/sprint-04-spec.md` |
| `TASK-73` | `#126` | Chặng 6 | Chuẩn bị kịch bản Live Demo khép kín Sprint 04 & lập Biên bản Sprint 04 Review & Retrospective (chốt Action Items Sprint 05) | Nguyễn Khả Như (`KN12345N`) | Chặng 6 | 4h | 4h | **Done** | `docs/reports/sprint-04-review-retrospective.md` |
| **Tổng** | **#104..#126** | **20 PRs*** | **Toàn bộ 18 công việc Sprint 04 (`PB-11..14`, `PB-27`) + 2 PR gia cố kỹ thuật & UI E2E (`#141`, `#144`)** | **5 thành viên** | **6 Chặng** | **117h** | **117h** | **100% Done** | **Đầy đủ tài liệu, mã nguồn FE/BE/DB, 244 tests CI xanh** |

*\*Ghi chú: Bên cạnh 18 PR tương ứng 18 Task Sprint 04 (`#127`, `#130..#140`, `#142`, `#143`, `#145`, `#146` và 2 PR Chặng 6), nhóm bổ sung 2 PR gia cố chất lượng sau kiểm định độc lập và kiểm thử E2E là **PR `#141`** (Backend Hardening: `InstanceVersion`, lease guard Outbox, giới hạn 20 tệp đính kèm, `LAST_ADMIN_LOCK_FORBIDDEN`) và **PR `#144`** (tinh chỉnh UI đưa toàn bộ 6 bảng danh sách về `0.00px` tràn ngang tại `1366×768`).*

---

## 3. Thống kê Đóng góp & Khối lượng Công việc theo Thành viên

| STT | Họ và tên thành viên | Tài khoản GitHub | Vai trò đảm nhiệm trong Sprint 04 | Các Task phụ trách | Số lượng Task | Tổng số giờ | Tỷ trọng nỗ lực |
| :-: | :--- | :--- | :--- | :--- | :-: | :-: | :-: |
| 1 | **Trần Ngọc Long** | `LONGTRAN2700` | Lập kế hoạch Sprint 04, UI/UX Spec, `<ApprovalProgressTimeline />`, `<NotificationBell />`, `/notifications`, `/admin/outbox`, đại tu `/audit-logs`, FE tests & gói tinh chỉnh `1366×768` | `TASK-56, 62, 68, 69` | 4 | **26h** | 22.22% |
| 2 | **Thạch Ý** | `ThachY-23120411` | UML Class/Sequence Sprint 04, mở rộng API Hợp đồng (`DELETE CTR-06`, batch holder, upload security), API Tiến độ, Job vòng đời, Thông báo cá nhân chống IDOR & Quản trị Outbox | `TASK-64, 65, 66, 67` | 4 | **25h** | 21.37% |
| 3 | **Lê Quang Linh** | `linh285` | Lược đồ 3 bảng mới (`outbox_events`, `notifications`, `document_code_sequences`), Migration Sprint 04, vá CVE NuGet, thu hồi JWT tức thì, `OutboxProcessor`, `ContractLifecycleService` & `NotificationOutboxEventHandler` | `TASK-59, 60, 61` | 3 | **24h** | 20.51% |
| 4 | **Đặng Hữu Phú** | `PhuHuuDang` | 58 Test Cases Sprint 04, 34 Backend tests mới (gồm Fault-Injection `APR-07`, `SKIP LOCKED`, `CTR-05/06`, Anti-IDOR, `TC-SEC-01..08`), nâng cấp `ci.yml` PG 17, kiểm thử E2E `1366×768` & Báo cáo QA | `TASK-63, 70, 71` | 3 | **22h** | 18.80% |
| 5 | **Nguyễn Khả Như** | `KN12345N` | Đặc tả & API Contract Sprint 04, Use Case UML `UC-19..24`, cập nhật `README.md`, `Sprint_Plan.xlsx`, chuẩn hóa tài liệu kiểm định, Báo cáo Tổng kết & Review/Retrospective | `TASK-57, 58, 72, 73` | 4 | **20h** | 17.09% |
| **Tổng** | **5 thành viên** | `zero-seven-team` | **Nhóm Scrum liên chức năng — phân bổ tải cân bằng** | **`TASK-56` .. `TASK-73`** | **18** | **117h** | **100%** |

---

## 4. Biểu đồ Tiến độ (Sprint Burndown) & So sánh Vận tốc (Sprint 01 – Sprint 04)

### 4.1. Tiến độ Giải quyết Công việc theo 6 Chặng

| Chặng thực hiện | Các Task hoàn thành trong chặng | Số Task | Giờ hoàn thành | Giờ còn lại | Tỷ lệ tích lũy |
| :--- | :--- | :-: | :-: | :-: | :-: |
| **Khởi đầu Sprint 04** | — | 0 | 0h | **117h** | 0.0% |
| **Chặng 1 (Kế hoạch, Đặc tả & Use Case)** | `TASK-56` (3h), `TASK-57` (6h), `TASK-58` (5h) | 3 | 14h | **103h** | 12.0% |
| **Chặng 2 (CSDL, Outbox/Lifecycle Core, UI Spec & Test Cases)** | `TASK-59` (7h), `TASK-60` (9h), `TASK-61` (8h), `TASK-62` (5h), `TASK-63` (6h) | 5 | 35h | **68h** | 41.9% |
| **Chặng 3 (UML Kỹ thuật & RESTful APIs)** | `TASK-64` (5h), `TASK-65` (7h), `TASK-66` (7h), `TASK-67` (6h) | 4 | 25h | **43h** | 63.2% |
| **Chặng 4 (Frontend Timeline/Thông báo/Outbox & Automated Tests)** | `TASK-68` (8h), `TASK-69` (10h), `TASK-70` (10h) | 3 | 28h | **15h** | 87.2% |
| **Chặng 5 (Kiểm thử E2E `1366×768` & Báo cáo QA)** | `TASK-71` (6h) | 1 | 6h | **9h** | 92.3% |
| **Chặng 6 (README, Báo cáo Sprint 04 & Review/Retrospective)** | `TASK-72` (5h), `TASK-73` (4h) | 2 | 9h | **0h** | **100.0%** |

### 4.2. So sánh Chỉ số Vận tốc & Chất lượng Kỹ thuật Lũy kế (Nửa chặng đường Dự án: 4/8 Sprints)

| Chỉ số đo lường | Sprint 01 (`PB-01`) | Sprint 02 (`PB-02..07`) | Sprint 03 (`PB-08..10, 15`) | Sprint 04 (`PB-11..14, 27`) | Lũy kế đến hết Sprint 04 |
| :--- | :-: | :-: | :-: | :-: | :-: |
| **User Stories (PBs) hoàn thành** | 1 PB | 6 PBs | 4 PBs | **5 PBs** | **16 / 32 PBs (50.0%)** |
| **Story Points hoàn thành (Velocity)** | 8 SP | 26 SP | 24 SP | **25 SP** | **83 / 172 SP (48.3%)** |
| **Số lượng Tasks hoàn thành** | 19 / 19 | 18 / 18 | 18 / 18 | **18 / 18** | **73 Tasks (100%)** |
| **Tổng giờ công thực hiện** | 99h | 116h | 115h | **117h** | **447h** |
| **Số kịch bản kiểm thử chi tiết (Test Cases)** | 25 | 50 | 52 | **58** | **185 Test Cases (100% Pass)** |
| **Bài kiểm thử tự động chạy xanh trên CI** | 81 tests | +79 tests | +42 tests | **+42 tests (gồm `APR-07`)** | **244 / 244 tests (100% Pass)** |
| **Cảnh báo biên dịch / Bảo mật NuGet** | 0 | 0 | 6 `NU1903` | **Đã vá sạch (`0 Warning`)** | **`0 Warning, 0 Error`** |
| **Lỗi nghiêm trọng tồn đọng cuối Sprint** | 0 | 0 | 0 | **0** | **0** |

---

## 5. Đánh giá Kiến trúc & Mức độ Sẵn sàng cho Giai đoạn 2 (Sprint 05 – Sprint 08)

Kết thúc Sprint 04 đánh dấu cột mốc **50% số lượng hạng mục (`16/32 PBs`)** và hoàn thiện trọn vẹn toàn bộ nền tảng kỹ thuật dùng chung của hệ thống:

- **Sẵn sàng cho Sprint 05 (`PB-16..PB-20` — Bảng giá dịch vụ & Quản lý Sản lượng)**:
  - Đã có sẵn `document_code_sequences` để sinh mã `BG-YYYY-NNN` tăng đơn điệu không trùng.
  - Đã có sẵn `IDocumentApprovalHandler` + `<ApprovalProgressTimeline />` + `GET /api/approvals/progress` để gắn Bảng giá vào Động cơ Phê duyệt Động mà không cần viết lại lõi Workflow hay Timeline.
  - Đã có sẵn `IDateTimeProvider` (`UTC+7`) và mẫu `ContractLifecycleBackgroundService` để tái sử dụng cho cơ chế tự động hết hiệu lực bảng giá (`PB-17`).
- **Sẵn sàng cho Sprint 07 (`PB-24..PB-28` — Ký điện tử mô phỏng & Cảnh báo sắp hết hạn)**:
  - Hạ tầng **Transactional Outbox Pattern (`IOutboxService`, `OutboxProcessor`, `IOutboxEventHandler`)** và **Thông báo bất đồng bộ (`PB-13`, `PB-27`)** đã kiểm chứng bằng Fault-Injection `APR-07`, cho phép gắn thêm `ESignOutboxEventHandler` và `ExpiryAlertOutboxEventHandler` mà không sửa đổi mã nguồn lõi.
