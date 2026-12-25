# Báo cáo Tổng kết Sprint 03 (Sprint 03 Completion Report)
## Dự án: Hệ thống Quản trị Kinh doanh — Công ty ABC Logistics (`ABC Business Management`)

| Thuộc tính | Nội dung chi tiết |
| :--- | :--- |
| **Tên dự án** | Hệ thống Quản trị Kinh doanh — Công ty ABC Logistics (`ABC Business Management`) |
| **Thuộc giai đoạn** | **Sprint 03** (Động cơ Quy trình Phê duyệt Động 2 tầng, Gửi duyệt chống Double-Submit, Phê duyệt theo ngữ cảnh `APR-01..05` chống Race Condition & Đề xuất phạm vi AI Agent) |
| **Hạng mục Product Backlog** | `PB-08` (8 SP), `PB-09` (5 SP), `PB-10` (8 SP), `PB-15` (3 SP) |
| **Điểm độ phức tạp (Story Points)** | **24 SP** *(Lũy kế dự án đến hết Sprint 03: **58 / 172 SP — 33.7%**)* |
| **Tổng khối lượng công việc** | **18 Tasks** (`TASK-38` đến `TASK-55`) — **115 giờ công (115h)** |
| **Liên kết GitHub Milestone & Issues** | Milestone `#3` (`Sprint 03`), 4 Parent User Story Issues (`#66..#69`) và 18 Task Issues (`#70..#87`) |
| **Người lập báo cáo** | Nguyễn Khả Như (`KN12345N`) — Phân tích Nghiệp vụ (BA) & Quản lý Dự án (PM) |
| **Trạng thái Sprint** | **HOÀN THÀNH 100% (18/18 Tasks — 24/24 Story Points)** |

---

## 1. Mục tiêu Sprint 03 (Sprint Goal)

Sau khi hoàn thiện nền tảng xác thực JWT, phân quyền 6 phòng ban, quản lý khách hàng, chỉnh sửa hợp đồng `CTR-01` và Nhật ký Append-Only ở Sprint 02, **Sprint 03** giải quyết bài toán cốt lõi phức tạp nhất của hệ thống nghiệp vụ:

1. **Động cơ Quy trình Phê duyệt Động 2 Tầng (`PB-08` — 8 SP)**:
   - Thiết kế tách biệt **Tầng Cấu hình** (`document_types`, `workflow_definitions`, `workflow_step_definitions`) và **Tầng Thực thi** (`workflow_instances`, `workflow_step_instances`), loại bỏ hoàn toàn logic `if/else` cứng theo số bước hay loại hồ sơ.
   - Cho phép Quản trị viên thêm/sửa loại hồ sơ, tạo quy trình 1 bước, 2 bước hoặc 3+ bước và kích hoạt phiên bản áp dụng qua giao diện `/admin/workflows` mà không ảnh hưởng các hồ sơ đang chạy dở.
   - Trừu tượng hóa `IDocumentApprovalHandler` (triển khai trước cho `CONTRACT`) sẵn sàng mở rộng tái sử dụng cho Bảng giá (Sprint 05), Bảng thanh toán (Sprint 06) và Phụ lục (Sprint 08).
2. **Gửi duyệt Hợp đồng, Chống Double-Submit & Nhân bản `CTR-04` (`PB-09` — 5 SP)**:
   - Triển khai `POST /api/contracts/{id}/submit` kiểm soát chặt `CTR-02` (Draft/RevisionRequested, khách hàng `Active`, đủ điều khoản và ≥ 1 tệp đính kèm), `CTR-03` (cấm nhảy thẳng sang `Approved`), `CTR-04` (chặn gửi lại hợp đồng `Rejected` và bổ sung `POST /api/contracts/{id}/clone` nhân bản bản nháp mới).
   - Bảo vệ chống gửi duyệt trùng đồng thời nhiều lớp: `Idempotency-Key` (UUID v4 phía client + replay `200 OK`), khóa phiên PostgreSQL `pg_advisory_xact_lock`, và 2 chỉ mục duy nhất một phần (`ux_workflow_instances_active_document`, `ux_workflow_instances_idempotency`).
