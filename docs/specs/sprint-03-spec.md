# Tài liệu Đặc tả Nghiệp vụ & Hợp đồng Giao tiếp API (API Contract)
## Phạm vi: Sprint 03 — Cấu hình Loại hồ sơ, Quy trình Phê duyệt Động 2 Tầng, Gửi duyệt & Phê duyệt Hợp đồng (`PB-08`, `PB-09`, `PB-10`)

| Thuộc tính | Nội dung chi tiết |
| :--- | :--- |
| **Mã Product Backlog** | `PB-08` (8 SP), `PB-09` (5 SP), `PB-10` (8 SP) *(Tổng kỹ thuật: **21 SP**; kết hợp `PB-15` 3 SP = **24 SP**)* |
| **Thuộc Sprint** | `Sprint 03` (Milestone `#3`) |
| **Mã công việc (Task)** | `TASK-39` — Phân tích nghiệp vụ và chốt Tài liệu Đặc tả & API Contract Sprint 03 |
| **Liên kết GitHub Issues** | Issues `#66` (`PB-08`), `#67` (`PB-09`), `#68` (`PB-10`), Issue `#71` (`TASK-39`) |
| **Người phụ trách phân tích** | Nguyễn Khả Như (`KN12345N`) — Phân tích Nghiệp vụ (BA) |
| **Phiên bản tài liệu** | `v1.0` |
| **Trạng thái** | Đã chốt (Baseline cho Thiết kế CSDL, Workflow Engine, Backend API, Frontend UI và Kiểm thử Sprint 03) |
| **Tài liệu nền tảng** | `docs/requirements/QTKD_DATH.pdf` (Mục 2, 3, 4.2, 4.7, 5.1, 5.4, 5.5), `docs/specs/sprint-02-spec.md` |

---

## 1. Tổng quan Phạm vi Nghiệp vụ Sprint 03

Sprint 03 xây dựng **xương sống quy trình phê duyệt động** cho toàn bộ hệ thống ABC Business Management (tái sử dụng cho Hợp đồng ở Sprint 03, Bảng giá ở Sprint 05, Bảng thanh toán ở Sprint 06 và Phụ lục ở Sprint 08):

| Mã PB | Nhóm chức năng | Phát biểu User Story | Độ lớn (SP) | Quy tắc trọng tâm |
| :---: | :--- | :--- | :---: | :--- |
| **PB-08** | Phê duyệt & Quản trị | Là quản trị viên, tôi muốn cấu hình danh mục loại hồ sơ và quy trình phê duyệt động cho từng loại hồ sơ. | 8 | Mô hình 2 tầng, không hard-code if/else |
| **PB-09** | Hợp đồng | Là nhân viên Kinh doanh, tôi muốn gửi hợp đồng trình duyệt. | 5 | `CTR-02`, `CTR-03`, `CTR-04`, chống double-submit |
| **PB-10** | Phê duyệt | Là quản lý, tôi muốn duyệt, từ chối hoặc yêu cầu chỉnh sửa hợp đồng ở bước được giao. | 8 | `APR-01..05`, `CTR-04`, chống race condition |

---

## 2. Tiêu chí Chấp nhận Chi tiết (Acceptance Criteria)

### 2.1. `PB-08` — Danh mục Loại hồ sơ & Quy trình Phê duyệt Động 2 Tầng
- **AC-08-01**: Quản trị viên (`Admin`) có thể xem, tạo mới và cập nhật danh mục loại hồ sơ (`DocumentType`) gồm: `code` (duy nhất, VD: `CONTRACT`, `ADDENDUM`, `PRICE_LIST`, `PAYMENT_STATEMENT`), `name`, `codePrefix` (`HD`, `PL`, `BG`, `BTT`), `requiresApproval`, `requiresESign`, `isActive`, `description`.
- **AC-08-02**: Quản trị viên (`Admin`) có thể tạo, cập nhật và kích hoạt **Quy trình phê duyệt động (`WorkflowDefinition`)** gắn với từng loại hồ sơ, gồm danh sách bước có thứ tự (`stepOrder` liên tiếp `1..N`), `stepName`, `requiredRole` (thuộc 6 vai trò phòng ban chuẩn), `defaultAssigneeUserId` (phải thuộc tài khoản `Active` có đúng `role == requiredRole`), và `allowReassign`.
- **AC-08-03**: Tại mỗi thời điểm, mỗi loại hồ sơ (`DocumentType`) chỉ có **tối đa 1 `WorkflowDefinition` ở trạng thái đang kích hoạt (`isActive = true`)**. Khi kích hoạt phiên bản mới, phiên bản cũ tự động chuyển `isActive = false` trong cùng giao dịch.
- **AC-08-04**: Khi hồ sơ được gửi duyệt, hệ thống **chụp cứng (snapshot)** cấu trúc các bước thành `WorkflowInstance` và `WorkflowStepInstance` (Tầng thực thi). Mọi thay đổi sau đó trên `WorkflowDefinition` (Tầng định nghĩa) **tuyệt đối không làm sai lệch** các hồ sơ đang chạy hoặc đã hoàn tất trước đó.
- **AC-08-05**: Toàn bộ logic xác định bước duyệt và chuyển bước do `WorkflowEngineService` đọc động từ CSDL theo `DocumentTypeCode`, không dùng nhánh `if/else` cứng theo vai trò hay số bước cố định.

