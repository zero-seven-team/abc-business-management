# Thiết kế Kỹ thuật UML: Sơ đồ Lớp (Class Diagram), Sơ đồ Tuần tự (Sequence Diagram) & Sơ đồ Trạng thái — Sprint 03

| Thông tin tài liệu | Chi tiết |
| :--- | :--- |
| **Dự án** | Hệ thống Quản trị Kinh doanh — Công ty ABC (`ABC Business Management`) |
| **Sprint** | Sprint 03 (Milestone `#3`) |
| **Hạng mục (Product Backlog)** | `PB-08 (#66)`, `PB-09 (#67)`, `PB-10 (#68)` |
| **Mã công việc** | `TASK-46` — Vẽ Class Diagram và Sequence Diagrams cho Dynamic Workflow & Phê duyệt Sprint 03 (Issue `#78`) |
| **Người thực hiện** | Thạch Ý (`ThachY-23120411`) |
| **Tài liệu tham chiếu** | [`sprint-03-spec.md`](../specs/sprint-03-spec.md), [`use-case-sprint-03.md`](./use-case-sprint-03.md), [`class-sequence-sprint-02.md`](./class-sequence-sprint-02.md) |
| **Phiên bản** | `v1.0` |

---

## 1. Tổng quan Kiến trúc Kỹ thuật Sprint 03

Sprint 03 mở rộng nền tảng Clean Architecture 4 tầng (`Domain` → `Application` → `Infrastructure` → `Api`) với **Động cơ Quy trình Phê duyệt Động 2 tầng (2-Tier Dynamic Workflow Engine)** nhằm loại bỏ hoàn toàn logic `if/else` cứng theo số bước hoặc theo loại chứng từ:

1. **Tầng 1 — Cấu hình (Configuration Tier, `PB-08`)**:
   - Gồm `DocumentType`, `WorkflowDefinition` và `WorkflowStepDefinition`.
   - Tại một thời điểm, mỗi loại hồ sơ chỉ có tối đa 1 định nghĩa quy trình ở trạng thái kích hoạt (`ux_workflow_definitions_active_doc_type`).
   - Hỗ trợ thay đổi số bước (1 bước, 2 bước, 3 bước...) và người duyệt mặc định qua API quản trị mà không sửa mã nguồn.
2. **Tầng 2 — Thực thi (Execution Snapshot Tier, `PB-09`, `PB-10`)**:
   - Gồm `WorkflowInstance` và `WorkflowStepInstance`.
   - Tại thời điểm gửi duyệt (`Submit`), Engine sao chép nguyên vẹn (snapshot) danh sách bước, vai trò yêu cầu và `AssigneeUserId` cụ thể từ định nghĩa đang kích hoạt sang bảng thực thi. Nhờ đó việc Admin thay đổi quy trình sau này không bao giờ làm sai lệch các hồ sơ đang chạy dở.
3. **Điểm mở rộng đa chứng từ (`IDocumentApprovalHandler`)**:
   - `WorkflowEngineService` không phụ thuộc trực tiếp vào logic nghiệp vụ riêng của `Contract`, mà điều phối thông qua giao diện trừu tượng `IDocumentApprovalHandler` (được triển khai bởi `ContractDocumentApprovalHandler` ở Sprint 03 và tái sử dụng cho Bảng giá Sprint 05, Bảng thanh toán Sprint 06, Phụ lục Sprint 08).
4. **Cơ chế An toàn Đồng thời (Idempotency & Concurrency Control)**:
   - **Chống Double-Submit (`PB-09`)**: Transaction PostgreSQL + khóa phiên `pg_advisory_xact_lock` theo `(documentTypeCode, documentId)` + 2 chỉ mục duy nhất một phần (`ux_workflow_instances_active_document` và `ux_workflow_instances_idempotency`).
   - **Chống Race Condition (`PB-10`)**: Transaction PostgreSQL + khóa hàng `SELECT id FROM workflow_instances WHERE id = @id FOR UPDATE` + kiểm soát phiên bản lạc quan (`Version` concurrency token & `expectedVersion`).

---

## 2. Sơ đồ Lớp Mở rộng (UML Class Diagram — Sprint 03)

