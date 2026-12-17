# Báo cáo Kết quả Kiểm thử Hệ thống & Nghiệm thu End-to-End (Test Execution Report)
## Hạng mục: Sprint 03 — `PB-08`, `PB-09`, `PB-10` (Dynamic Workflow 2 Tầng, Gửi duyệt & Phê duyệt Hợp đồng)

| Thuộc tính | Nội dung chi tiết |
| :--- | :--- |
| **Phạm vi Product Backlog** | `PB-08` (Loại hồ sơ & Quy trình Phê duyệt Động 2 tầng — 8 SP), `PB-09` (Gửi duyệt, Chống Double-Submit & Nhân bản `CTR-02..04` — 5 SP), `PB-10` (Phê duyệt/Từ chối/Yêu cầu chỉnh sửa theo ngữ cảnh `APR-01..05` & Chống Race Condition — 8 SP) — **21 SP Kỹ thuật** (+ `PB-15` 3 SP phân tích phạm vi AI Agent) |
| **Thuộc Sprint** | `Sprint 03` (Milestone `#3`) |
| **Mã công việc (Task)** | `TASK-53` — Kiểm thử End-to-End (E2E) toàn luồng Sprint 03 và lập Báo cáo Kiểm thử |
| **Liên kết GitHub Issues** | Issues `#66..#68` (`PB-08..PB-10`), `#77` (`TASK-45`), `#84` (`TASK-52`), `#85` (`TASK-53`) |
| **Người thực hiện** | Đặng Hữu Phú (`PhuHuuDang`) — Đảm bảo Chất lượng & Kiểm thử (QA/QC) |
| **Tài liệu đối chiếu** | `docs/specs/sprint-03-spec.md`, `docs/design/sprint-03/UI-UX-Design-Spec-Sprint03.md`, `docs/testing/test-cases-sprint-03.md` |
| **Kết luận nghiệm thu QA** | **ĐẠT (PASSED — Sẵn sàng nghiệm thu Sprint 03 Review)** |

---

## 1. Mục tiêu & Phạm vi Kiểm thử Sprint 03

Báo cáo tổng hợp toàn bộ kết quả kiểm thử tự động đa tầng (Unit, API Error Contract, PostgreSQL Schema, Integration, Concurrency) và kiểm thử End-to-End (E2E) trực tiếp trên giao diện Web React + .NET 10 Web API + PostgreSQL thật cho Sprint 03, đồng thời xác nhận không phát sinh lỗi hồi quy trên nền tảng Sprint 01–02 (`PB-01..PB-07`):

1. **Kiểm thử Đơn vị & Quy tắc Miền (`UnitTests` & `frontend/tests`)**:
   - Xác minh các hằng số `DocumentTypeCodes`, `WorkflowInstanceStatuses`, `WorkflowStepStatuses`, `AuditActionConstants` Sprint 03, quy tắc chỉnh sửa/bất biến `CTR-01`/`CTR-04`, cùng các hàm chuẩn hóa/kiểm tra `Step Builder`, lý do bắt buộc `APR-03` (`>= 5` ký tự) và bảng nhãn tiếng Việt trên Frontend.
2. **Kiểm thử Chuẩn hóa Mã lỗi RFC 7807 (`Api.Tests`)**:
   - Xác minh toàn bộ **15 mã lỗi Sprint 03** trên `GlobalExceptionHandler` (`403 APPROVAL_NOT_ASSIGNEE`, `404 DOCUMENT_TYPE_NOT_FOUND`, `404 WORKFLOW_DEFINITION_NOT_FOUND`, `404 WORKFLOW_INSTANCE_NOT_FOUND`, `409 DOCUMENT_TYPE_CODE_EXISTS`, `409 WORKFLOW_ALREADY_IN_PROGRESS`, `409 APPROVAL_STEP_NOT_ACTIONABLE`, `409 CONCURRENCY_CONFLICT`, `422 INVALID_WORKFLOW_STEPS`, `422 INVALID_STEP_ASSIGNEE`, `422 CONTRACT_SUBMIT_FORBIDDEN`, `422 CONTRACT_ATTACHMENT_REQUIRED`, `422 CONTRACT_REJECTED_IMMUTABLE`, `422 CONTRACT_CLONE_FORBIDDEN`, `422 COMMENT_REQUIRED`) cùng thông điệp lỗi theo trường (`errors`).
3. **Kiểm thử Lược đồ & Chỉ mục Ràng buộc PostgreSQL (`Infrastructure.Tests`)**:
   - Xác minh Migration `20261215122726_AddSprint03DynamicWorkflowAndApprovals` khởi tạo đầy đủ 5 bảng Workflow 2 tầng, 4 loại hồ sơ mẫu, quy trình mặc định 2 bước (`Legal` → `Management`) và tài khoản Ban Giám đốc thứ 2 (`BGD-002` / `lan.nguyen`).
   - Xác minh trực tiếp 3 chỉ mục duy nhất một phần (partial unique indexes): `ux_workflow_definitions_active_doc_type`, `ux_workflow_instances_active_document` và `ux_workflow_instances_idempotency`.