### 2.2. `PB-09` — Gửi duyệt Hợp đồng & Chống Double-Submit (`CTR-02`, `CTR-03`, `CTR-04`)
- **AC-09-01 (`CTR-02`)**: Chỉ `Sales` và `Admin` được gọi `POST /api/contracts/{id}/submit`. Hợp đồng chỉ hợp lệ để gửi duyệt khi thỏa đủ 5 điều kiện:
  1. Trạng thái hiện tại là `Draft` hoặc `RevisionRequested` (các trạng thái khác bị chặn `422`; riêng `Rejected` trả `422 CONTRACT_REJECTED_IMMUTABLE`).
  2. Khách hàng liên kết tồn tại và đang ở trạng thái `Active` (`422 CUSTOMER_INACTIVE`).
  3. Thông tin thương mại hợp lệ (`effectiveFrom <= effectiveTo`, `contractValue > 0`, `paymentTerms` & `serviceTerms` không rỗng).
  4. Có **ít nhất 1 tệp đính kèm** (`attachments.Count >= 1`; thiếu trả `422 CONTRACT_ATTACHMENT_REQUIRED`).
  5. Loại hồ sơ `CONTRACT` đang kích hoạt phê duyệt và có `WorkflowDefinition` đang `isActive = true` với ít nhất 1 bước (`422 WORKFLOW_DEFINITION_NOT_FOUND`).
- **AC-09-02 (`CTR-03`)**: Không tồn tại bất kỳ API nào cho phép chuyển thẳng hợp đồng từ `Draft` sang `Approved`. Mọi hợp đồng đều phải đi qua quy trình phê duyệt.
- **AC-09-03 (`CTR-04`)**: Hợp đồng ở trạng thái `Rejected` bị khóa vĩnh viễn thao tác sửa (`PUT`) và gửi duyệt lại (`POST /submit`). Nhân viên Kinh doanh/Admin chỉ có thể gọi `POST /api/contracts/{id}/clone` để nhân bản sang một **hợp đồng mới** ở trạng thái `Draft` với mã hợp đồng mới (`HD-YYYY-NNN`), giữ nguyên bản bị từ chối làm lịch sử đối soát.
- **AC-09-04 (Chốt người xử lý từng bước)**: Khi gửi duyệt, mỗi bước trong `WorkflowStepInstance` phải chốt được chính xác 1 `AssigneeUserId` (`NOT NULL`, tài khoản `Active`, `role == requiredRole`). Nếu bước cho phép `allowReassign = true` và request truyền `stepAssignees`, hệ thống xác thực user đó rồi gán; ngược lại dùng `defaultAssigneeUserId` từ định nghĩa quy trình.
- **AC-09-05 (Chống Double-Submit — Mục 5.5)**:
  - Hỗ trợ HTTP header `Idempotency-Key` (tối đa 100 ký tự). Nếu gửi lặp lại cùng `Idempotency-Key` cho cùng `contractId`, API trả lại đúng kết quả `WorkflowInstance` đã sinh trước đó (HTTP `200 OK`, không tạo instance thứ 2).
  - Nếu gửi 2 request song song (cùng hoặc khác `Idempotency-Key`), cơ chế khóa dòng `SELECT ... FOR UPDATE` kết hợp chỉ mục duy nhất bán phần `ux_workflow_instances_active_document` (`WHERE status = 'InProgress'`) đảm bảo chỉ sinh duy nhất 1 `WorkflowInstance`; request xung đột nhận `409 WORKFLOW_ALREADY_IN_PROGRESS` (hoặc trả lại instance nếu trùng `Idempotency-Key`).
- **AC-09-06**: Gửi duyệt thành công chuyển trạng thái hợp đồng sang `Submitted`, đánh dấu bước 1 là `InProgress`, các bước tiếp theo là `Pending`, và ghi 1 bản ghi `AuditLog` (`action = "SUBMIT"`) trong cùng giao dịch.