```mermaid
classDiagram
    direction TB

    class DocumentType {
        +Guid Id
        +string Code
        +string Name
        +string CodePrefix
        +bool RequiresApproval
        +bool RequiresESign
        +bool IsActive
        +string? Description
        +ICollection~WorkflowDefinition~ WorkflowDefinitions
    }

    class WorkflowDefinition {
        +Guid Id
        +Guid DocumentTypeId
        +string Name
        +int Version
        +bool IsActive
        +string? Description
        +string CreatedBy
        +DocumentType? DocumentType
        +ICollection~WorkflowStepDefinition~ Steps
    }

    class WorkflowStepDefinition {
        +Guid Id
        +Guid WorkflowDefinitionId
        +int StepOrder
        +string StepName
        +string RequiredRole
        +Guid? DefaultAssigneeUserId
        +bool AllowReassign
        +DateTime CreatedAt
        +User? DefaultAssigneeUser
    }

    class WorkflowInstance {
        +Guid Id
        +string DocumentTypeCode
        +Guid DocumentId
        +string DocumentCode
        +string DocumentTitle
        +Guid WorkflowDefinitionId
        +int WorkflowDefinitionVersion
        +string Status
        +int CurrentStepOrder
        +Guid SubmittedByUserId
        +string SubmittedByName
        +DateTime SubmittedAt
        +DateTime? CompletedAt
        +string? IdempotencyKey
        +int Version
        +ICollection~WorkflowStepInstance~ Steps
    }

    class WorkflowStepInstance {
        +Guid Id
        +Guid WorkflowInstanceId
        +int StepOrder
        +string StepName
        +string RequiredRole
        +Guid AssigneeUserId
        +string AssigneeName
        +string Status
        +string? Decision
        +string? Comment
        +Guid? ActedByUserId
        +string? ActedByName
        +DateTime? ActedAt
        +int Version
    }

    class IDocumentTypeService {
        <<interface>>
        +GetAllAsync(bool activeOnly) Task~IReadOnlyList~DocumentTypeResponse~~
        +CreateAsync(CreateDocumentTypeRequest) Task~DocumentTypeResponse~
        +UpdateAsync(Guid id, UpdateDocumentTypeRequest) Task~DocumentTypeResponse~
    }

    class IWorkflowDefinitionService {
        <<interface>>
        +GetAllAsync(string? documentTypeCode, bool activeOnly) Task~IReadOnlyList~WorkflowDefinitionResponse~~
        +GetByIdAsync(Guid id) Task~WorkflowDefinitionResponse~
        +GetEligibleAssigneesAsync(string? role) Task~IReadOnlyList~WorkflowAssigneeOptionResponse~~
        +CreateAsync(CreateWorkflowDefinitionRequest) Task~WorkflowDefinitionResponse~
        +UpdateAsync(Guid id, UpdateWorkflowDefinitionRequest) Task~WorkflowDefinitionResponse~
        +ActivateAsync(Guid id) Task~WorkflowDefinitionResponse~
    }

    class IWorkflowEngineService {
        <<interface>>
        +SubmitDocumentAsync(SubmitDocumentWorkflowInput) Task~SubmitWorkflowResult~
        +GetPendingApprovalsAsync(PendingApprovalQueryRequest) Task~PagedResult~PendingApprovalItemResponse~~
        +GetInstanceByIdAsync(Guid instanceId) Task~WorkflowInstanceResponse~
        +GetInstancesByDocumentAsync(string documentTypeCode, Guid documentId) Task~IReadOnlyList~WorkflowInstanceResponse~~
        +ApproveStepAsync(Guid instanceId, Guid stepInstanceId, ApprovalDecisionRequest) Task~ApprovalActionResultResponse~
        +RejectStepAsync(Guid instanceId, Guid stepInstanceId, ApprovalDecisionRequest) Task~ApprovalActionResultResponse~
        +RequestRevisionAsync(Guid instanceId, Guid stepInstanceId, ApprovalDecisionRequest) Task~ApprovalActionResultResponse~
    }

    class IDocumentApprovalHandler {
        <<interface>>
        +string DocumentTypeCode
        +GetCurrentStatusAsync(Guid documentId) Task~string?~
        +ValidateForSubmitAsync(Guid documentId) Task~DocumentApprovalSnapshot~
        +OnWorkflowSubmittedAsync(Guid documentId, Guid workflowInstanceId) Task~DocumentStatusTransition~
        +OnWorkflowStepApprovedAsync(Guid documentId, Guid workflowInstanceId, int completedStepOrder, int nextStepOrder) Task~DocumentStatusTransition~
        +OnWorkflowApprovedAsync(Guid documentId, Guid workflowInstanceId) Task~DocumentStatusTransition~
        +OnWorkflowRejectedAsync(Guid documentId, Guid workflowInstanceId, string reason) Task~DocumentStatusTransition~
        +OnWorkflowRevisionRequestedAsync(Guid documentId, Guid workflowInstanceId, string reason) Task~DocumentStatusTransition~
    }

    class DocumentTypeService
    class WorkflowDefinitionService
    class WorkflowEngineService
    class ContractDocumentApprovalHandler
    class ContractService {
        +SubmitAsync(Guid id, SubmitContractRequest, string? idempotencyKey) Task~SubmitContractResponse~
        +CloneAsync(Guid id) Task~ContractDetailResponse~
    }

    class DocumentTypesController
    class WorkflowDefinitionsController
    class ContractsController
    class ApprovalsController

    DocumentType "1" --> "0..*" WorkflowDefinition : configures
    WorkflowDefinition "1" *-- "1..*" WorkflowStepDefinition : defines steps
    WorkflowDefinition "1" --> "0..*" WorkflowInstance : instantiates
    WorkflowInstance "1" *-- "1..*" WorkflowStepInstance : tracks execution

    IDocumentTypeService <|.. DocumentTypeService
    IWorkflowDefinitionService <|.. WorkflowDefinitionService
    IWorkflowEngineService <|.. WorkflowEngineService
    IDocumentApprovalHandler <|.. ContractDocumentApprovalHandler

    DocumentTypesController --> IDocumentTypeService
    WorkflowDefinitionsController --> IWorkflowDefinitionService
    ContractsController --> ContractService
    ContractService --> IWorkflowEngineService : delegates submit
    ApprovalsController --> IWorkflowEngineService
    WorkflowEngineService --> IDocumentApprovalHandler : dispatches lifecycle hooks
```