4. **Kiểm thử Tích hợp API, Phân quyền Ngữ cảnh & Đồng thời (`IntegrationTests` — `AI-S02-04`)**:
   - Kiểm thử toàn bộ API `PB-08`, `PB-09`, `PB-10` trên PostgreSQL thật: tách biệt cấu hình Tầng 1 và bản chụp Tầng 2, quy trình động 1 bước & 3 bước, `APR-01` (chặn `lan.nguyen` cùng vai trò `Management`, chặn `Admin` & `Sales` duyệt thay `huy.vo`), `CTR-04` từ chối + nhân bản, và **4 kịch bản Concurrency Tests (`Task.WhenAll`)** chống double-submit và race condition.
5. **Kiểm thử End-to-End (E2E) Full-Stack trên Trình duyệt (`TASK-53`)**:
   - Thực thi trực tiếp đủ 5 luồng nghiệp vụ trọn vòng đời với 4 vai trò (`admin`, `an.nguyen`, `dung.pham`, `lan.nguyen`, `huy.vo`) trên độ phân giải laptop chuẩn `1366×768`, kiểm chứng tải lại trang (`reload`), kiểm tra Nhật ký hệ thống (`/audit-logs`), lỗi console và lỗi mạng HTTP.

---

## 2. Môi trường Kiểm thử & Bộ Tài khoản Kiểm chứng

### 2.1. Thông số Môi trường Kiểm thử

| Thành phần | Phiên bản / Cấu hình sử dụng | Ghi chú |
| :--- | :--- | :--- |
| **Hệ điều hành** | Windows 11 64-bit (Local) & Ubuntu Latest (GitHub Actions CI) | Pipeline `.github/workflows/ci.yml` chạy đồng bộ cả Backend & Frontend |
| **Backend Runtime** | .NET SDK `10.0.x` (ASP.NET Core Web API, EF Core `10.0.14`, Npgsql) | Chạy thực tế tại `http://localhost:5000` |
| **Cơ sở dữ liệu** | PostgreSQL `17-alpine` (Local Docker/Testcontainers) & `16-alpine` (CI) | Áp dụng đầy đủ 3 Migration từ Sprint 01 đến Sprint 03 |
| **Frontend Runtime** | Node.js `22.x`, React `18`, TypeScript `5.6`, Vite `6`, Tailwind CSS `v4` | Kiểm thử UI ở độ phân giải `1366×768` (Zoom `100%`) |
| **Công cụ Kiểm thử** | `xUnit 2.9.3`, `WebApplicationFactory<Program>`, `Testcontainers.PostgreSql`, `node --test`, Trình duyệt Chromium E2E | Tự động hóa trong `tests/backend/*` và `frontend/tests/*` |

### 2.2. Danh sách 7 Tài khoản Sử dụng trong Kiểm chứng Sprint 03

| Vai trò (`Role`) | Tài khoản (`username`) | Mã NV | Họ tên | Vai trò trong kịch bản kiểm thử Sprint 03 |
| :--- | :--- | :---: | :--- | :--- |
| `Admin` | `admin` | `QT-001` | Quản trị hệ thống | Cấu hình `/admin/workflows` (`PB-08`), xác nhận bị chặn `403 APPROVAL_NOT_ASSIGNEE` khi không phải assignee (`APR-01`) |
| `Sales` | `an.nguyen` | `NV-KD-001` | Nguyễn Văn An | Tạo nháp, tải PDF, gửi duyệt `PB-09`, sửa bản `RevisionRequested`, nhân bản hợp đồng `Rejected` (`CTR-04`) |
| `Operations` | `binh.tran` | `NV-KT-001` | Trần Quốc Bình | Kiểm chứng bị chặn `403` trên cấu hình quy trình, submit và clone |
| `Accounting` | `chi.le` | `NV-KE-001` | Lê Thị Mai Chi | Đóng vai trò người duyệt Bước 1 trong bài test quy trình động 3 bước (`PB-08`) |
| `Legal` | `dung.pham` | `NV-PC-001` | Phạm Minh Dũng | Người duyệt Bước 1 mặc định (`Rà soát pháp chế`): Yêu cầu chỉnh sửa, Phê duyệt bước 1, Từ chối (`PB-10`) |
| `Management` | `huy.vo` | `BGD-001` | Võ Hoàng Huy | Người duyệt Bước 2 (`Manager A`): nhận hồ sơ tại `/approvals`, phê duyệt bước cuối lên `Approved` (`APR-05`), tra cứu `/audit-logs` |
| `Management` | `lan.nguyen` | `BGD-002` | Nguyễn Thị Lan | Tài khoản đối chứng `Manager B` (cùng vai trò `Management`): kiểm chứng hộp thư rỗng, ẩn nút duyệt trên UI và trả `403 APPROVAL_NOT_ASSIGNEE` ở API (`APR-01`) |

