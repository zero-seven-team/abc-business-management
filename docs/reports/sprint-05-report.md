# Báo cáo Tổng kết Sprint 05 (Sprint 05 Completion Report)
## Dự án: Hệ thống Quản trị Kinh doanh — Công ty ABC Logistics (`ABC Business Management`)

| Thuộc tính | Nội dung chi tiết |
| :--- | :--- |
| **Tên dự án** | Hệ thống Quản trị Kinh doanh — Công ty ABC Logistics (`ABC Business Management`) |
| **Thuộc giai đoạn** | **Sprint 05** (Bảng giá Dịch vụ & Quản lý Phiên bản `PRC-01..06`, Sản lượng Thực tế & Khóa kỳ `PAY-02`, Khách hàng 360° & Cảnh báo Sắp hết hạn Tự động `30/15/7` ngày `PB-28`) |
| **Hạng mục Product Backlog** | `PB-16` (8 SP), `PB-17` (5 SP), `PB-18` (5 SP), `PB-19` (5 SP), `PB-20` (3 SP), `PB-28` (3 SP) |
| **Điểm độ phức tạp (Story Points)** | **29 SP** *(Lũy kế dự án đến hết Sprint 05: **112 / 172 SP — 65.1%**; **22 / 32 PBs — 68.8%**)* |
| **Tổng khối lượng công việc** | **18 Tasks** (`TASK-74` đến `TASK-91`) — **117 giờ công (117h)** *(kèm 2 PR khắc phục/tinh chỉnh chất lượng `#181`, `#189`)* |
| **Liên kết GitHub Milestone & Issues** | Milestone `#5` (`Sprint 05`), 6 Parent User Story Issues (`#149..#154`) và 18 Task Issues (`#155..#172`) |
| **Người lập báo cáo** | Nguyễn Khả Như (`KN12345N`) — Phân tích Nghiệp vụ (BA) & Quản lý Dự án (PM) |
| **Trạng thái Sprint** | **HOÀN THÀNH 100% (18/18 Tasks — 29/29 Story Points — 330/330 Automated Tests CI Xanh)** |

---

## 1. Mục tiêu Sprint 05 & Bối cảnh Backlog Refinement (7 Sprints)

Đầu Sprint 05, dựa trên nền tảng đa chứng từ hoàn thiện ở Sprint 01–04 (`IDocumentApprovalHandler`, `WorkflowEngineService`, `document_code_sequences`, `OutboxProcessor`, `NotificationService`, `IDateTimeProvider` `UTC+7`), nhóm thực hiện **Product Backlog Refinement** tái cấu trúc phần còn lại thành lộ trình **7 Sprints phát triển + 1 Giai đoạn Tổng duyệt & Bảo vệ** (bảo toàn 100% `32/32 PB = 172 SP`), đồng thời hoàn thành trọn vẹn **6 hạng mục (`29 SP`)** của Sprint 05:

1. **Quản lý Bảng giá Dịch vụ & Phiên bản (`PB-16` — 8 SP, `PB-17` — 5 SP)**:
   - Thiết kế 2 bảng `price_lists` và `price_list_items` (khóa thống nhất tiền tệ `VND`, danh mục 4 nhóm dịch vụ & 5 đơn vị đo chuẩn ABC Logistics), mã tự sinh `BG-YYYY-NNN` qua `document_code_sequences`.
   - Bảo vệ chống chồng lấn thời gian hiệu lực `PRC-03` bằng 2 lớp chặt chẽ: khóa `pg_advisory_xact_lock` theo phạm vi `(customerId, contractId ?? Empty, serviceCategory)` kết hợp ràng buộc cứng PostgreSQL `btree_gist` (`ex_price_lists_no_overlapping_effective WHERE (status = 'Effective')`).
   - Tích hợp trọn vẹn quy trình phê duyệt động `PRICE_LIST` (`PriceListDocumentApprovalHandler`), cho phép chỉnh sửa & gửi duyệt lại khi bị từ chối (`PRC-06`: `Rejected → Draft`), quản lý nhiều phiên bản (`PRC-04`) hạ bản cũ bằng `ExecuteUpdateAsync` kèm tự cắt gọn `v1.valid_to = v2.valid_from - 1` để bảo toàn giá lịch sử tính cước ở Sprint 06, và chặn sửa/xóa bảng giá đã dùng tính phí (`PRC-05`: `422 PRICE_LIST_BILLING_LOCKED`).