---

## 3. Các Sơ đồ Tuần tự (UML Sequence Diagrams — Sprint 03)

### 3.1. `PB-08` — Cấu hình & Kích hoạt Quy trình Phê duyệt Động (`POST /api/workflow-definitions` & `PATCH /activate`)

```mermaid
sequenceDiagram
    autonumber
    actor Admin as Quản trị viên (Admin)
    participant Ctrl as WorkflowDefinitionsController
    participant Svc as WorkflowDefinitionService
    participant Audit as AuditLogService
    participant DB as PostgreSQL

    Admin->>Ctrl: POST /api/workflow-definitions {documentTypeId, name, activateImmediately, steps[]}
    Ctrl->>Svc: CreateAsync(request)
    Svc->>DB: Kiểm tra DocumentType tồn tại
    alt DocumentType không tồn tại
        DB-->>Svc: null
        Svc-->>Ctrl: DomainException(404 DOCUMENT_TYPE_NOT_FOUND)
        Ctrl-->>Admin: 404 ProblemDetails
    else DocumentType hợp lệ
        Svc->>Svc: Kiểm tra steps.Count >= 1, stepOrder liên tiếp 1..N, requiredRole hợp lệ
        alt Cấu hình bước không hợp lệ
            Svc-->>Ctrl: DomainException(422 INVALID_WORKFLOW_STEPS)
            Ctrl-->>Admin: 422 ProblemDetails
        else Kiểm tra DefaultAssigneeUserId (nếu có)
            Svc->>DB: Truy vấn danh sách Users theo DefaultAssigneeUserId
            alt User không tồn tại / Locked / sai RequiredRole
                Svc-->>Ctrl: DomainException(422 INVALID_STEP_ASSIGNEE)
                Ctrl-->>Admin: 422 ProblemDetails
            else Tất cả bước & người duyệt hợp lệ
                Svc->>DB: BEGIN TRANSACTION
                Svc->>DB: SELECT MAX(version) FROM workflow_definitions WHERE document_type_id = @id
                opt activateImmediately == true
                    Svc->>DB: UPDATE workflow_definitions SET is_active = false WHERE document_type_id = @id AND is_active = true
                end
                Svc->>DB: INSERT workflow_definitions (version = max + 1) & workflow_step_definitions
                Svc->>Audit: AddEntry(EntityType="WorkflowDefinition", Action="CREATE")
                Svc->>DB: SaveChangesAsync() & COMMIT
                Svc-->>Ctrl: WorkflowDefinitionResponse
                Ctrl-->>Admin: 201 Created
            end
        end
    end
```

---

### 3.2. `PB-09` — Gửi duyệt Hợp đồng & Chống Double-Submit (`POST /api/contracts/{id}/submit`)