---

## 3. Tổng hợp Kết quả Kiểm thử Tự động (Automated Test Suites Summary)

So với **160 bài kiểm thử tự động** ở cuối Sprint 02, Sprint 03 bổ sung thêm **42 bài kiểm thử mới** (`+38 Backend`, `+4 Frontend`), nâng tổng số lên **202 bài kiểm thử tự động** với tỷ lệ **100% Pass** (`0 Warning, 0 Error`):

| STT | Bộ kiểm thử (Test Suite) | Tệp kiểm thử mới bổ sung ở Sprint 03 | Số lượng Test | Thay đổi so với Sprint 02 | Kết quả | Trọng tâm kiểm chứng |
| :-: | :--- | :--- | :-: | :-: | :-: | :--- |
| 1 | `AbcBusinessManagement.UnitTests` | `WorkflowDomainConstantsTests.cs` (`+12`) | **70** | `+12` | **70 / 70 Pass** | Hằng số trạng thái Workflow 2 tầng, Audit Actions Sprint 03, ma trận `CTR-01/04` |
| 2 | `AbcBusinessManagement.Api.Tests` | `Sprint03ErrorHandlingTests.cs` (`+15`) | **31** | `+15` | **31 / 31 Pass** | Kiểm chứng đủ 15 mã lỗi RFC 7807 `ProblemDetails` Sprint 03 và trường `errors` |
| 3 | `AbcBusinessManagement.Infrastructure.Tests` | `WorkflowSchemaTests.cs` (`+3`) | **23** | `+3` | **23 / 23 Pass** | Seed 4 loại hồ sơ, quy trình 2 bước, `BGD-002` và 3 partial unique indexes PostgreSQL |
| 4 | `AbcBusinessManagement.IntegrationTests` | `WorkflowsAndApprovalsApiTests.cs` (`+8` kịch bản tích hợp tổng hợp) | **68** | `+8` | **68 / 68 Pass** | Toàn luồng API `PB-08..PB-10`, snapshot isolation, `APR-01` `huy.vo` vs `lan.nguyen`, `CTR-04` clone, quy trình động 1/3 bước & **4 ca Concurrency Tests (`Task.WhenAll`)** |
| 5 | `frontend/tests/*.test.cjs` + Build | `sprint03Helpers.test.cjs` (`+4`) + `tsc --noEmit` + `vite build` | **10** + Build | `+4` | **10 / 10 Pass** | Chuẩn hóa thứ tự bước `Step Builder`, kiểm tra `APR-03`, nhãn tiếng Việt Workflow & Audit Log |
| **Tổng** | **Toàn bộ Test Suites (Sprint 01 + 02 + 03)** | **5 Test Projects / Suites** | **202** | **`+42`** | **202 / 202 (100% Pass)** | **0 hồi quy, 0 lỗi biên dịch, sẵn sàng cổng chất lượng CI** |

---

## 4. Kết quả Thực thi Chi tiết 52 Kịch bản Kiểm thử Sprint 03 (`TC-PB08-01` .. `TC-PB10-22`)

### 4.1. Phân hệ `PB-08` — Danh mục Loại hồ sơ & Quy trình Phê duyệt Động 2 Tầng (14/14 PASS)