2. **Quản lý Sản lượng Thực tế & Khóa kỳ (`PB-18` — 5 SP, `PB-19` — 5 SP)**:
   - Thiết kế 2 bảng `actual_volume_records` (`UNIQUE(contract_id, billing_period)`) và `actual_volume_items` (`SL-YYYY-NNN`, `numeric(18,3)`).
   - Cung cấp API gợi ý dịch vụ `GET /api/actual-volumes/contracts/{contractId}/suggested-services` áp dụng nghiêm ngặt quy tắc ưu tiên **`Contract > Customer > Catalog`** theo `asOfDate`.
   - Quản trị chu trình **`Draft → Reconciled → Locked`** (`PAY-02`) bằng khóa hàng `FOR UPDATE` + `RowVersion`, hỗ trợ chốt sổ kỳ cuối khi hợp đồng vừa hết hạn, và cơ chế **mở khóa kỳ đặc biệt** chỉ `Management`/`Admin` (bắt buộc lý do ≥ 10 ký tự, reset cờ đối soát/khóa, ghi `AuditLog` `UNLOCK_PERIOD`, phát thông báo Outbox `actual_volume.unlocked` cho Phòng Khai thác).
3. **Tra cứu Khách hàng 360° (`PB-20` — 3 SP)**:
   - Xây dựng `GET /api/customers/{id}/overview` (8 chỉ số KPI trực tiếp từ PostgreSQL) và trang `/customers/:id` với 4 thẻ KPI thật + 3 tab tra cứu liên kết trực tiếp (*Hợp đồng*, *Bảng giá*, *Sản lượng thực tế*) kèm nhãn cảnh báo sắp hết hạn.
4. **Cảnh báo Sắp hết hạn Tự động `30 / 15 / 7` ngày (`PB-28` — 3 SP)**:
   - Xây dựng `IDocumentLifecycleService` (`DocumentLifecycleService`) điều phối thống nhất vòng đời Hợp đồng + Bảng giá + quét cảnh báo sắp hết hạn theo 3 mốc `30 / 15 / 7` ngày (`Info` / `Warning` / `Danger`) mà không phá vỡ constructor 6 tham số của `ContractLifecycleService` cũ.
   - Chặn triệt để lỗi `23505` khi chạy lặp bằng cơ chế truy vấn batch khóa `idempotency_key` trong `outbox_events` và phân tách `DocumentLifecycleNotificationOutboxEventHandler` độc lập theo nguyên tắc Open/Closed.

---

## 2. Bảng Theo dõi Trạng thái Hoàn thành 18 Công việc (`TASK-74` .. `TASK-91`)