### 2.3. `PB-10` — Phê duyệt, Từ chối & Yêu cầu chỉnh sửa (`APR-01` .. `APR-05`)
- **AC-10-01 (`APR-01` — Phân quyền theo ngữ cảnh)**: Chỉ người dùng có `currentUser.UserId == step.AssigneeUserId` tại bước đang `InProgress` mới được phép gọi `approve`, `reject` hoặc `request-revision`. Nếu người dùng khác gọi (kể cả cùng vai trò `Management`, VD: Ban Giám đốc B `lan.nguyen` cố duyệt bước giao cho Ban Giám đốc A `huy.vo`, hoặc thậm chí vai trò `Admin` không phải assignee), Backend trả về **`403 Forbidden`** (`APPROVAL_NOT_ASSIGNEE`).
- **AC-10-02 (`APR-02` — Cấm nhảy bước / duyệt lại)**: Chỉ bước có `step.Status == InProgress`, `step.StepOrder == instance.CurrentStepOrder` và `instance.Status == InProgress` mới được xử lý. Cố duyệt bước `Pending` (nhảy bước) hoặc bước đã kết thúc (`Approved`/`Rejected`/`RevisionRequested`/`Skipped`) bị từ chối với **`409 Conflict`** (`APPROVAL_STEP_NOT_ACTIONABLE`).
- **AC-10-03 (`APR-03` — Bắt buộc lý do)**: Hành động `Reject` và `RequestRevision` bắt buộc cung cấp `comment` không rỗng (từ 5 đến 1000 ký tự sau khi trim); thiếu hoặc quá ngắn trả **`422 Unprocessable Entity`** (`COMMENT_REQUIRED`). Hành động `Approve` cho phép `comment` tùy chọn (tối đa 1000 ký tự).
- **AC-10-04 (`APR-04` — Luồng Từ chối & Yêu cầu chỉnh sửa)**:
  - **Từ chối (`Reject`)**: Bước hiện tại → `Rejected`; các bước `Pending` phía sau → `Skipped`; `WorkflowInstance` → `Rejected` (`completedAt = UtcNow`); Hợp đồng → `Rejected` (khóa hoàn toàn theo `CTR-04`).
  - **Yêu cầu chỉnh sửa (`RequestRevision`)**: Bước hiện tại → `RevisionRequested`; các bước `Pending` phía sau → `Skipped`; `WorkflowInstance` → `RevisionRequested` (`completedAt = UtcNow`); Hợp đồng → `RevisionRequested` (mở lại chỉnh sửa theo `CTR-01` và cho phép gửi duyệt lại tạo `WorkflowInstance` mới, bảo toàn lịch sử instance cũ).
- **AC-10-05 (`APR-05` — Chuyển bước & Hoàn tất phê duyệt)**:
  - Nếu còn bước kế tiếp (`stepOrder < totalSteps`): Bước hiện tại → `Approved`; bước kế tiếp → `InProgress`; `instance.CurrentStepOrder = stepOrder + 1`; Hợp đồng → `UnderReview`.
  - Nếu là bước cuối cùng (`stepOrder == totalSteps`): Bước cuối → `Approved`; `WorkflowInstance` → `Approved` (`completedAt = UtcNow`); Hợp đồng → `Approved`.
- **AC-10-06 (Chống Race Condition — Mục 5.5)**: Toàn bộ thao tác xử lý bước nằm trong 1 transaction PostgreSQL sử dụng **Row-Level Lock (`SELECT ... FROM workflow_instances WHERE id = @id FOR UPDATE`)** kết hợp **Optimistic Concurrency (`version`)**. Khi 2 request duyệt bắn đồng thời vào cùng 1 bước, duy nhất 1 request thành công (`200 OK`), request còn lại nhận **`409 Conflict`** (`APPROVAL_STEP_NOT_ACTIONABLE` hoặc `CONCURRENCY_CONFLICT`).
- **AC-10-07**: Mọi thao tác `Approve`, `Reject`, `RequestRevision` đều ghi nhận đầy đủ `actedByUserId`, `actedByName`, `actedAt`, `decision`, `comment` và lưu 1 bản ghi `AuditLog` bất biến trong cùng giao dịch.

---

## 3. Sơ đồ Chuyển Trạng thái Hợp đồng & Quy trình Phê duyệt

```mermaid
stateDiagram-v2
    [*] --> Draft : Tạo mới (PB-01) / Nhân bản từ Rejected (CTR-04)
    Draft --> Draft : Cập nhật & Tệp (CTR-01)
    Draft --> Submitted : Gửi duyệt (CTR-02, Idempotency-Key)
    Submitted --> UnderReview : Duyệt bước trung gian (còn bước sau)
    Submitted --> Approved : Duyệt bước cuối (quy trình 1 bước - APR-05)
    UnderReview --> UnderReview : Duyệt bước trung gian tiếp theo
    UnderReview --> Approved : Duyệt bước cuối (APR-05)
    Submitted --> RevisionRequested : Yêu cầu chỉnh sửa (APR-03, APR-04)
    UnderReview --> RevisionRequested : Yêu cầu chỉnh sửa (APR-03, APR-04)
    RevisionRequested --> RevisionRequested : Chỉnh sửa & Tệp (CTR-01)
    RevisionRequested --> Submitted : Gửi duyệt lại (tạo WorkflowInstance mới)
    Submitted --> Rejected : Từ chối (APR-03, APR-04)
    UnderReview --> Rejected : Từ chối (APR-03, APR-04)
    Rejected --> [*] : Khóa vĩnh viễn (chỉ cho nhân bản Draft mới - CTR-04)
```

---

## 4. Ma trận Phân quyền RBAC & Phân quyền Ngữ cảnh (`APR-01`)