| Mã TC | Tên kịch bản kiểm thử | Phương thức kiểm chứng | Kết quả thực tế ghi nhận | Trạng thái |
| :---: | :--- | :--- | :--- | :---: |
| **TC-PB08-01** | Migration Sprint 03 tạo 5 bảng, seed 4 loại hồ sơ, quy trình 2 bước & `BGD-002` | `WorkflowSchemaTests.MigrationSeedsFourDocumentTypesDefaultTwoStepWorkflowAndSecondDirector` | Đủ 4 `document_types`, 1 quy trình `CONTRACT` v1 active 2 bước (`Legal` → `Management`), 7 tài khoản gồm `lan.nguyen` (`BGD-002`). | **PASS** |
| **TC-PB08-02** | Admin xem danh sách loại hồ sơ & quy trình phê duyệt | `WorkflowsAndApprovalsApiTests` + E2E `/admin/workflows` | `200 OK`; UI hiển thị đủ 4 loại hồ sơ cột trái và quy trình v1 2 bước cột phải. | **PASS** |
| **TC-PB08-03** | Mọi vai trò đăng nhập đọc được danh mục & quy trình active | `WorkflowsAndApprovalsApiTests.DocumentTypes_CrudAndRbac_WorksEndToEnd` | `Sales`, `Legal`, `Management` đều nhận `200 OK` trên `GET /api/document-types`, `GET /api/workflow-definitions` và `GET /assignees`. | **PASS** |
| **TC-PB08-04** | Chặn 5 vai trò ngoài `Admin` cấu hình loại hồ sơ và quy trình | `WorkflowsAndApprovalsApiTests` + E2E `an.nguyen` | Trả `403 Forbidden` ở API; Sidebar ẩn hoàn toàn mục `Quản trị` với non-Admin. | **PASS** |
| **TC-PB08-05** | Admin tạo mới loại hồ sơ hợp lệ | `WorkflowsAndApprovalsApiTests.DocumentTypes_CrudAndRbac_WorksEndToEnd` | Trả `201 Created`, lưu PostgreSQL và ghi `AuditLog` (`CREATE`). | **PASS** |
| **TC-PB08-06** | Chặn tạo loại hồ sơ trùng `code` không phân biệt hoa thường | `WorkflowsAndApprovalsApiTests` + `Sprint03ErrorHandlingTests` | Trả `409 Conflict` (`errorCode: "DOCUMENT_TYPE_CODE_EXISTS"`). | **PASS** |
| **TC-PB08-07** | Admin cập nhật thuộc tính phê duyệt & ký điện tử loại hồ sơ | `WorkflowsAndApprovalsApiTests.DocumentTypes_CrudAndRbac_WorksEndToEnd` | Trả `200 OK`, giữ bất biến `code`, cập nhật `requiresESign` và `updatedAt`. | **PASS** |
| **TC-PB08-08** | Admin tạo quy trình động 3 bước không sửa code | `WorkflowsAndApprovalsApiTests` + E2E `/admin/workflows` | Tạo thành công quy trình v2 3 bước (`Accounting` → `Legal` → `Management`), tự tăng `version = 2`. | **PASS** |
| **TC-PB08-09** | Kích hoạt quy trình qua `PATCH /activate` tự vô hiệu bản cũ | `WorkflowsAndApprovalsApiTests.WorkflowDefinitions_ValidationActivationAndSnapshotIsolation_WorksEndToEnd` | `200 OK`; v2 chuyển `isActive = true`, v1 tự chuyển `isActive = false` trong cùng transaction, ghi `AuditLog` (`ACTIVATE`). | **PASS** |
| **TC-PB08-10** | Chặn quy trình không có bước hoặc `stepOrder` không liên tiếp | `WorkflowsAndApprovalsApiTests` + `sprint03Helpers.test.cjs` | Trả `422 Unprocessable Entity` (`errorCode: "INVALID_WORKFLOW_STEPS"`). | **PASS** |
| **TC-PB08-11** | Chặn gán `defaultAssigneeUserId` sai vai trò `requiredRole` | `WorkflowsAndApprovalsApiTests` | Trả `422 Unprocessable Entity` (`errorCode: "INVALID_STEP_ASSIGNEE"`). | **PASS** |
| **TC-PB08-12** | Chặn gán `defaultAssigneeUserId` đang ở trạng thái `Locked` | `WorkflowDefinitionService` + `WorkflowEngineService` | Chặn nhất quán với `422 INVALID_STEP_ASSIGNEE`; dropdown UI chỉ nạp tài khoản `Active` đúng vai trò. | **PASS** |
| **TC-PB08-13** | Tách biệt Tầng 1 & Tầng 2 (snapshot bất biến lúc Submit) | `WorkflowsAndApprovalsApiTests.WorkflowDefinitions_ValidationActivationAndSnapshotIsolation_WorksEndToEnd` | Hợp đồng H1 gửi theo v1 giữ nguyên 2 bước sau khi kích hoạt v2 (3 bước); hợp đồng H2 mới gửi tự chạy theo 3 bước v2. | **PASS** |
| **TC-PB08-14** | Chỉ mục DB chặn 2 `WorkflowDefinition` cùng `isActive = true` | `WorkflowSchemaTests.PartialUniqueIndex_BlocksTwoActiveWorkflowDefinitionsForSameDocumentType` | PostgreSQL ném lỗi `23505` vi phạm `ux_workflow_definitions_active_doc_type`. | **PASS** |

---

### 4.2. Phân hệ `PB-09` — Gửi duyệt Hợp đồng & Chống Double-Submit (`CTR-02..04`) (16/16 PASS)