3. **Phê duyệt / Từ chối / Yêu cầu chỉnh sửa theo Ngữ cảnh & Chống Race Condition (`PB-10` — 8 SP)**:
   - Triển khai hộp việc cá nhân `/approvals` và 3 hành động phê duyệt bảo vệ nghiêm ngặt **`APR-01`** (chỉ đúng `AssigneeUserId` bước hiện tại được xử lý — kiểm chứng thực tế bằng 2 tài khoản Ban Giám đốc `BGD-001` `huy.vo` vs `BGD-002` `lan.nguyen`), **`APR-02`** (cấm nhảy bước/duyệt lại), **`APR-03`** (bắt buộc lý do ≥ 5 ký tự), **`APR-04`** (mở lại `CTR-01` khi yêu cầu sửa và lưu nhiều vòng duyệt), **`APR-05`** (bước cuối tự chuyển `Approved`).
   - Chống race condition bằng giao dịch PostgreSQL + khóa hàng `SELECT id FROM workflow_instances WHERE id = @id FOR UPDATE` + `Version` concurrency token (`409 CONCURRENCY_CONFLICT`), được kiểm chứng bằng 4 kịch bản `Task.WhenAll` trên PostgreSQL thật.
4. **Chuẩn hóa Hệ thống Thiết kế ERP & Xác nhận Phạm vi AI Agent (`PB-15` — 3 SP)**:
   - Hợp nhất gói nâng cấp giao diện ERP Logistics (`AbcBrandMark`, cặp font `Inter` + `JetBrains Mono`, mật độ bảng gọn `1366×768`, Việt hóa đầy đủ nhãn Audit Log Sprint 03).
   - Hoàn thiện tài liệu đề xuất kiến trúc nội bộ `ABC Ops Copilot` (`PB-31`, Sprint 08) và phương án quản lý kho mã nguồn, sẵn sàng xác nhận cùng giảng viên hướng dẫn.

---

## 2. Bảng Theo dõi Trạng thái Hoàn thành 18 Công việc (`TASK-38` .. `TASK-55`)