| Endpoint | `Sales` | `Operations` | `Accounting` | `Legal` | `Management` | `Admin` | Ghi chú ngữ cảnh |
| :--- | :---: | :---: | :---: | :---: | :---: | :---: | :--- |
| `GET /api/document-types` | Xem | Xem | Xem | Xem | Xem | **Xem** | Mọi nhân viên đăng nhập |
| `POST/PUT /api/document-types/**` | `403` | `403` | `403` | `403` | `403` | **Có** | Chỉ Quản trị hệ thống |
| `GET /api/workflow-definitions/**` | Xem | Xem | Xem | Xem | Xem | **Xem** | Phục vụ hiển thị bước duyệt khi Submit |
| `POST/PUT/PATCH /api/workflow-definitions/**` | `403` | `403` | `403` | `403` | `403` | **Có** | Chỉ Quản trị hệ thống |
| `POST /api/contracts/{id}/submit` | **Có** | `403` | `403` | `403` | `403` | **Có** | Áp dụng `CTR-02`, `CTR-03`, `CTR-04` |
| `POST /api/contracts/{id}/clone` | **Có** | `403` | `403` | `403` | `403` | **Có** | Chỉ áp dụng cho hợp đồng `Rejected` (`CTR-04`) |
| `GET /api/approvals/pending` | Theo gán | Theo gán | Theo gán | Theo gán | Theo gán | Theo gán | Chỉ trả các bước có `assigneeUserId == currentUser` |
| `GET /api/approvals/instances/{id}`, `by-document` | Xem | Xem | Xem | Xem | Xem | Xem | Xem tiến độ & lịch sử các bước duyệt |
| `POST /api/approvals/.../approve\|reject\|request-revision` | **Chỉ Assignee** | **Chỉ Assignee** | **Chỉ Assignee** | **Chỉ Assignee** | **Chỉ Assignee** | **Chỉ Assignee** | **`APR-01`**: Kiểm tra `step.AssigneeUserId == currentUser.UserId` (sai → `403 APPROVAL_NOT_ASSIGNEE`) |

---

## 5. Đặc tả Cơ sở Dữ liệu Workflow 2 Tầng (Migration Sprint 03)

### 5.1. Tầng 1 — Định nghĩa Loại hồ sơ & Quy trình

#### a) Bảng `document_types`
| Cột CSDL | Thuộc tính C# | Kiểu dữ liệu | Bắt buộc | Ràng buộc |
| :--- | :--- | :--- | :---: | :--- |
| `id` | `Id` | `UUID` | Có | Primary Key |
| `code` | `Code` | `VARCHAR(50)` | Có | `UNIQUE` (`ux_document_types_code`), chữ in hoa |
| `name` | `Name` | `VARCHAR(150)` | Có | Tên hiển thị tiếng Việt |
| `code_prefix` | `CodePrefix` | `VARCHAR(20)` | Có | Tiền tố mã hồ sơ (`HD`, `PL`, `BG`, `BTT`) |
| `requires_approval` | `RequiresApproval` | `BOOLEAN` | Có | Mặc định `true` |
| `requires_esign` | `RequiresESign` | `BOOLEAN` | Có | Mặc định `false` |
| `is_active` | `IsActive` | `BOOLEAN` | Có | Mặc định `true` |
| `description` | `Description` | `VARCHAR(500)` | Không | Mô tả nghiệp vụ |
| `created_at` | `CreatedAt` | `TIMESTAMPTZ` | Có | UTC |
| `updated_at` | `UpdatedAt` | `TIMESTAMPTZ` | Không | UTC |

#### b) Bảng `workflow_definitions`
| Cột CSDL | Thuộc tính C# | Kiểu dữ liệu | Bắt buộc | Ràng buộc & Chỉ mục |
| :--- | :--- | :--- | :---: | :--- |
| `id` | `Id` | `UUID` | Có | Primary Key |
| `document_type_id` | `DocumentTypeId` | `UUID` | Có | FK → `document_types(id)` (`RESTRICT`) |
| `name` | `Name` | `VARCHAR(200)` | Có | Tên quy trình |
| `version` | `Version` | `INTEGER` | Có | `>= 1`, `UNIQUE(document_type_id, version)` |
| `is_active` | `IsActive` | `BOOLEAN` | Có | Partial Unique Index `ux_workflow_definitions_active_doc_type` trên `(document_type_id) WHERE is_active = true` |
| `description` | `Description` | `VARCHAR(500)` | Không | Ghi chú phiên bản |
| `created_by` | `CreatedBy` | `VARCHAR(100)` | Có | Trích xuất từ JWT |
| `created_at` | `CreatedAt` | `TIMESTAMPTZ` | Có | UTC |
| `updated_at` | `UpdatedAt` | `TIMESTAMPTZ` | Không | UTC |