| Mã TC | Tên kịch bản kiểm thử | Phương thức kiểm chứng | Kết quả thực tế ghi nhận | Trạng thái |
| :---: | :--- | :--- | :--- | :---: |
| **TC-PB09-01** | Gửi duyệt hợp đồng `Draft` hợp lệ theo quy trình mặc định 2 bước | `WorkflowsAndApprovalsApiTests` + E2E (`HD-2026-001`) | `201 Created`; hợp đồng chuyển `Submitted`, Bước 1 `InProgress` (`dung.pham`), Bước 2 `Pending` (`huy.vo`), ghi `AuditLog` (`SUBMIT`). | **PASS** |
| **TC-PB09-02** | Gửi duyệt kèm chọn đích danh người duyệt (`BGD-002` `lan.nguyen`) | `WorkflowsAndApprovalsApiTests.SubmitContract_EnforcesCtr02GuardsRbacAndSequentialIdempotency` | `201 Created`; `WorkflowStepInstance` Bước 2 lưu đúng `assigneeUserId` của `lan.nguyen`. | **PASS** |
| **TC-PB09-03** | Chặn gửi duyệt khi chưa có tệp đính kèm (`CTR-02`) | `WorkflowsAndApprovalsApiTests` + E2E (`HD-2026-003`) | API trả `422 CONTRACT_ATTACHMENT_REQUIRED`; UI hiển thị hộp cảnh báo màu hổ phách và vô hiệu hóa nút *Gửi duyệt hợp đồng*. | **PASS** |
| **TC-PB09-04** | Chặn gửi duyệt khi khách hàng đang `Inactive` (`CTR-02`) | `ContractDocumentApprovalHandler` + `GlobalExceptionHandler` | Trả `422 Unprocessable Entity` (`errorCode: "CUSTOMER_INACTIVE"`). | **PASS** |
| **TC-PB09-05** | Chặn gửi duyệt khi hợp đồng không ở `Draft`/`RevisionRequested` | `WorkflowsAndApprovalsApiTests` | Trả `409 WORKFLOW_ALREADY_IN_PROGRESS` hoặc `422 CONTRACT_SUBMIT_FORBIDDEN`, không tạo instance mới. | **PASS** |
| **TC-PB09-06** | Chặn gửi duyệt lại trực tiếp hợp đồng `Rejected` (`CTR-04`) | `WorkflowsAndApprovalsApiTests.RejectContract_EnforcesCtr04ImmutabilityAndSupportsCloneToNewDraft` | Trả `422 CONTRACT_REJECTED_IMMUTABLE`; UI ẩn hoàn toàn nút *Chỉnh sửa* và *Gửi duyệt*. | **PASS** |
| **TC-PB09-07** | Không cho chuyển thẳng `Draft` → `Approved` (`CTR-03`) | `ContractsApiTests` + `ContractService.UpdateAsync` | `PUT /api/contracts/{id}` không nhận ghi đè `status`; chỉ chuyển `Approved` khi hoàn tất bước cuối quy trình. | **PASS** |
| **TC-PB09-08** | Gửi duyệt lại từ `RevisionRequested` tạo vòng duyệt mới | `WorkflowsAndApprovalsApiTests` + E2E (`HD-2026-001`) | `201 Created`; sinh `WorkflowInstance` vòng 2, giữ nguyên lịch sử vòng 1 (`RevisionRequested`). | **PASS** |
| **TC-PB09-09** | Chặn `stepAssignees` sai vai trò hoặc tài khoản khóa | `WorkflowsAndApprovalsApiTests` | Trả `422 INVALID_STEP_ASSIGNEE`. | **PASS** |
| **TC-PB09-10** | Chặn gửi duyệt khi chưa có quy trình kích hoạt cho loại hồ sơ | `WorkflowEngineService` + `Sprint03ErrorHandlingTests` | Trả `404 WORKFLOW_DEFINITION_NOT_FOUND`. | **PASS** |
| **TC-PB09-11** | Chống double-submit tuần tự cùng `Idempotency-Key` | `WorkflowsAndApprovalsApiTests.SubmitContract_EnforcesCtr02GuardsRbacAndSequentialIdempotency` | Lần 1 `201 Created` (`isIdempotentReplay=false`), lần 2 `200 OK` (`isIdempotentReplay=true`) trả cùng `workflowInstance.id`; DB có đúng 1 bản ghi. | **PASS** |
| **TC-PB09-12** | **Concurrency (`Task.WhenAll`) — 5 request song song cùng `Idempotency-Key`** | `WorkflowsAndApprovalsApiTests.SubmitContract_ConcurrentRequestsWithSameAndDifferentKeys_CreateExactlyOneInstance` | Đúng **1** `201 Created` + **4** `200 OK` replay trả chung 1 `workflowInstance.id`, **0** lỗi 500, DB có duy nhất **1** `WorkflowInstance`. | **PASS** |
| **TC-PB09-13** | **Concurrency (`Task.WhenAll`) — 5 request song song khác `Idempotency-Key`** | `WorkflowsAndApprovalsApiTests.SubmitContract_ConcurrentRequestsWithSameAndDifferentKeys_CreateExactlyOneInstance` | Đúng **1** `201 Created` + **4** `409`/`422`, **0** lỗi 500, DB có duy nhất **1** `WorkflowInstance`. | **PASS** |
| **TC-PB09-14** | Nhân bản hợp đồng `Rejected` tạo bản nháp mới (`CTR-04`) | `WorkflowsAndApprovalsApiTests` + E2E (`HD-2026-002` → `HD-2026-003`) | `201 Created`; cấp mã mới (`HD-2026-003`), trạng thái `Draft`, bản cũ giữ nguyên `Rejected`, ghi `AuditLog` (`CLONE`). | **PASS** |
| **TC-PB09-15** | Chặn nhân bản hợp đồng không ở trạng thái `Rejected` | `WorkflowsAndApprovalsApiTests` | Trả `422 CONTRACT_CLONE_FORBIDDEN`. | **PASS** |
| **TC-PB09-16** | Chặn vai trò ngoài `Sales`/`Admin` gọi `/submit` và `/clone` | `WorkflowsAndApprovalsApiTests` | `Legal` và các vai trò ngoài `Sales`/`Admin` nhận `403 Forbidden`. | **PASS** |