| Mã Task | GitHub Issue | PR | Tên công việc chi tiết | Phụ trách | Chặng | Giờ ước lượng | Giờ thực tế | Trạng thái | Sản phẩm bàn giao chính (Deliverables) |
| :---: | :---: | :---: | :--- | :--- | :---: | :---: | :---: | :---: | :--- |
| `TASK-74` | `#155` | `#173` | Cập nhật `Sprint_Plan.xlsx` (Refinement 7 Sprints & 18 tasks S05) + lộ trình `README.md`, tạo Milestone `#5` & 24 Issues (`#149..#172`) | Trần Ngọc Long (`LONGTRAN2700`) | Chặng 1 | 3h | 3h | **Done** | `docs/planning/Sprint_Plan.xlsx`, `README.md`, Milestone `#5` |
| `TASK-75` | `#156` | `#175` | Soạn Đặc tả Nghiệp vụ & API Contract Sprint 05 (`PRC-01..06`, `PAY-02`, `PB-28`, 4 bảng mới, 17 mã lỗi RFC 7807) | Nguyễn Khả Như (`KN12345N`) | Chặng 1 | 6h | 6h | **Done** | `docs/specs/sprint-05-spec.md` |
| `TASK-76` | `#157` | `#176` | Thiết kế sơ đồ Use Case tổng hợp và đặc tả chi tiết `UC-25`..`UC-32` | Nguyễn Khả Như (`KN12345N`) | Chặng 1 | 5h | 5h | **Done** | `docs/uml/use-case-sprint-05.md` |
| `TASK-77` | `#158` | `#177` | 4 bảng mới, EF Configs, Migration `AddSprint05PriceListsAndActualVolumes` (`btree_gist`), seed 3 Workflows mặc định & cấu hình `ExpiryAlerts` | Lê Quang Linh (`linh285`) | Chặng 2 | 8h | 8h | **Done** | Entities, Configurations, Migration S05, `WorkflowSeedData`, `Program.cs` |
| `TASK-78` | `#159` | `#178` | `PriceListService` (`PRC-01..06`), `PriceListOverlapHelper`, `PriceListDocumentApprovalHandler`, 17 RFC 7807 & `PriceListsController` | Lê Quang Linh (`linh285`) | Chặng 2 | 10h | 10h | **Done** | `PriceListService`, `PriceListOverlapHelper`, `PriceListsController`, `GlobalExceptionHandler` |
| `TASK-79` | `#160` | `#179` | `ActualVolumeService` (`PAY-02`, `FOR UPDATE`, `Unlock`), `ActualVolumeNotificationOutboxEventHandler` & `ActualVolumesController` | Lê Quang Linh (`linh285`) | Chặng 2 | 9h | 9h | **Done** | `ActualVolumeService`, `ActualVolumeNotificationOutboxEventHandler`, `ActualVolumesController` |
| `TASK-80` | `#161` | `#174` | Thiết kế Figma & tài liệu UI/UX Design Spec Sprint 05 (Bảng giá, Sản lượng, Khách hàng 360°, Sidebar tối ưu) | Trần Ngọc Long (`LONGTRAN2700`) | Chặng 2 | 5h | 5h | **Done** | `docs/design/sprint-05/UI-UX-Design-Spec-Sprint05.md` |
| `TASK-81` | `#162` | `#182` | Thiết kế bộ 62 Test Cases chi tiết Sprint 05 (`TC-PB16-01`..`TC-UI-06`, gồm `btree_gist`, `PRC-05`, `Task.WhenAll`, `PB-28`) | Đặng Hữu Phú (`PhuHuuDang`) | Chặng 2 | 6h | 6h | **Done** | `docs/testing/test-cases-sprint-05.md` |
| `TASK-85` | `#166` | `#180` | Frontend Bảng giá & Sản lượng thực tế, `SubmitDocumentModal`, `ApprovalDecisionModal` (`PRC-06`), 4 Badge variants, Sidebar tối ưu, `ApprovalsInboxPage` & `AuditLogsPage` | Trần Ngọc Long (`LONGTRAN2700`) | Chặng 3A | 11h | 11h | **Done** | 22 tệp Frontend phân hệ Bảng giá, Sản lượng & đồng bộ hệ thống |
| `TASK-87` | `#168` | `#183` | Bộ kiểm thử lõi Unit, RFC 7807, Schema `btree_gist`/4 Workflows & Integration (`PRC-01..06`, `PAY-02`, 2 bài `Task.WhenAll`) | Đặng Hữu Phú (`PhuHuuDang`) | Chặng 3A | 6h | 6h | **Done** | 4 tệp kiểm thử lõi Sprint 05 (phát hiện & vá lỗi `UpdateAsync` qua PR `#181`) |
| `TASK-82` | `#163` | `#184` | Vẽ Class Diagram mở rộng & 4 Sequence Diagrams Sprint 05 (`PRC-03/04`, `PRC-06`, `PAY-02`, `PB-28`) | Thạch Ý (`ThachY-23120411`) | Chặng 3B | 5h | 5h | **Done** | `docs/uml/class-sequence-sprint-05.md` |
| `TASK-83` | `#164` | `#185` | `IDocumentLifecycleService`/`DocumentLifecycleService` (HĐ + Bảng giá + `ExpiryAlertScanner` `30/15/7` chống `23505`), `DocumentLifecycleNotificationOutboxEventHandler` & `AdminJobsController` | Thạch Ý (`ThachY-23120411`) | Chặng 3B | 8h | 8h | **Done** | 8 tệp Backend vòng đời đa chứng từ & cảnh báo hết hạn |
| `TASK-84` | `#165` | `#186` | API Khách hàng 360° `GET /api/customers/{id}/overview` (8 KPI thật) & `GET /api/actual-volumes/contracts/{contractId}/suggested-services` (`Contract > Customer`) | Thạch Ý (`ThachY-23120411`) | Chặng 3B | 6h | 6h | **Done** | 8 tệp Backend Khách hàng 360° & Gợi ý dịch vụ |
| `TASK-86` | `#167` | `#187` | Frontend Khách hàng 360° (`/customers/:id`), nối `suggested-services`, nâng cấp `/admin/outbox`, `sessionStorage` modal KH/User & `sprint05Helpers.test.cjs` | Trần Ngọc Long (`LONGTRAN2700`) | Chặng 4 | 9h | 9h | **Done** | `CustomerDetailPage.tsx`, nâng cấp 11 tệp FE, `sprint05Helpers.test.cjs` |
| `TASK-88` | `#169` | `#188` | Bộ kiểm thử hoàn thiện Sprint 05 (`DocumentLifecycleService`, `PB-28` chạy lặp không nổ `23505`, Customer 360°, `suggested-services` → **330/330 CI Pass**) | Đặng Hữu Phú (`PhuHuuDang`) | Chặng 4 | 4h | 4h | **Done** | 3 tệp test hoàn thiện (`+55` Backend tests, nâng tổng CI lên `330`) |
| `TASK-89` | `#170` | Chặng 5 | Kiểm thử E2E trực tiếp 4 luồng trên 6 vai trò ở `1366×768` (`0.00px` tràn ngang toàn bộ 13 tuyến, Sidebar Admin `453/557px`) & lập Báo cáo Kiểm thử | Đặng Hữu Phú (`PhuHuuDang`) | Chặng 5 | 7h | 7h | **Done** | `docs/testing/test-report-sprint-05.md` (+ PR tinh chỉnh E2E `#189`) |
| `TASK-90` | `#171` | Chặng 6 | Cập nhật `README.md`, `Sprint_Plan.xlsx` & lập Báo cáo Tổng kết Sprint 05 | Nguyễn Khả Như (`KN12345N`) | Chặng 6 | 5h | 5h | **Done** | `README.md`, `docs/planning/Sprint_Plan.xlsx`, `docs/reports/sprint-05-report.md` |
| `TASK-91` | `#172` | Chặng 6 | Lập kịch bản Live Demo khép kín Sprint 05 & Biên bản Review/Retrospective chuẩn bị Sprint 06 (`27 SP`) | Nguyễn Khả Như (`KN12345N`) | Chặng 6 | 4h | 4h | **Done** | `docs/reports/sprint-05-review-retrospective.md` |
| **Tổng** | **#149..#172** | **20 PRs*** | **Toàn bộ 18 công việc Sprint 05 (`PB-16..20`, `PB-28`) + 2 PR vá lỗi & tinh chỉnh E2E (`#181`, `#189`)** | **5 thành viên** | **6 Chặng** | **117h** | **117h** | **100% Done** | **Đầy đủ tài liệu, mã nguồn FE/BE/DB, 330 tests CI xanh** |