```mermaid
sequenceDiagram
    autonumber
    actor Sales as Chuyên viên Kinh doanh (Sales)
    participant Ctrl as ContractsController
    participant CSvc as ContractService
    participant Engine as WorkflowEngineService
    participant Handler as ContractDocumentApprovalHandler
    participant Audit as AuditLogService
    participant DB as PostgreSQL

    Sales->>Ctrl: POST /api/contracts/{id}/submit (Header: Idempotency-Key, Body: note, stepAssignees)
    Ctrl->>CSvc: SubmitAsync(id, request, idempotencyKey)
    CSvc->>Engine: SubmitDocumentAsync(documentTypeCode="CONTRACT", documentId=id, ...)
    Engine->>DB: Kiểm tra DocumentType "CONTRACT" đang IsActive
    Engine->>DB: BEGIN TRANSACTION
    Engine->>DB: SELECT pg_advisory_xact_lock(hash("CONTRACT:" + id))
    Note over Engine,DB: Tuần tự hóa mọi request Submit đồng thời trên cùng 1 hợp đồng

    opt Có header Idempotency-Key
        Engine->>DB: Tìm WorkflowInstance trùng (CONTRACT, id, idempotencyKey)
        alt Đã tồn tại phiên gửi trước đó
            DB-->>Engine: WorkflowInstance hiện có
            Engine->>DB: COMMIT
            Engine-->>Ctrl: SubmitWorkflowResult(IsIdempotentReplay = true)
            Ctrl-->>Sales: 200 OK (cùng WorkflowInstanceId, không tạo trùng)
        end
    end

    Engine->>DB: Kiểm tra có WorkflowInstance nào đang Status = 'InProgress'
    alt Đã có phiên đang chạy
        Engine-->>Ctrl: DomainException(409 WORKFLOW_ALREADY_IN_PROGRESS)
        Ctrl-->>Sales: 409 ProblemDetails
    else Chưa có phiên đang chạy
        Engine->>Handler: ValidateForSubmitAsync(id)
        Handler->>DB: Tải Contract + Customer + Attachments
        Note over Handler: Kiểm tra CTR-04 (Rejected?), CTR-02 (Draft/RevisionRequested, KH Active, đủ trường & >= 1 tệp)
        alt Vi phạm CTR-02 hoặc CTR-04
            Handler-->>Engine: DomainException(422 CONTRACT_REJECTED_IMMUTABLE / CONTRACT_ATTACHMENT_REQUIRED / CONTRACT_SUBMIT_FORBIDDEN / CUSTOMER_INACTIVE)
            Ctrl-->>Sales: 422 ProblemDetails
        else Hợp đồng đủ điều kiện gửi duyệt
            Engine->>DB: Tải WorkflowDefinition đang IsActive cho CONTRACT + Steps
            Engine->>DB: Xác thực Assignee cho từng bước (Active + đúng RequiredRole)
            Engine->>DB: INSERT WorkflowInstance (InProgress, CurrentStepOrder=1) & WorkflowStepInstances (Step 1 InProgress, Step 2..N Pending)
            Engine->>Handler: OnWorkflowSubmittedAsync(id, instance.Id)
            Handler->>Handler: Contract.Status = "Submitted", UpdatedBy, UpdatedAt
            Engine->>Audit: AddEntry(EntityType="Contract", Action="SUBMIT", PreviousStatus -> "Submitted")
            Engine->>DB: SaveChangesAsync() & COMMIT
            Engine-->>CSvc: SubmitWorkflowResult(IsIdempotentReplay = false)
            CSvc-->>Ctrl: SubmitContractResponse
            Ctrl-->>Sales: 201 Created
        end
    end
```

---

### 3.3. `PB-10` — Phê duyệt Bước & Kiểm soát Concurrency / Ngữ cảnh (`POST /api/approvals/instances/{id}/steps/{stepId}/approve`)