| Mã Task | GitHub Issue | PR | Tên công việc chi tiết | Phụ trách | Chặng | Giờ ước lượng | Giờ thực tế | Trạng thái | Sản phẩm bàn giao chính (Deliverables) |
| :---: | :---: | :---: | :--- | :--- | :---: | :---: | :---: | :---: | :--- |
| `TASK-38` | `#70` | `#88` | Cập nhật `Sprint_Plan.xlsx` (chốt Sprint 02 + lập Sprint 03 Backlog 18 tasks), tạo Milestone `#3` & 22 Issues (`#66..#87`) | Trần Ngọc Long (`LONGTRAN2700`) | Chặng 1 | 3h | 3h | **Done** | `docs/planning/Sprint_Plan.xlsx`, Milestone `#3`, Issues `#66..#87` |
| `TASK-39` | `#71` | `#93` | Phân tích nghiệp vụ & chốt Đặc tả và API Contract Sprint 03 (5 bảng 2 tầng, 15 mã lỗi RFC 7807) | Nguyễn Khả Như (`KN12345N`) | Chặng 1 | 6h | 6h | **Done** | `docs/specs/sprint-03-spec.md` |
| `TASK-40` | `#72` | `#94` | Thiết kế sơ đồ Use Case Sprint 03 (`UC-12`..`UC-18`) & Đề xuất phạm vi AI Agent (`PB-15`) | Nguyễn Khả Như (`KN12345N`) | Chặng 1 | 5h | 5h | **Done** | `docs/uml/use-case-sprint-03.md`, `docs/specs/ai-agent-scope-proposal.md` |
| `TASK-41` | `#73` | `#90` | Thiết kế Entities & EF Configurations 5 bảng Workflow 2 tầng, Migration Sprint 03 & Seed (`BGD-002`, 4 loại hồ sơ, quy trình 2 bước) | Lê Quang Linh (`linh285`) | Chặng 2 | 8h | 8h | **Done** | 5 Entities, 5 EF Configs, Migration `AddSprint03DynamicWorkflowAndApprovals`, `WorkflowSeedData`, `UserSeedData` |
| `TASK-42` | `#74` | `#91` | Xây dựng lõi `WorkflowEngineService` (idempotency + `pg_advisory_xact_lock`, `FOR UPDATE`, `APR-01..05` & AuditLog) | Lê Quang Linh (`linh285`) | Chặng 2 | 8h | 8h | **Done** | `WorkflowEngineService`, `IWorkflowEngineService`, `IDocumentApprovalHandler`, Workflow DTOs |
| `TASK-43` | `#75` | `#92` | Triển khai `ContractDocumentApprovalHandler` (`CTR-02..04`) & ánh xạ 15 mã lỗi Sprint 03 RFC 7807 | Lê Quang Linh (`linh285`) | Chặng 2 | 5h | 5h | **Done** | `ContractDocumentApprovalHandler`, `GlobalExceptionHandler`, `DependencyInjection` |
| `TASK-44` | `#76` | `#89` | Thiết kế giao diện & lập Đặc tả UI/UX Design Spec Sprint 03 (`/admin/workflows`, `/approvals`, `/contracts/:id`) | Trần Ngọc Long (`LONGTRAN2700`) | Chặng 2 | 5h | 5h | **Done** | `docs/design/sprint-03/UI-UX-Design-Spec-Sprint03.md` |
| `TASK-45` | `#77` | `#101` | Thiết kế bộ 52 Test Cases chi tiết Sprint 03 (`TC-PB08-01`..`TC-PB10-22`, gồm Concurrency & `APR-01`) | Đặng Hữu Phú (`PhuHuuDang`) | Chặng 2 | 6h | 6h | **Done** | `docs/testing/test-cases-sprint-03.md` |
| `TASK-46` | `#78` | `#95` | Vẽ Class Diagram mở rộng, 4 Sequence Diagrams & State Machine Sprint 03 | Thạch Ý (`ThachY-23120411`) | Chặng 3 | 5h | 5h | **Done** | `docs/uml/class-sequence-sprint-03.md` |
| `TASK-47` | `#79` | `#96` | Xây dựng API Cấu hình Loại hồ sơ (`/api/document-types`) & Quy trình Phê duyệt Động (`/api/workflow-definitions`) | Thạch Ý (`ThachY-23120411`) | Chặng 3 | 7h | 7h | **Done** | `DocumentTypesController`, `WorkflowDefinitionsController`, `DocumentTypeService`, `WorkflowDefinitionService` |
| `TASK-48` | `#80` | `#97` | Mở rộng API Hợp đồng: `POST /api/contracts/{id}/submit` (`Idempotency-Key`) & `POST /api/contracts/{id}/clone` (`CTR-04`) | Thạch Ý (`ThachY-23120411`) | Chặng 3 | 7h | 7h | **Done** | `ContractsController`, `ContractService`, `IContractService` |
| `TASK-49` | `#81` | `#98` | Xây dựng `ApprovalsController` (`/pending`, `/instances/{id}`, `/by-document`, `/approve`, `/reject`, `/request-revision`) | Thạch Ý (`ThachY-23120411`) | Chặng 3 | 7h | 7h | **Done** | `ApprovalsController` |
| `TASK-50` | `#82` | `#99` | Frontend `/admin/workflows` (`Step Builder` động), `sprint03Helpers.test.cjs` & hợp nhất gói nâng cấp UI ERP | Trần Ngọc Long (`LONGTRAN2700`) | Chặng 4 | 8h | 8h | **Done** | `WorkflowsAdminPage`, `workflowService`, `workflow.ts`, `AbcBrandMark`, nâng cấp UI toàn hệ thống (24 tệp) |
| `TASK-51` | `#83` | `#100` | Frontend Gửi duyệt (`SubmitContractModal`), Hộp việc `/approvals`, `ApprovalDecisionModal`, nâng cấp `ContractDetailPage`, `Sidebar`, `Dashboard` | Trần Ngọc Long (`LONGTRAN2700`) | Chặng 4 | 10h | 10h | **Done** | `ApprovalsInboxPage`, `SubmitContractModal`, `ApprovalDecisionModal`, `approvalService`, nâng cấp 6 tệp |
| `TASK-52` | `#84` | `#102` | Viết Unit Tests, Schema Tests, PostgreSQL Integration Tests & 4 Concurrency Tests (`Task.WhenAll`) — CI xanh 202/202 | Đặng Hữu Phú (`PhuHuuDang`) | Chặng 4 | 10h | 10h | **Done** | `WorkflowDomainConstantsTests`, `Sprint03ErrorHandlingTests`, `WorkflowSchemaTests`, `WorkflowsAndApprovalsApiTests` |
| `TASK-53` | `#85` | `#103` | Kiểm thử E2E thực tế 5 luồng trên trình duyệt (`1366×768`) với đủ vai trò gồm `BGD-001` & `BGD-002` và lập Báo cáo QA | Đặng Hữu Phú (`PhuHuuDang`) | Chặng 5 | 6h | 6h | **Done** | `docs/testing/test-report-sprint-03.md` |
| `TASK-54` | `#86` | `#128` | Cập nhật `README.md` (7 tài khoản mẫu, API Workflow/Approvals, 202 tests) & lập Báo cáo Tổng kết Sprint 03 | Nguyễn Khả Như (`KN12345N`) | Chặng 6 | 5h | 5h | **Done** | `README.md`, `docs/reports/sprint-03-report.md` |
| `TASK-55` | `#87` | `#129` | Hoàn thiện xác nhận phạm vi AI Agent (`PB-15`), kịch bản Live Demo & Biên bản Sprint 03 Review/Retrospective | Nguyễn Khả Như (`KN12345N`) | Chặng 6 | 4h | 4h | **Done** | `docs/specs/ai-agent-scope-proposal.md`, `docs/reports/sprint-03-review-retrospective.md` |
| **Tổng** | **#66..#87** | **18 PRs** | **Toàn bộ 18 công việc của Sprint 03 (`PB-08..10`, `PB-15`)** | **5 thành viên** | **6 Chặng** | **115h** | **115h** | **100% Done** | **Đầy đủ tài liệu, mã nguồn FE/BE/DB, 202 tests CI xanh** |