#### c) Bảng `workflow_step_definitions`
| Cột CSDL | Thuộc tính C# | Kiểu dữ liệu | Bắt buộc | Ràng buộc |
| :--- | :--- | :--- | :---: | :--- |
| `id` | `Id` | `UUID` | Có | Primary Key |
| `workflow_definition_id` | `WorkflowDefinitionId` | `UUID` | Có | FK → `workflow_definitions(id)` (`CASCADE`) |
| `step_order` | `StepOrder` | `INTEGER` | Có | `>= 1`, `UNIQUE(workflow_definition_id, step_order)` |
| `step_name` | `StepName` | `VARCHAR(150)` | Có | Tên bước duyệt |
| `required_role` | `RequiredRole` | `VARCHAR(30)` | Có | `CHECK (required_role IN ('Sales','Operations','Accounting','Legal','Management','Admin'))` |
| `default_assignee_user_id` | `DefaultAssigneeUserId` | `UUID` | Không | FK → `users(id)` (`SET NULL`) |
| `allow_reassign` | `AllowReassign` | `BOOLEAN` | Có | Mặc định `true` |
| `created_at` | `CreatedAt` | `TIMESTAMPTZ` | Có | UTC |

### 5.2. Tầng 2 — Thể hiện Thực thi (Runtime Snapshot)

#### d) Bảng `workflow_instances`
| Cột CSDL | Thuộc tính C# | Kiểu dữ liệu | Bắt buộc | Ràng buộc & Chỉ mục |
| :--- | :--- | :--- | :---: | :--- |
| `id` | `Id` | `UUID` | Có | Primary Key |
| `document_type_code` | `DocumentTypeCode` | `VARCHAR(50)` | Có | VD: `CONTRACT` |
| `document_id` | `DocumentId` | `UUID` | Có | Khóa định danh hồ sơ nguồn |
| `document_code` | `DocumentCode` | `VARCHAR(50)` | Có | Snapshot mã hồ sơ (VD: `HD-2026-001`) |
| `document_title` | `DocumentTitle` | `VARCHAR(255)` | Có | Snapshot tên hồ sơ |
| `workflow_definition_id` | `WorkflowDefinitionId` | `UUID` | Có | FK → `workflow_definitions(id)` (`RESTRICT`) |
| `workflow_definition_version` | `WorkflowDefinitionVersion` | `INTEGER` | Có | Snapshot số phiên bản quy trình |
| `status` | `Status` | `VARCHAR(30)` | Có | `CHECK (status IN ('InProgress','Approved','Rejected','RevisionRequested','Cancelled'))` |
| `current_step_order` | `CurrentStepOrder` | `INTEGER` | Có | Thứ tự bước đang xử lý (`1..N`) |
| `submitted_by_user_id` | `SubmittedByUserId` | `UUID` | Có | FK → `users(id)` (`RESTRICT`) |
| `submitted_by_name` | `SubmittedByName` | `VARCHAR(150)` | Có | Snapshot `"{EmployeeCode} \| {FullName}"` |
| `submitted_at` | `SubmittedAt` | `TIMESTAMPTZ` | Có | UTC |
| `completed_at` | `CompletedAt` | `TIMESTAMPTZ` | Không | UTC khi kết thúc (`Approved`/`Rejected`/`RevisionRequested`) |
| `idempotency_key` | `IdempotencyKey` | `VARCHAR(100)` | Không | Chống double-submit |
| `version` | `Version` | `INTEGER` | Có | Optimistic concurrency token, mặc định `1` |

**Chỉ mục chống Double-Submit & Tra cứu nhanh trên `workflow_instances`**:
- `ux_workflow_instances_active_document`: `UNIQUE (document_type_code, document_id) WHERE status = 'InProgress'`
- `ux_workflow_instances_idempotency`: `UNIQUE (document_type_code, document_id, idempotency_key) WHERE idempotency_key IS NOT NULL`
- `ix_workflow_instances_document`: `(document_type_code, document_id, submitted_at DESC)`

#### e) Bảng `workflow_step_instances`
| Cột CSDL | Thuộc tính C# | Kiểu dữ liệu | Bắt buộc | Ràng buộc & Chỉ mục |
| :--- | :--- | :--- | :---: | :--- |
| `id` | `Id` | `UUID` | Có | Primary Key |
| `workflow_instance_id` | `WorkflowInstanceId` | `UUID` | Có | FK → `workflow_instances(id)` (`CASCADE`) |
| `step_order` | `StepOrder` | `INTEGER` | Có | `UNIQUE(workflow_instance_id, step_order)` |
| `step_name` | `StepName` | `VARCHAR(150)` | Có | Snapshot tên bước |
| `required_role` | `RequiredRole` | `VARCHAR(30)` | Có | Snapshot vai trò yêu cầu |
| `assignee_user_id` | `AssigneeUserId` | `UUID` | Có | FK → `users(id)` (`RESTRICT`) — cốt lõi `APR-01` |
| `assignee_name` | `AssigneeName` | `VARCHAR(150)` | Có | Snapshot `"{EmployeeCode} \| {FullName}"` |
| `status` | `Status` | `VARCHAR(30)` | Có | `CHECK (status IN ('Pending','InProgress','Approved','Rejected','RevisionRequested','Skipped'))` |
| `decision` | `Decision` | `VARCHAR(30)` | Không | `Approve` / `Reject` / `RequestRevision` |
| `comment` | `Comment` | `TEXT` | Không | Nhận xét / lý do xử lý (`APR-03`) |
| `acted_by_user_id` | `ActedByUserId` | `UUID` | Không | FK → `users(id)` (`RESTRICT`) |
| `acted_by_name` | `ActedByName` | `VARCHAR(150)` | Không | Snapshot người thao tác |
| `acted_at` | `ActedAt` | `TIMESTAMPTZ` | Không | UTC |
| `version` | `Version` | `INTEGER` | Có | Optimistic concurrency token, mặc định `1` |