*\*Ghi chú: Bên cạnh 18 PR của 18 Task Sprint 05, nhóm mở thêm 2 PR chất lượng là **PR `#181`** (vá lỗi EF Core ChangeTracker khi cập nhật `Items` sau `ExecuteDeleteAsync` được phát hiện bởi `TASK-87`) và **PR `#189`** (tinh chỉnh 3 điểm P2 từ E2E đưa bảng `/customers` về `0.00px` tràn ngang, bổ sung `aria-label` và chuẩn hóa dấu chấm thông báo).*

---

## 3. Thống kê Đóng góp & Khối lượng Công việc theo Thành viên

| STT | Họ và tên thành viên | Tài khoản GitHub | Vai trò đảm nhiệm trong Sprint 05 | Các Task phụ trách | Số lượng Task | Tổng số giờ | Tỷ trọng nỗ lực |
| :-: | :--- | :--- | :--- | :--- | :-: | :-: | :-: |
| 1 | **Trần Ngọc Long** | `LONGTRAN2700` | Lập kế hoạch Refinement 7 Sprints, UI/UX Spec S05, Frontend Bảng giá, Sản lượng, Khách hàng 360°, `/admin/outbox`, `sessionStorage` modal & FE tests | `TASK-74, 80, 85, 86` | 4 | **28h** | 23.93% |
| 2 | **Lê Quang Linh** | `linh285` | Lược đồ 4 bảng mới + Migration `btree_gist` + Seed 3 Workflows, `PriceListService`/`PriceListsController`, `ActualVolumeService`/`ActualVolumesController` & 17 RFC 7807 | `TASK-77, 78, 79` | 3 | **27h** | 23.08% |
| 3 | **Đặng Hữu Phú** | `PhuHuuDang` | 62 Test Cases Sprint 05, 81 Backend tests mới (`btree_gist`, 2 bài `Task.WhenAll`, `PRC-05`, `PB-28` idempotent, 360°), E2E 6 vai trò `1366×768` & Báo cáo QA | `TASK-81, 87, 88, 89` | 4 | **23h** | 19.66% |
| 4 | **Nguyễn Khả Như** | `KN12345N` | Đặc tả & API Contract Sprint 05, Use Case UML `UC-25..32`, cập nhật `README.md`, `Sprint_Plan.xlsx`, Báo cáo Tổng kết & Review/Retrospective | `TASK-75, 76, 90, 91` | 4 | **20h** | 17.09% |
| 5 | **Thạch Ý** | `ThachY-23120411` | UML Class/Sequence Sprint 05, `DocumentLifecycleService` + `ExpiryAlertScanner` (`PB-28`) + Handler thông báo độc lập, API Khách hàng 360° & `suggested-services` | `TASK-82, 83, 84` | 3 | **19h** | 16.24% |
| **Tổng** | **5 thành viên** | `zero-seven-team` | **Nhóm Scrum liên chức năng — phân bổ song song không nghẽn đường găng** | **`TASK-74` .. `TASK-91`** | **18** | **117h** | **100%** |