---

## 3. Thống kê Đóng góp & Khối lượng Công việc theo Thành viên

| STT | Họ và tên thành viên | Tài khoản GitHub | Vai trò đảm nhiệm trong Sprint 03 | Các Task phụ trách | Số lượng Task | Tổng số giờ | Tỷ trọng nỗ lực |
| :-: | :--- | :--- | :--- | :--- | :-: | :-: | :-: |
| 1 | **Trần Ngọc Long** | `LONGTRAN2700` | Lập kế hoạch Sprint 03, UI/UX Design Spec, Frontend `/admin/workflows`, `/approvals`, `ContractDetailPage` & nâng cấp UI ERP | `TASK-38, 44, 50, 51` | 4 | **26h** | 22.61% |
| 2 | **Thạch Ý** | `ThachY-23120411` | UML Class/Sequence/State Sprint 03, toàn bộ RESTful APIs Cấu hình Quy trình, Gửi duyệt/Nhân bản Hợp đồng & Phê duyệt | `TASK-46, 47, 48, 49` | 4 | **26h** | 22.61% |
| 3 | **Đặng Hữu Phú** | `PhuHuuDang` | 52 Test Cases Sprint 03, 38 bài Backend Unit/Schema/Integration & Concurrency Tests (`Task.WhenAll`), kiểm thử E2E & Báo cáo QA | `TASK-45, 52, 53` | 3 | **22h** | 19.13% |
| 4 | **Lê Quang Linh** | `linh285` | Lược đồ 5 bảng Workflow 2 tầng, Migration & Seed (`BGD-002`), lõi `WorkflowEngineService`, `ContractDocumentApprovalHandler` & 15 mã lỗi RFC 7807 | `TASK-41, 42, 43` | 3 | **21h** | 18.26% |
| 5 | **Nguyễn Khả Như** | `KN12345N` | Đặc tả & API Contract Sprint 03, Use Case UML, Đề xuất & chốt phạm vi AI Agent (`PB-15`), `README.md`, Báo cáo Tổng kết & Review/Retro | `TASK-39, 40, 54, 55` | 4 | **20h** | 17.39% |
| **Tổng** | **5 thành viên** | `zero-seven-team` | **Nhóm Scrum liên chức năng — phân bổ tải cân bằng** | **`TASK-38` .. `TASK-55`** | **18** | **115h** | **100%** |

---

## 4. Biểu đồ Tiến độ (Sprint Burndown) & So sánh Vận tốc (Sprint 01 – Sprint 03)

### 4.1. Tiến độ Giải quyết Công việc theo 6 Chặng