---

### 4.3. Phân hệ `PB-10` — Phê duyệt, Từ chối, Yêu cầu chỉnh sửa & Concurrency (`APR-01..05`) (22/22 PASS)

| Mã TC | Tên kịch bản kiểm thử | Phương thức kiểm chứng | Kết quả thực tế ghi nhận | Trạng thái |
| :---: | :--- | :--- | :--- | :---: |
| **TC-PB10-01** | `GET /api/approvals/pending` chỉ trả hồ sơ giao đích danh người đăng nhập | `WorkflowsAndApprovalsApiTests` + E2E (`dung.pham`, `lan.nguyen`, `huy.vo`) | `huy.vo` thấy `HD-2026-001` tại Bước 2/2; `lan.nguyen` thấy hộp thư trống (`0` hồ sơ). | **PASS** |
| **TC-PB10-02** | Duyệt Bước 1 chuyển tiếp Bước 2 & trạng thái `UnderReview` | `WorkflowsAndApprovalsApiTests` + E2E (`HD-2026-001`) | `200 OK`; Bước 1 `Approved`, Bước 2 `InProgress`, Hợp đồng → `UnderReview`, ghi `AuditLog` (`APPROVE_STEP`). | **PASS** |
| **TC-PB10-03** | Duyệt Bước cuối hoàn tất quy trình & chuyển `Approved` (`APR-05`) | `WorkflowsAndApprovalsApiTests` + E2E (`HD-2026-001`) | `200 OK`; `instance.status = "Approved"`, `completedAt != null`, Hợp đồng → `Approved`, ghi `AuditLog` (`APPROVE`). | **PASS** |
| **TC-PB10-04** | **`APR-01` — Chặn Manager B (`lan.nguyen`) duyệt hồ sơ của Manager A (`huy.vo`)** | `WorkflowsAndApprovalsApiTests` + E2E trình duyệt | Cả 3 endpoint `approve`/`reject`/`request-revision` trả `403 APPROVAL_NOT_ASSIGNEE`; trên UI ẩn hoàn toàn 3 nút xử lý và hiện thông báo chờ `BGD-001 \| Võ Hoàng Huy`. | **PASS** |
| **TC-PB10-05** | **`APR-01` — Chặn `Admin` duyệt thay người được phân công** | `WorkflowsAndApprovalsApiTests` | Trả `403 Forbidden` (`errorCode: "APPROVAL_NOT_ASSIGNEE"`). | **PASS** |
| **TC-PB10-06** | **`APR-01` — Chặn `Sales` tự duyệt bước giao cho bộ phận khác** | `WorkflowsAndApprovalsApiTests` + E2E | Trả `403 Forbidden` (`APPROVAL_NOT_ASSIGNEE`); UI không hiển thị nút duyệt. | **PASS** |
| **TC-PB10-07** | **`APR-02` — Chặn duyệt nhảy cóc Bước 2 khi Bước 1 chưa xong** | `WorkflowsAndApprovalsApiTests` | Trả `409 Conflict` (`errorCode: "APPROVAL_STEP_NOT_ACTIONABLE"`). | **PASS** |
| **TC-PB10-08** | **`APR-02` — Chặn duyệt lại bước đã hoàn thành** | `WorkflowsAndApprovalsApiTests` | Trả `409 Conflict` (`errorCode: "APPROVAL_STEP_NOT_ACTIONABLE"`). | **PASS** |
| **TC-PB10-09** | **`APR-02` — Chặn xử lý bước khi phiên quy trình đã kết thúc** | `WorkflowEngineService` + `WorkflowsAndApprovalsApiTests` | Trả `409 Conflict` (`APPROVAL_STEP_NOT_ACTIONABLE`). | **PASS** |
| **TC-PB10-10** | **`APR-03` — Bắt buộc lý do ≥ 5 ký tự khi Từ chối (`Reject`)** | `WorkflowsAndApprovalsApiTests` + `sprint03Helpers.test.cjs` | Trả `422 COMMENT_REQUIRED` trên chuỗi rỗng/khoảng trắng/`< 5` ký tự. | **PASS** |
| **TC-PB10-11** | **`APR-03` — Bắt buộc lý do ≥ 5 ký tự khi Yêu cầu chỉnh sửa** | `WorkflowsAndApprovalsApiTests` + E2E Modal | API trả `422 COMMENT_REQUIRED`; UI chặn ngay và hiện thông báo đỏ *"Vui lòng nhập lý do tối thiểu 5 ký tự."* | **PASS** |
| **TC-PB10-12** | **`APR-04` — Từ chối tại Bước 1 kết thúc quy trình & khóa hợp đồng** | `WorkflowsAndApprovalsApiTests` + E2E (`HD-2026-002`) | `200 OK`; Bước 1 `Rejected`, Bước 2 `Skipped`, Hợp đồng `Rejected`, ghi `AuditLog` (`REJECT`). | **PASS** |
| **TC-PB10-13** | **`APR-04` — Từ chối tại Bước 2 sau khi Bước 1 đã duyệt** | `WorkflowsAndApprovalsApiTests` (`Approve` vs `Reject` Bước 2) | Bước 1 giữ nguyên `Approved`, Bước 2 `Rejected`, Hợp đồng `Rejected`. | **PASS** |
| **TC-PB10-14** | **`APR-04` — Yêu cầu chỉnh sửa mở lại `CTR-01` cho Sales sửa & gửi lại** | `WorkflowsAndApprovalsApiTests` + E2E (`HD-2026-001`) | `RevisionRequested` mở lại chỉnh sửa (`PUT` `200 OK`) và gửi duyệt vòng 2 (`201 Created`). | **PASS** |
| **TC-PB10-15** | Quy trình động 1 bước chuyển thẳng `Submitted` → `Approved` | `WorkflowsAndApprovalsApiTests.SingleStepDynamicWorkflow_ApprovesDirectlyFromSubmittedToApproved` | `200 OK`; chứng minh Engine động không hard-code 2 bước. | **PASS** |
| **TC-PB10-16** | **Concurrency (`Task.WhenAll`) — 2 request `Approve` bắn song song cùng bước** | `WorkflowsAndApprovalsApiTests.Approvals_ConcurrentApproveAndApproveVsReject_PreventRaceConditions` | Đúng **1** `200 OK` + **1** `409 Conflict`, **0** lỗi 500, chỉ có duy nhất **1** bản ghi `AuditLog` (`APPROVE_STEP`). | **PASS** |
| **TC-PB10-17** | **Concurrency (`Task.WhenAll`) — `Approve` và `Reject` bắn song song cùng bước** | `WorkflowsAndApprovalsApiTests.Approvals_ConcurrentApproveAndApproveVsReject_PreventRaceConditions` | Đúng **1** `200 OK` + **1** `409 Conflict`, trạng thái `Contract` và `WorkflowInstance` đồng bộ 100%. | **PASS** |
| **TC-PB10-18** | Optimistic Concurrency với `expectedVersion` lỗi thời | `WorkflowsAndApprovalsApiTests` | Trả `409 Conflict` (`errorCode: "CONCURRENCY_CONFLICT"`). | **PASS** |
| **TC-PB10-19** | `GET /api/approvals/by-document` lưu đủ nhiều vòng duyệt | `WorkflowsAndApprovalsApiTests` + E2E (`HD-2026-001`) | Trả đủ 2 vòng duyệt mới nhất trước (`Vòng 2`, `Vòng 1`) kèm đầy đủ nhận xét và mốc thời gian UTC. | **PASS** |
| **TC-PB10-20** | Truy vấn `instanceId`/`stepInstanceId` không tồn tại | `Sprint03ErrorHandlingTests` + `WorkflowEngineService` | Trả `404 Not Found` (`errorCode: "WORKFLOW_INSTANCE_NOT_FOUND"`). | **PASS** |
| **TC-PB10-21** | Toàn bộ lịch sử `SUBMIT`, `APPROVE_STEP`, `APPROVE`, `REJECT`, `REQUEST_REVISION`, `CLONE` trong `audit_logs` | `WorkflowsAndApprovalsApiTests` + E2E `/audit-logs` | Đầy đủ 16 bản ghi trên giao diện `/audit-logs` với nhãn tiếng Việt chuẩn xác, chỉ đọc. | **PASS** |
| **TC-PB10-22** | Kiểm thử bền vững E2E toàn luồng trên trình duyệt + tải lại trang (`reload`) | Thực thi E2E trực tiếp trên Chromium `1366×768` | Toàn bộ 5 kịch bản đạt 100%, giữ nguyên dữ liệu sau `reload`, **0** lỗi console, **0** lỗi HTTP 4xx/5xx ngoài dự kiến, **0** tràn ngang. | **PASS** |