```mermaid
sequenceDiagram
    autonumber
    actor Approver as Người phê duyệt (Pháp chế / Ban Giám đốc)
    participant Ctrl as ApprovalsController
    participant Engine as WorkflowEngineService
    participant Handler as ContractDocumentApprovalHandler
    participant Audit as AuditLogService
    participant DB as PostgreSQL

    Approver->>Ctrl: POST /api/approvals/instances/{instanceId}/steps/{stepId}/approve {comment, expectedVersion}
    Ctrl->>Engine: ApproveStepAsync(instanceId, stepId, request)
    Engine->>DB: BEGIN TRANSACTION
    Engine->>DB: SELECT id FROM workflow_instances WHERE id = @instanceId FOR UPDATE
    Note over Engine,DB: Khóa hàng chống Race Condition (2 request đồng thời trên cùng bước)
    Engine->>DB: Tải WorkflowInstance kèm toàn bộ Steps

    alt Instance hoặc Step không tồn tại
        Engine-->>Ctrl: DomainException(404 WORKFLOW_INSTANCE_NOT_FOUND)
        Ctrl-->>Approver: 404 ProblemDetails
    else Kiểm tra thứ tự khóa nghiệp vụ
        alt Assignee đúng nhưng expectedVersion lệch Version hiện tại
            Engine-->>Ctrl: DomainException(409 CONCURRENCY_CONFLICT)
            Ctrl-->>Approver: 409 ProblemDetails
        else Bước không InProgress hoặc sai CurrentStepOrder (APR-02)
            Engine-->>Ctrl: DomainException(409 APPROVAL_STEP_NOT_ACTIONABLE)
            Ctrl-->>Approver: 409 ProblemDetails
        else CurrentUserId != Step.AssigneeUserId (APR-01 — kể cả cùng Role hoặc Admin)
            Engine-->>Ctrl: DomainException(403 APPROVAL_NOT_ASSIGNEE)
            Ctrl-->>Approver: 403 ProblemDetails
        else Đủ điều kiện phê duyệt
            Engine->>Engine: Step.Status = Approved, Decision = Approve, ActedBy/At, Version++
            alt Còn bước kế tiếp (StepOrder > current)
                Engine->>Engine: NextStep.Status = InProgress, NextStep.Version++, Instance.CurrentStepOrder = NextStep.StepOrder, Instance.Version++
                Engine->>Handler: OnWorkflowStepApprovedAsync(documentId, instanceId, stepOrder, nextStepOrder)
                Handler->>Handler: Contract.Status = "UnderReview"
                Engine->>Audit: AddEntry(EntityType="Contract", Action="APPROVE_STEP", Submitted/UnderReview -> UnderReview)
            else Đã là bước cuối cùng (APR-05)
                Engine->>Engine: Instance.Status = Approved, CompletedAt = UtcNow, Instance.Version++
                Engine->>Handler: OnWorkflowApprovedAsync(documentId, instanceId)
                Handler->>Handler: Contract.Status = "Approved"
                Engine->>Audit: AddEntry(EntityType="Contract", Action="APPROVE", Submitted/UnderReview -> Approved)
            end
            Engine->>DB: SaveChangesAsync() & COMMIT
            Engine-->>Ctrl: ApprovalActionResultResponse
            Ctrl-->>Approver: 200 OK
        end
    end
```

---

### 3.4. `PB-10` & `CTR-04` — Từ chối (`Reject`), Yêu cầu chỉnh sửa (`RequestRevision`) & Nhân bản Hợp đồng (`Clone`)

```mermaid
sequenceDiagram
    autonumber
    actor Approver as Người duyệt
    actor Sales as Chuyên viên Kinh doanh
    participant ACtrl as ApprovalsController
    participant CCtrl as ContractsController
    participant Engine as WorkflowEngineService
    participant CSvc as ContractService
    participant DB as PostgreSQL

    rect rgb(254, 242, 242)
        Note over Approver,DB: Nhánh A — Từ chối (Reject -> Khóa vĩnh viễn CTR-04 -> Nhân bản bản nháp mới)
        Approver->>ACtrl: POST /api/approvals/instances/{id}/steps/{stepId}/reject {comment >= 5 ký tự}
        ACtrl->>Engine: RejectStepAsync(...)
        Note over Engine: Kiểm tra FOR UPDATE -> APR-02 -> APR-01 -> APR-03 (comment >= 5 ký tự)
        Engine->>DB: Step -> Rejected, các bước Pending sau -> Skipped, Instance -> Rejected, Contract -> Rejected, AuditLog (REJECT)
        ACtrl-->>Approver: 200 OK (documentStatus = "Rejected")

        Sales->>CCtrl: POST /api/contracts/{rejectedId}/clone
        CCtrl->>CSvc: CloneAsync(rejectedId)
        CSvc->>DB: Kiểm tra Contract.Status == "Rejected" (khác -> 422 CONTRACT_CLONE_FORBIDDEN) & Customer Active
        CSvc->>DB: Cấp mã mới HD-YYYY-NNN, tạo Contract Draft mới sao chép dữ liệu thương mại, AuditLog (CLONE)
        CCtrl-->>Sales: 201 Created (ContractDetailResponse bản nháp mới)
    end

    rect rgb(255, 251, 235)
        Note over Approver,DB: Nhánh B — Yêu cầu chỉnh sửa (RequestRevision -> Mở lại sửa CTR-01 -> Gửi duyệt vòng mới)
        Approver->>ACtrl: POST /api/approvals/instances/{id}/steps/{stepId}/request-revision {comment >= 5 ký tự}
        ACtrl->>Engine: RequestRevisionAsync(...)
        Engine->>DB: Step -> RevisionRequested, bước sau -> Skipped, Instance -> RevisionRequested, Contract -> RevisionRequested, AuditLog (REQUEST_REVISION)
        ACtrl-->>Approver: 200 OK (documentStatus = "RevisionRequested")

        Sales->>CCtrl: PUT /api/contracts/{id} (Cập nhật nội dung hợp đồng theo CTR-01)
        CCtrl-->>Sales: 200 OK
        Sales->>CCtrl: POST /api/contracts/{id}/submit (Idempotency-Key mới)
        CCtrl-->>Sales: 201 Created (WorkflowInstance vòng 2 mới; lịch sử vòng 1 được giữ nguyên)
    end
```