---

## 4. Biểu đồ Tiến độ (Sprint Burndown) & So sánh Vận tốc (Sprint 01 – Sprint 05)

### 4.1. Tiến độ Giải quyết Công việc theo 6 Chặng

| Chặng thực hiện | Các Task hoàn thành trong chặng | Số Task | Giờ hoàn thành | Giờ còn lại | Tỷ lệ tích lũy |
| :--- | :--- | :-: | :-: | :-: | :-: |
| **Khởi đầu Sprint 05** | — | 0 | 0h | **117h** | 0.0% |
| **Chặng 1 (Kế hoạch, Đặc tả & Use Case)** | `TASK-74` (3h), `TASK-75` (6h), `TASK-76` (5h) | 3 | 14h | **103h** | 12.0% |
| **Chặng 2 (CSDL, Core Services + Controllers, UI Spec & Test Cases)** | `TASK-77` (8h), `TASK-78` (10h), `TASK-79` (9h), `TASK-80` (5h), `TASK-81` (6h) | 5 | 38h | **65h** | 44.4% |
| **Chặng 3A & 3B (FE Lõi, Tests Lõi, UML, Lifecycle PB-28 & Customer 360° API)** | `TASK-85` (11h), `TASK-87` (6h), `TASK-82` (5h), `TASK-83` (8h), `TASK-84` (6h) | 5 | 36h | **29h** | 75.2% |
| **Chặng 4 (FE Khách hàng 360°/PB-28 & Tests hoàn thiện 330 tests)** | `TASK-86` (9h), `TASK-88` (4h) | 2 | 13h | **16h** | 86.3% |
| **Chặng 5 (Kiểm thử E2E `1366×768` & Báo cáo QA)** | `TASK-89` (7h) | 1 | 7h | **9h** | 92.3% |
| **Chặng 6 (README, Sprint_Plan, Báo cáo & Review/Retrospective)** | `TASK-90` (5h), `TASK-91` (4h) | 2 | 9h | **0h** | **100.0%** |