| Chặng thực hiện | Các Task hoàn thành trong chặng | Số Task | Giờ hoàn thành | Giờ còn lại | Tỷ lệ tích lũy |
| :--- | :--- | :-: | :-: | :-: | :-: |
| **Khởi đầu Sprint 03** | — | 0 | 0h | **115h** | 0.0% |
| **Chặng 1 (Kế hoạch, Đặc tả, Use Case & Đề xuất AI)** | `TASK-38` (3h), `TASK-39` (6h), `TASK-40` (5h) | 3 | 14h | **101h** | 12.2% |
| **Chặng 2 (CSDL 2 tầng, Engine, Handler, UI Spec & Test Cases)** | `TASK-41` (8h), `TASK-42` (8h), `TASK-43` (5h), `TASK-44` (5h), `TASK-45` (6h) | 5 | 32h | **69h** | 40.0% |
| **Chặng 3 (UML Kỹ thuật & RESTful APIs)** | `TASK-46` (5h), `TASK-47` (7h), `TASK-48` (7h), `TASK-49` (7h) | 4 | 26h | **43h** | 62.6% |
| **Chặng 4 (Frontend Workflow/Approvals, ERP UI & Concurrency Tests)** | `TASK-50` (8h), `TASK-51` (10h), `TASK-52` (10h) | 3 | 28h | **15h** | 87.0% |
| **Chặng 5 (Kiểm thử E2E Trình duyệt & Báo cáo QA)** | `TASK-53` (6h) | 1 | 6h | **9h** | 92.2% |
| **Chặng 6 (README, Báo cáo Sprint 03, AI Agent & Review/Retro)** | `TASK-54` (5h), `TASK-55` (4h) | 2 | 9h | **0h** | **100.0%** |

### 4.2. So sánh Chỉ số Vận tốc & Chất lượng Kỹ thuật Lũy kế

| Chỉ số đo lường | Sprint 01 (`PB-01`) | Sprint 02 (`PB-02..07`) | Sprint 03 (`PB-08..10, 15`) | Lũy kế đến hết Sprint 03 |
| :--- | :-: | :-: | :-: | :-: |
| **User Stories (PBs) hoàn thành** | 1 PB | 6 PBs | **4 PBs** | **11 / 32 PBs (34.4%)** |
| **Story Points hoàn thành (Velocity)** | 8 SP | 26 SP | **24 SP** | **58 / 172 SP (33.7%)** |
| **Số lượng Tasks hoàn thành** | 19 / 19 | 18 / 18 | **18 / 18** | **55 Tasks (100%)** |
| **Tổng giờ công thực hiện** | 99h | 116h | **115h** | **330h** |
| **Số kịch bản kiểm thử chi tiết (Test Cases)** | 25 | 50 | **52** | **127 Test Cases (100% Pass)** |
| **Bài kiểm thử tự động chạy xanh trên CI** | 81 tests | +79 tests | **+42 tests (gồm 4 Concurrency)** | **202 / 202 tests (100% Pass)** |
| **Lỗi nghiêm trọng tồn đọng cuối Sprint** | 0 | 0 | **0** | **0** |

---

## 5. Đánh giá Tuân thủ Kiến trúc & Rủi ro Kiểm soát

- **Đạt 100% tiêu chí nâng cao của đề bài**:
  - Chống double-submit bằng `Idempotency-Key` + `pg_advisory_xact_lock` + partial unique indexes PostgreSQL.
  - Chống race condition bằng khóa hàng `FOR UPDATE` + `Version` optimistic concurrency token.
  - Bảo vệ phân quyền ngữ cảnh `APR-01` chặt chẽ (chứng minh bằng tài khoản đối chứng `BGD-002` `lan.nguyen` ở cả tầng API và giao diện Web).
- **Mức độ sẵn sàng cho Sprint 04**:
  - Nền tảng `WorkflowEngineService` và `IDocumentApprovalHandler` đã sẵn sàng để Sprint 04 tích hợp **Outbox Pattern (`PB-14`)**, **Thông báo bất đồng bộ (`PB-13`, `PB-27`)**, **Timeline dùng chung (`PB-11`)** và **Tác vụ định kỳ tự động chuyển `Approved → Active → Expired` (`PB-12`)**.