---

## 4. Sơ đồ Trạng thái Hợp đồng & Phiên Quy trình (State Machine — Sprint 03)

```mermaid
stateDiagram-v2
    [*] --> Draft : Sales tạo nháp (POST /api/contracts)
    Draft --> Draft : Cập nhật thông tin & đính kèm (CTR-01)
    Draft --> Submitted : Gửi duyệt (POST /submit — CTR-02, Idempotency-Key)

    Submitted --> UnderReview : Duyệt bước trung gian (APPROVE_STEP)
    Submitted --> Approved : Duyệt bước cuối với quy trình 1 bước (APPROVE — APR-05)
    Submitted --> RevisionRequested : Yêu cầu chỉnh sửa (REQUEST_REVISION — APR-03/04)
    Submitted --> Rejected : Từ chối (REJECT — APR-03/04)

    UnderReview --> UnderReview : Duyệt bước trung gian tiếp theo (quy trình >= 3 bước)
    UnderReview --> Approved : Duyệt bước cuối (APPROVE — APR-05)
    UnderReview --> RevisionRequested : Yêu cầu chỉnh sửa (REQUEST_REVISION — APR-03/04)
    UnderReview --> Rejected : Từ chối (REJECT — APR-03/04)

    RevisionRequested --> RevisionRequested : Sales chỉnh sửa nội dung & tệp (CTR-01)
    RevisionRequested --> Submitted : Sales gửi duyệt lại (tạo WorkflowInstance mới)

    Rejected --> [*] : Bất biến (CTR-04 — chặn PUT & POST /submit)
    Rejected --> Draft : Nhân bản tạo hồ sơ mới (POST /clone -> mã HD mới)
    Approved --> [*] : Sẵn sàng ký điện tử (Sprint 04)
```

---

## 5. Ánh xạ Thiết kế tới Mã nguồn & API Sprint 03

| Thành phần kiến trúc | Tệp mã nguồn triển khai | Task / Issue |
| :--- | :--- | :---: |
| **Domain Entities & Constants** | `DocumentType`, `WorkflowDefinition`, `WorkflowStepDefinition`, `WorkflowInstance`, `WorkflowStepInstance`, `WorkflowConstants`, `AuditActionConstants` | `TASK-41` (`#73`) |
| **Workflow Engine Core** | `IWorkflowEngineService`, `IDocumentApprovalHandler`, `WorkflowEngineService`, `WorkflowExecutionDtos` | `TASK-42` (`#74`) |
| **Contract Handler & RFC 7807** | `ContractDocumentApprovalHandler`, `GlobalExceptionHandler` (15 mã lỗi Sprint 03) | `TASK-43` (`#75`) |
| **Document Types & Workflow APIs** | `IDocumentTypeService`, `DocumentTypeService`, `IWorkflowDefinitionService`, `WorkflowDefinitionService`, `DocumentTypesController`, `WorkflowDefinitionsController` | `TASK-47` (`#79`) |
| **Contract Submit & Clone APIs** | `IContractService`, `ContractService`, `ContractsController` (`POST /submit`, `POST /clone`) | `TASK-48` (`#80`) |
| **Approvals Inbox & Actions APIs** | `ApprovalsController` (`GET /pending`, `GET /instances/{id}`, `GET /by-document`, `POST /approve`, `reject`, `request-revision`) | `TASK-49` (`#81`) |