### 4.2. So sánh Chỉ số Vận tốc & Chất lượng Kỹ thuật Lũy kế (5 / 7 Sprints)

| Chỉ số đo lường | Sprint 01 | Sprint 02 | Sprint 03 | Sprint 04 | **Sprint 05** | **Lũy kế đến hết Sprint 05** |
| :--- | :-: | :-: | :-: | :-: | :-: | :-: |
| **User Stories (PBs) hoàn thành** | 1 PB | 6 PBs | 4 PBs | 5 PBs | **6 PBs** | **22 / 32 PBs (68.8%)** |
| **Story Points hoàn thành (Velocity)** | 8 SP | 26 SP | 24 SP | 25 SP | **29 SP** | **112 / 172 SP (65.1%)** |
| **Số lượng Tasks hoàn thành** | 19 / 19 | 18 / 18 | 18 / 18 | 18 / 18 | **18 / 18** | **91 Tasks (100%)** |
| **Tổng giờ công thực hiện** | 99h | 116h | 115h | 117h | **117h** | **564h** |
| **Kiểm thử tự động CI (Pass)** | 19 | 96 | 202 | 244 | **330** (`+86`) | **330 / 330 (100% Pass, 0 Warning)** |
| **Độ tràn ngang UI tại `1366×768`** | — | — | — | `0.00px` | **`0.00px` (13/13 tuyến)** | **Đạt chuẩn 100%** |

---

## 5. Điểm Nổi bật về Kiến trúc & Mức độ Sẵn sàng cho Sprint 06 (`27 SP`)

1. **Nền tảng Dữ liệu & Phiên bản đã sẵn sàng cho Engine Tính cước (`PB-21`, `PB-22`) và Phụ lục Hợp đồng (`PB-29`, `PB-30`) ở Sprint 06**:
   - Bảng `price_lists` đã chuẩn bị sẵn cột `applied_addendum_id` và `is_referenced_by_billing` (`PRC-05`), đồng thời tự động cắt gọn `v1.valid_to = v2.valid_from - 1` khi `v2` có hiệu lực — giúp Engine tính cước Sprint 06 tra đúng đơn giá lịch sử của kỳ tháng trước mà không bị chồng lấn.
   - Bảng `actual_volume_records` đã chuẩn bị sẵn cột `is_billed` và chu trình `Locked` (`PAY-02`) làm nguồn dữ liệu đầu vào bất biến cho Bảng thanh toán.
   - 2 quy trình phê duyệt mặc định cho `PAYMENT_STATEMENT` (`BTT`) và `ADDENDUM` (`PL`) đã được nạp sẵn từ Migration Sprint 05, giúp Sprint 06 nối thẳng vào `WorkflowEngineService` mà không cần sửa lõi động cơ phê duyệt.
2. **Đường găng Song song không Chờ đợi**: Việc phân chia rõ ranh giới tệp (`0` xung đột giữa 5 thành viên) giúp toàn bộ 18 Task Sprint 05 merge gọn gàng, duy trì CI xanh liên tục với `0 Warning(s)` và `0 Error(s)`.