- Chỉ mục inbox: `ix_workflow_step_instances_assignee_status` trên `(assignee_user_id, status)`.

### 5.3. Dữ liệu Khởi tạo Bổ sung (Seed Data Sprint 03)
- **Bảo toàn 100%** 3 khách hàng Sprint 01 và 6 tài khoản Sprint 02.
- **Tài khoản Ban Giám đốc thứ 2** (phục vụ demo & kiểm thử tự động `APR-01` — Manager A vs Manager B):
  - `BGD-002` | `lan.nguyen` | `Nguyễn Thị Lan` | `lan.nguyen@abclogistics.vn` | Role: `Management` | `Ban Giám đốc` | Mật khẩu Dev/Test: `Director@123`.
- **4 Loại hồ sơ mặc định (`document_types`)**:
  - `CONTRACT` — *Hợp đồng dịch vụ* (`HD`, `requiresApproval=true`, `requiresESign=true`)
  - `ADDENDUM` — *Phụ lục hợp đồng* (`PL`, `requiresApproval=true`, `requiresESign=true`)
  - `PRICE_LIST` — *Bảng giá dịch vụ* (`BG`, `requiresApproval=true`, `requiresESign=false`)
  - `PAYMENT_STATEMENT` — *Bảng thanh toán* (`BTT`, `requiresApproval=true`, `requiresESign=true`)
- **1 Quy trình mặc định đang kích hoạt cho `CONTRACT`** (*Quy trình phê duyệt hợp đồng tiêu chuẩn*, `version = 1`, `isActive = true`):
  - Bước 1: *Rà soát pháp chế* — `requiredRole = Legal`, `defaultAssignee = dung.pham` (`NV-PC-001`), `allowReassign = true`.
  - Bước 2: *Phê duyệt Ban Giám đốc* — `requiredRole = Management`, `defaultAssignee = huy.vo` (`BGD-001`), `allowReassign = true`.

---

## 6. Hợp đồng Giao tiếp RESTful API (API Contract Sprint 03)

### 6.1. Nhóm API Danh mục Loại hồ sơ (`/api/document-types`)
- **`GET /api/document-types?activeOnly=false`** (`[Authorize]`)
  - Trả `200 OK`: danh sách `DocumentTypeDto[]` gồm `id, code, name, codePrefix, requiresApproval, requiresESign, isActive, description, activeWorkflowDefinitionId, activeWorkflowName, createdAt, updatedAt`.
- **`POST /api/document-types`** (`[Authorize(Roles = "Admin")]`)
  - Request: `{ code, name, codePrefix, requiresApproval, requiresESign, description }`
  - Response: `201 Created` (`DocumentTypeDto`); trùng `code` → `409 DOCUMENT_TYPE_CODE_EXISTS`.
- **`PUT /api/document-types/{id}`** (`[Authorize(Roles = "Admin")]`)
  - Request: `{ name, codePrefix, requiresApproval, requiresESign, isActive, description }` (`code` bất biến).
  - Response: `200 OK` (`DocumentTypeDto`); không tồn tại → `404 DOCUMENT_TYPE_NOT_FOUND`.

### 6.2. Nhóm API Quy trình Phê duyệt Động (`/api/workflow-definitions`)
- **`GET /api/workflow-definitions?documentTypeCode=CONTRACT&activeOnly=false`** (`[Authorize]`)
  - Trả `200 OK`: danh sách `WorkflowDefinitionDto[]` kèm mảng `steps` đã sắp xếp tăng dần theo `stepOrder` (có sẵn `defaultAssigneeName`, `defaultAssigneeEmployeeCode`).
- **`GET /api/workflow-definitions/{id}`** (`[Authorize]`)
  - Trả `200 OK` (`WorkflowDefinitionDto`) hoặc `404 WORKFLOW_DEFINITION_NOT_FOUND`.
- **`POST /api/workflow-definitions`** (`[Authorize(Roles = "Admin")]`)
  - Request:
    ```json
    {
      "documentTypeId": "uuid",
      "name": "Quy trình duyệt hợp đồng giá trị cao",
      "description": "Áp dụng cho hợp đồng trên 500 triệu VND",
      "activateImmediately": true,
      "steps": [
        { "stepOrder": 1, "stepName": "Rà soát pháp chế", "requiredRole": "Legal", "defaultAssigneeUserId": "uuid", "allowReassign": true },
        { "stepOrder": 2, "stepName": "Phê duyệt Ban Giám đốc", "requiredRole": "Management", "defaultAssigneeUserId": "uuid", "allowReassign": true }
      ]
    }
    ```
  - Kiểm tra: `steps.Count >= 1`, `stepOrder` liên tiếp `1..N`, `requiredRole` hợp lệ, nếu có `defaultAssigneeUserId` thì user phải tồn tại, `Active` và có đúng `role == requiredRole` (sai → `422 INVALID_STEP_ASSIGNEE`). Tự động tăng `version = max(version) + 1`.
  - Response: `201 Created` (`WorkflowDefinitionDto`).