---

## 5. Nhật ký Thực thi E2E Trực tiếp trên Trình duyệt (`1366×768`, PostgreSQL Thật)

Phiên kiểm thử E2E toàn hệ thống đã thực thi trên môi trường PostgreSQL sạch đã chạy đủ 3 Migration và ghi nhận bằng chứng cụ thể:

| Chặng E2E | Tài khoản đăng nhập | Hành động & Chứng từ tạo mới | Kết quả xác minh thực tế |
| :---: | :--- | :--- | :--- |
| **1** | `admin` (`QT-001`) | Mở `/admin/workflows`, kiểm tra 4 loại hồ sơ & quy trình v1 2 bước; tạo quy trình 3 bước v2 (`Quy trình duyệt hợp đồng 3 bước E2E`, không kích hoạt ngay). | v2 lưu thành công (`Chưa kích hoạt`), v1 giữ nguyên `Đang áp dụng`; danh sách người duyệt mặc định tự lọc đúng theo vai trò. |
| **2** | `an.nguyen` (`NV-KD-001`) | Tạo hợp đồng nháp kèm tải tệp `du-thao-hop-dong-e2e.pdf` → cấp mã **`HD-2026-001`**; gửi duyệt (Bước 1 `dung.pham`, Bước 2 `huy.vo`). | Hợp đồng chuyển `Đã gửi duyệt`; hiển thị thẻ Tiến độ phê duyệt (Bước 1 `Đang chờ xử lý`, Bước 2 `Chưa tới lượt`); ẩn toàn bộ nút phê duyệt với Sales. |
| **3** | `dung.pham` (`NV-PC-001`) → `an.nguyen` | Kiểm tra badge Sidebar `Chờ tôi duyệt = 1`, mở `/approvals`; thử gửi Yêu cầu chỉnh sửa rỗng (`APR-03`) → gửi lý do hợp lệ → Sales sửa tên hợp đồng và gửi duyệt vòng 2. | Chặn lý do `< 5` ký tự bằng lỗi inline; Sales thấy hộp ghi chú yêu cầu sửa màu hổ phách, sửa và gửi lại thành công tạo đủ 2 vòng duyệt (`Vòng 2`, `Vòng 1`). |
| **4** | `dung.pham` → **`lan.nguyen`** (`BGD-002`) → **`huy.vo`** (`BGD-001`) | `dung.pham` duyệt Bước 1 (`Đang thẩm định`); `lan.nguyen` kiểm tra `/approvals` & mở thẳng `/contracts/{id}`; `huy.vo` duyệt Bước 2 (`Đã phê duyệt`), tải lại trang (`reload`), mở `/audit-logs`. | `lan.nguyen` có hộp thư trống và **0 nút duyệt** trên chi tiết `HD-2026-001` (`APR-01`); `huy.vo` duyệt hoàn tất; sau `reload` giữ nguyên trạng thái `Đã phê duyệt` & lịch sử 2 vòng; `/audit-logs` hiển thị đầy đủ nhãn tiếng Việt. |
| **5** | `an.nguyen` → `dung.pham` → `an.nguyen` | Tạo và gửi duyệt **`HD-2026-002`**; Pháp chế từ chối Bước 1; Sales mở bản bị từ chối và nhấn *Tạo bản nháp mới từ hợp đồng này*. | `HD-2026-002` khóa ở trạng thái `Từ chối` (ẩn Sửa & Gửi duyệt, Bước 2 `Đã bỏ qua`); nhân bản thành công tạo **`HD-2026-003`** ở trạng thái `Bản nháp` với hộp nhắc `CTR-02` cần tệp đính kèm. |