- **`PUT /api/workflow-definitions/{id}`** (`[Authorize(Roles = "Admin")]`)
  - Cập nhật `name`, `description` và danh sách `steps` của định nghĩa quy trình (không ảnh hưởng các `WorkflowInstance` đã sinh trước đó).
  - Response: `200 OK` (`WorkflowDefinitionDto`).
- **`PATCH /api/workflow-definitions/{id}/activate`** (`[Authorize(Roles = "Admin")]`)
  - Chuyển quy trình đích sang `isActive = true`, đồng thời hủy kích hoạt quy trình cũ cùng `documentTypeId` trong cùng transaction.
  - Response: `200 OK` (`WorkflowDefinitionDto`).

### 6.3. Nhóm API Gửi duyệt & Nhân bản Hợp đồng (`/api/contracts`)
- **`POST /api/contracts/{id}/submit`** (`[Authorize(Roles = "Sales,Admin")]`)
  - Optional Header: `Idempotency-Key: <string <= 100 chars>`
  - Request Body (tùy chọn):
    ```json
    {
      "note": "Trình duyệt hợp đồng dịch vụ vận tải container năm 2026",
      "stepAssignees": [
        { "stepOrder": 2, "assigneeUserId": "uuid-cua-huy-vo-hoac-lan-nguyen" }
      ]
    }
    ```
  - Response:
    - `201 Created` (lần gửi mới) hoặc `200 OK` (phát lại do trùng `Idempotency-Key` hợp lệ):
      ```json
      {
        "contractId": "uuid",
        "contractCode": "HD-2026-001",
        "contractStatus": "Submitted",
        "isIdempotentReplay": false,
        "workflowInstance": {
          "id": "uuid",
          "documentTypeCode": "CONTRACT",
          "documentId": "uuid",
          "documentCode": "HD-2026-001",
          "documentTitle": "Hợp đồng vận tải 001",
          "workflowDefinitionId": "uuid",
          "workflowDefinitionVersion": 1,
          "status": "InProgress",
          "currentStepOrder": 1,
          "submittedByName": "NV-KD-001 | Nguyễn Văn An",
          "submittedAt": "2026-12-15T10:00:00Z",
          "steps": [ ... ]
        }
      }
      ```
- **`POST /api/contracts/{id}/clone`** (`[Authorize(Roles = "Sales,Admin")]`)
  - Chỉ cho phép khi hợp đồng nguồn có trạng thái `Rejected` (`CTR-04`; trạng thái khác → `422 CONTRACT_CLONE_FORBIDDEN`).
  - Tạo hợp đồng mới ở trạng thái `Draft` sao chép thông tin thương mại từ bản bị từ chối (cấp mã hợp đồng mới `HD-YYYY-NNN`, `createdBy` lấy từ JWT hiện tại, ghi Audit Log `CLONE`).
  - Response: `201 Created` (`ContractDetailDto`).

### 6.4. Nhóm API Phê duyệt Tổng quát (`/api/approvals`)
- **`GET /api/approvals/pending?documentTypeCode=&search=&page=1&pageSize=10`** (`[Authorize]`)
  - Chỉ trả các `PendingApprovalItemDto` mà `step.AssigneeUserId == currentUser.UserId` và `step.Status == InProgress` và `instance.Status == InProgress`.
  - Mỗi phần tử gồm: `workflowInstanceId`, `stepInstanceId`, `stepOrder`, `totalSteps`, `stepName`, `requiredRole`, `documentTypeCode`, `documentId`, `documentCode`, `documentTitle`, `customerName`, `contractValue`, `submittedByName`, `submittedAt`, `instanceVersion`, `stepVersion`.
- **`GET /api/approvals/instances/{instanceId}`** (`[Authorize]`)
  - Trả chi tiết `WorkflowInstanceDto` kèm toàn bộ mảng `steps` (thứ tự `1..N`, assignee, status, decision, comment, actedByName, actedAt) và cờ `canCurrentUserAct` cho từng bước.
- **`GET /api/approvals/by-document?documentTypeCode=CONTRACT&documentId={id}`** (`[Authorize]`)
  - Trả danh sách tất cả `WorkflowInstanceDto[]` của hồ sơ theo thứ tự mới nhất trước (hỗ trợ xem cả các vòng duyệt trước khi bị `RevisionRequested` hoặc `Rejected`).
- **`POST /api/approvals/instances/{instanceId}/steps/{stepInstanceId}/approve`** (`[Authorize]`)
  - Request: `{ "comment": "Đồng ý điều khoản", "expectedVersion": 1 }` (`comment` và `expectedVersion` đều tùy chọn).
  - Response: `200 OK` (`ApprovalActionResultDto`: `workflowInstance`, `documentStatus`).