- **Lỗi JavaScript Console**: `0`
- **Lỗi HTTP 4xx/5xx ngoài kịch bản dự kiến**: `0`
- **Kiểm tra bố cục `1366×768`**: Bố cục 2 cột `8/12 + 4/12` hiển thị rõ ràng, không xuất hiện tràn ngang (`bodyWidth <= 1366px`).

---

## 6. Theo dõi Khuyết tật (Defect Log) & Đánh giá Cổng Chất lượng (Release Gate)

| Mức độ nghiêm trọng | Số lượng phát hiện | Đã khắc phục | Còn tồn đọng | Ghi chú |
| :--- | :---: | :---: | :---: | :--- |
| **Nghiêm trọng (Critical / Blocker)** | 0 | 0 | **0** | Không phát hiện lỗi mất dữ liệu, race condition hay vượt quyền `APR-01`. |
| **Cao (High)** | 0 | 0 | **0** | Toàn bộ 15 mã lỗi RFC 7807, Idempotency-Key và giao dịch PostgreSQL hoạt động ổn định. |
| **Trung bình (Medium)** | 0 | 0 | **0** | Toàn bộ màn hình `/admin/workflows`, `/approvals`, `/contracts/:id`, `/audit-logs` khớp đặc tả UI/UX. |
| **Thấp / Tinh chỉnh nhỏ (Cosmetic)** | 1 | 0 | 1 | Trên màn hình Chi tiết hợp đồng, hiển thị giá trị có đồng thời ký hiệu `₫` và chữ `VND` (`200.000.000 ₫ VND`) kế thừa từ Sprint 02; ghi nhận tinh gọn ở Sprint 04. |

### Kết luận Nghiệm thu QA Sprint 03
- **Tỷ lệ hoàn thành kịch bản kiểm thử**: `52 / 52` kịch bản (`100% PASS`).
- **Tỷ lệ kiểm thử tự động**: `202 / 202` tests (`192 Backend + 10 Frontend`, `100% PASS`, bao gồm 4 bài kiểm thử đồng thời `Task.WhenAll`).
- **Trạng thái khuyến nghị**: **ĐẠT CHUẨN NGHIỆM THU — Sẵn sàng tổng kết Sprint 03 Review & Demo.**