- **`POST /api/approvals/instances/{instanceId}/steps/{stepInstanceId}/reject`** (`[Authorize]`)
  - Request: `{ "comment": "Điều khoản phạt vi phạm chưa phù hợp quy định công ty.", "expectedVersion": 1 }` (`comment` **bắt buộc**, `>= 5` ký tự).
  - Response: `200 OK` (`ApprovalActionResultDto`: `documentStatus = "Rejected"`).
- **`POST /api/approvals/instances/{instanceId}/steps/{stepInstanceId}/request-revision`** (`[Authorize]`)
  - Request: `{ "comment": "Đề nghị bổ sung phụ lục bảng cước vận tải chi tiết.", "expectedVersion": 1 }` (`comment` **bắt buộc**, `>= 5` ký tự).
  - Response: `200 OK` (`ApprovalActionResultDto`: `documentStatus = "RevisionRequested"`).

---

## 7. Danh mục Mã lỗi Chuẩn hóa RFC 7807 (`ProblemDetails`)

| HTTP Status | `errorCode` | Ngữ cảnh phát sinh | Quy tắc liên quan |
| :---: | :--- | :--- | :---: |
| `403` | `APPROVAL_NOT_ASSIGNEE` | Người đăng nhập không phải là `AssigneeUserId` được giao ở bước hiện tại | `APR-01` |
| `404` | `DOCUMENT_TYPE_NOT_FOUND` | Không tìm thấy loại hồ sơ | `PB-08` |
| `404` | `WORKFLOW_DEFINITION_NOT_FOUND` | Không tìm thấy định nghĩa quy trình hoặc chưa có quy trình kích hoạt | `PB-08`, `PB-09` |
| `404` | `WORKFLOW_INSTANCE_NOT_FOUND` | Không tìm thấy phiên quy trình hoặc bước duyệt | `PB-10` |
| `409` | `DOCUMENT_TYPE_CODE_EXISTS` | Trùng mã loại hồ sơ (`code`) | `PB-08` |
| `409` | `WORKFLOW_ALREADY_IN_PROGRESS` | Hồ sơ đang có 1 phiên quy trình `InProgress` (chống double-submit) | `PB-09`, Mục 5.5 |
| `409` | `APPROVAL_STEP_NOT_ACTIONABLE` | Bước chưa tới lượt (`Pending`), đã hoàn tất hoặc phiên quy trình đã kết thúc | `APR-02` |
| `409` | `CONCURRENCY_CONFLICT` | Xung đột cập nhật đồng thời (`expectedVersion` lệch hoặc race condition) | `PB-10`, Mục 5.5 |
| `422` | `INVALID_WORKFLOW_STEPS` | Quy trình không có bước nào hoặc `stepOrder` không liên tiếp `1..N` | `PB-08` |
| `422` | `INVALID_STEP_ASSIGNEE` | Người được giao không tồn tại, đang `Locked` hoặc sai vai trò `requiredRole` | `PB-08`, `PB-09` |
| `422` | `CONTRACT_SUBMIT_FORBIDDEN` | Hợp đồng không ở trạng thái `Draft` hoặc `RevisionRequested` | `CTR-02`, `CTR-03` |
| `422` | `CONTRACT_ATTACHMENT_REQUIRED` | Hợp đồng chưa có tệp đính kèm nào khi gửi duyệt | `CTR-02` |
| `422` | `CONTRACT_REJECTED_IMMUTABLE` | Cố chỉnh sửa hoặc gửi duyệt lại trực tiếp hợp đồng đã `Rejected` | `CTR-04` |
| `422` | `CONTRACT_CLONE_FORBIDDEN` | Chỉ cho phép nhân bản tạo bản nháp mới từ hợp đồng `Rejected` | `CTR-04` |
| `422` | `COMMENT_REQUIRED` | Thiếu lý do hoặc lý do ngắn hơn 5 ký tự khi Từ chối / Yêu cầu chỉnh sửa | `APR-03` |

---

## 8. Chuẩn hóa Hành động Ghi nhận Nhật ký (`audit_logs`) Sprint 03

Bổ sung các mã `entityType` (`DocumentType`, `WorkflowDefinition`, `WorkflowInstance`) và mã `action` vào bảng `audit_logs` hiện có (giữ nguyên tính bất biến append-only):
- `CREATE`, `UPDATE`, `ACTIVATE` cho `DocumentType` và `WorkflowDefinition`.
- `SUBMIT` (trên `Contract`: `Draft`/`RevisionRequested` → `Submitted`, lưu `workflowInstanceId` & danh sách assignee trong `newValuesJson`).
- `CLONE` (trên `Contract` mới: `—` → `Draft`, lưu `sourceContractId` / `sourceContractCode` trong `note` và `newValuesJson`).
- `APPROVE_STEP` (bước trung gian: `Submitted`/`UnderReview` → `UnderReview`), `APPROVE` (bước cuối: `Submitted`/`UnderReview` → `Approved`), `REJECT` (`→ Rejected`), `REQUEST_REVISION` (`→ RevisionRequested`) kèm `comment` và thông tin bước duyệt trong `newValuesJson`.
