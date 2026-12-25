# Thiết kế Kỹ thuật UML: Sơ đồ Lớp (Class Diagram) & Sơ đồ Tuần tự (Sequence Diagrams) — Sprint 05

| Thông tin tài liệu | Chi tiết |
| :--- | :--- |
| **Dự án** | Hệ thống Quản trị Kinh doanh — Công ty ABC (`ABC Business Management`) |
| **Sprint** | Sprint 05 (Milestone `#5`) |
| **Hạng mục (Product Backlog)** | `PB-16 (#149)`, `PB-17 (#150)`, `PB-18 (#151)`, `PB-19 (#152)`, `PB-20 (#153)`, `PB-28 (#154)` |
| **Mã công việc** | `TASK-82` — Vẽ Class Diagram mở rộng và 4 Sequence Diagrams Sprint 05 (Issue `#163`) |
| **Người thực hiện** | Thạch Ý (`ThachY-23120411`) |
| **Tài liệu tham chiếu** | [`sprint-05-spec.md`](../specs/sprint-05-spec.md), [`use-case-sprint-05.md`](./use-case-sprint-05.md), [`class-sequence-sprint-04.md`](./class-sequence-sprint-04.md) |
| **Phiên bản** | `v1.0` |

---

## 1. Tổng quan Kiến trúc Kỹ thuật Sprint 05

Sprint 05 mở rộng kiến trúc 4 tầng (`Domain` → `Application` → `Infrastructure` → `Api`) trên nền tảng đa chứng từ Sprint 03–04 với 4 trụ cột mới:

1. **Phân hệ Bảng giá Dịch vụ & Quản lý Phiên bản (`PB-16`, `PB-17`)**:
   - Hai bảng mới `price_lists` và `price_list_items`, bảo vệ chống chồng lấn khoảng hiệu lực `PRC-03` bằng 2 lớp: khóa `pg_advisory_xact_lock` theo phạm vi `(customerId, contractId ?? Empty, serviceCategory)` kết hợp ràng buộc PostgreSQL `btree_gist` (`ex_price_lists_no_overlapping_effective WHERE (status = 'Effective')`).
   - `PriceListDocumentApprovalHandler` triển khai `IDocumentApprovalHandler` tích hợp trực tiếp với `WorkflowEngineService` và `ApprovalProgressTimeline`; hỗ trợ chỉnh sửa/gửi duyệt lại khi `Rejected` (`PRC-06`), hạ phiên bản cũ bằng `ExecuteUpdateAsync` và tự động cắt gọn `v1.valid_to = v2.valid_from - 1` (`PRC-04`), khóa sửa bảng giá đã tham chiếu tính phí (`PRC-05`).
2. **Phân hệ Sản lượng Thực tế & Khóa kỳ (`PB-18`, `PB-19`)**:
   - Hai bảng mới `actual_volume_records` (`UNIQUE(contract_id, billing_period)`) và `actual_volume_items`.
   - `ActualVolumeService` quản lý chu trình `Draft → Reconciled → Locked` bằng khóa hàng `FOR UPDATE` + `RowVersion`, kiểm soát mở khóa đặc biệt chỉ `Management`/`Admin` với lý do ≥ 10 ký tự (`UNLOCK_PERIOD`) và đẩy sự kiện `actual_volume.unlocked` tới `ActualVolumeNotificationOutboxEventHandler` (tách riêng theo nguyên tắc Open/Closed).
   - API gợi ý dịch vụ `GET /api/actual-volumes/contracts/{contractId}/suggested-services` phân giải đơn giá ưu tiên `Contract > Customer > Catalog`.
3. **Tra cứu Khách hàng 360° (`PB-20`)**:
   - Mở rộng `ICustomerService.GetOverviewAsync` (`GET /api/customers/{id}/overview`) tính 8 chỉ số KPI trực tiếp từ PostgreSQL (Hợp đồng, Bảng giá, Sản lượng theo lịch Việt Nam `UTC+7`).
4. **Tự động hóa Vòng đời Đa chứng từ & Cảnh báo Sắp hết hạn (`PB-17`, `PB-28`)**:
   - Bổ sung `IDocumentLifecycleService` / `DocumentLifecycleService` (giữ nguyên 100% constructor 6 tham số của `ContractLifecycleService` cũ), chạy thống nhất dưới 1 khóa `pg_try_advisory_xact_lock`: vòng đời Hợp đồng + vòng đời Bảng giá + quét cảnh báo `30 / 15 / 7` ngày với lọc batch khóa `idempotency_key` chống trùng lặp và chống lỗi `23505`.
   - Lớp độc lập `DocumentLifecycleNotificationOutboxEventHandler` xử lý 4 sự kiện mới (`price_list.activated`, `price_list.expired`, `contract.expiring_soon`, `price_list.expiring_soon`).

---

## 2. Sơ đồ Lớp Mở rộng (UML Class Diagram — Sprint 05)

```mermaid
classDiagram
    direction TB

    class PriceList {
        +Guid Id
        +string PriceListCode
        +string Name
        +string ScopeType
        +Guid CustomerId
        +Guid? ContractId
        +string ServiceCategory
        +int VersionNumber
        +Guid? ParentPriceListId
        +Guid RootPriceListId
        +Guid? AppliedAddendumId
        +DateOnly ValidFrom
        +DateOnly ValidTo
        +string Currency
        +string Status
        +bool IsReferencedByBilling
        +int RowVersion
    }

    class PriceListItem {
        +Guid Id
        +Guid PriceListId
        +string ServiceCode
        +string ServiceName
        +string UnitOfMeasure
        +decimal UnitPrice
        +decimal VatRate
        +int SortOrder
    }

    class ActualVolumeRecord {
        +Guid Id
        +string VolumeCode
        +Guid CustomerId
        +Guid ContractId
        +string BillingPeriod
        +DateOnly PeriodFrom
        +DateOnly PeriodTo
        +string Status
        +bool IsBilled
        +string? ReconciledBy
        +string? LockedBy
        +string? UnlockedBy
        +string? UnlockReason
        +int UnlockCount
        +int RowVersion
    }

    class ActualVolumeItem {
        +Guid Id
        +Guid ActualVolumeRecordId
        +string ServiceCode
        +string ServiceName
        +string ServiceCategory
        +string UnitOfMeasure
        +decimal Quantity
        +DateOnly? OperationDate
        +string? ReferenceNo
        +Guid? PriceListItemId
    }

    class IPriceListService {
        <<interface>>
        +GetPriceListsAsync(query) PagedResult
        +GetByIdAsync(id) PriceListDetailResponse
        +CreateAsync(req) PriceListDetailResponse
        +UpdateAsync(id, req) PriceListDetailResponse
        +DeleteAsync(id) Task
        +SubmitAsync(id, req, key) SubmitPriceListResponse
        +CreateNewVersionAsync(id, req) PriceListDetailResponse
        +GetServiceCatalog() ServiceCatalogResponse
    }

    class PriceListDocumentApprovalHandler {
        +string DocumentTypeCode
        +ValidateForSubmitAsync(id) DocumentApprovalSnapshot
        +OnWorkflowApprovedAsync(id, wfId) DocumentStatusTransition
        +OnWorkflowRejectedAsync(id, wfId, reason) DocumentStatusTransition
        +GetPendingMetadataAsync(ids) Dictionary
    }

    class IActualVolumeService {
        <<interface>>
        +GetActualVolumesAsync(query) PagedResult
        +GetByIdAsync(id) ActualVolumeDetailResponse
        +CreateAsync(req) ActualVolumeDetailResponse
        +UpdateAsync(id, req) ActualVolumeDetailResponse
        +ReconcileAsync(id, req) ActualVolumeDetailResponse
        +ReopenDraftAsync(id, req) ActualVolumeDetailResponse
        +LockAsync(id, req) ActualVolumeDetailResponse
        +UnlockAsync(id, req) ActualVolumeDetailResponse
        +GetSuggestedServicesAsync(contractId, asOf) SuggestedServicesResponse
    }

    class IDocumentLifecycleService {
        <<interface>>
        +RunAsync(asOfDate, isManual) DocumentLifecycleRunResult
    }

    class DocumentLifecycleNotificationOutboxEventHandler {
        +IReadOnlyCollection~string~ SupportedEventTypes
        +HandleAsync(outboxEvent) Task
    }

    class ActualVolumeNotificationOutboxEventHandler {
        +IReadOnlyCollection~string~ SupportedEventTypes
        +HandleAsync(outboxEvent) Task
    }

    PriceList "1" *-- "1..*" PriceListItem : contains
    PriceList "0..*" --> "0..1" PriceList : ParentPriceList
    ActualVolumeRecord "1" *-- "1..*" ActualVolumeItem : contains
    ActualVolumeItem "0..*" --> "0..1" PriceListItem : references
    IPriceListService ..> PriceList : manages
    PriceListDocumentApprovalHandler ..> PriceList : transitions
    IActualVolumeService ..> ActualVolumeRecord : manages
    IDocumentLifecycleService ..> PriceList : lifecycle & expiry
    DocumentLifecycleNotificationOutboxEventHandler ..> OutboxEvent : consumes
    ActualVolumeNotificationOutboxEventHandler ..> OutboxEvent : consumes
```

---

## 3. Sơ đồ Tuần tự 1 — Duyệt & Kích hoạt Bảng giá Phiên bản Mới (`PRC-03`, `PRC-04`)

```mermaid
sequenceDiagram
    autonumber
    actor Director as Ban Giám đốc (Management)
    participant API as ApprovalsController
    participant WFE as WorkflowEngineService
    participant Handler as PriceListDocumentApprovalHandler
    participant Helper as PriceListOverlapHelper
    participant DB as PostgreSQL 17 (btree_gist)

    Director->>API: POST /api/approvals/instances/{wfId}/steps/{s2Id}/approve
    API->>WFE: ApproveStepAsync()
    WFE->>DB: BEGIN TRANSACTION + SELECT workflow_instance FOR UPDATE
    WFE->>Handler: OnWorkflowApprovedAsync(v2Id, wfId)
    Handler->>Helper: AcquireScopeLockAsync(customerId, contractId, category)
    Helper->>DB: SELECT pg_advisory_xact_lock(scopeKey)
    Handler->>Helper: EnsureNoIndependentOverlapAsync(root != v2.Root, Effective)
    alt Chồng lấn với bảng giá độc lập khác
        Helper-->>API: 409 Conflict (PRICE_LIST_OVERLAP_CONFLICT)
    else Không chồng lấn & valid_from <= todayVN <= valid_to
        Handler->>Helper: SupersedeSameChainPredecessorsAsync(v2)
        Helper->>DB: ExecuteUpdateAsync v1 (status='Superseded', valid_to=v2.valid_from - 1)
        Helper->>DB: INSERT audit_logs (SUPERSEDE)
        Handler->>Handler: Gán v2.Status='Effective', v2.EffectiveAt=nowUtc
        WFE->>DB: INSERT audit_logs (APPROVE) & outbox_events (workflow.approved)
        WFE->>DB: SaveChangesAsync() + COMMIT
        note over DB: Ràng buộc ex_price_lists_no_overlapping_effective an toàn (0 lỗi 23P01)
        API-->>Director: 200 OK (DocumentStatus = Effective)
    end
```

---

## 4. Sơ đồ Tuần tự 2 — Bảng giá bị Từ chối được Chỉnh sửa & Gửi duyệt lại (`PRC-06`)

```mermaid
sequenceDiagram
    autonumber
    actor Sales as Nhân viên Kinh doanh (Sales)
    actor Acc as Kế toán (Accounting)
    participant PLAPI as PriceListsController
    participant PLSvc as PriceListService
    participant WFE as WorkflowEngineService
    participant DB as PostgreSQL 17

    Acc->>WFE: RejectStepAsync(Vòng 1, reason)
    WFE->>DB: v1.Status = 'Rejected', WorkflowInstance Vòng 1 = 'Rejected'
    Sales->>PLAPI: PUT /api/price-lists/{id} (cập nhật đơn giá, expectedRowVersion)
    PLAPI->>PLSvc: UpdateAsync()
    PLSvc->>DB: SELECT price_lists FOR UPDATE + kiểm tra is_referenced_by_billing == false
    PLSvc->>DB: Xóa items cũ, ghi items mới, chuyển Rejected -> Draft + AuditLog UPDATE
    PLAPI-->>Sales: 200 OK (Status = Draft)
    Sales->>PLAPI: POST /api/price-lists/{id}/submit (Idempotency-Key mới)
    PLAPI->>WFE: SubmitDocumentAsync(PRICE_LIST, id)
    WFE->>DB: Sinh WorkflowInstance Vòng 2 (InProgress) + Outbox workflow.submitted
    PLAPI-->>Sales: 201 Created (Vòng 2 bắt đầu, Vòng 1 giữ nguyên lịch sử)
```

---

## 5. Sơ đồ Tuần tự 3 — Đối soát, Khóa kỳ & Mở khóa Đặc biệt Sản lượng (`PAY-02`)

```mermaid
sequenceDiagram
    autonumber
    actor Ops as Khai thác (Operations)
    actor Mgmt as Ban Giám đốc (Management)
    participant API as ActualVolumesController
    participant Svc as ActualVolumeService
    participant Outbox as OutboxProcessor + ActualVolumeNotificationHandler
    participant DB as PostgreSQL 17

    Ops->>API: POST /api/actual-volumes/{id}/reconcile
    API->>Svc: ReconcileAsync() (FOR UPDATE + RowVersion)
    Svc->>DB: Draft -> Reconciled + AuditLog RECONCILE
    Ops->>API: POST /api/actual-volumes/{id}/lock
    API->>Svc: LockAsync() (FOR UPDATE + RowVersion)
    Svc->>DB: Reconciled -> Locked + AuditLog LOCK_PERIOD
    note over DB: Mọi PUT/DELETE tiếp theo bị chặn 422 VOLUME_PERIOD_LOCKED

    Mgmt->>API: POST /api/actual-volumes/{id}/unlock (reason >= 10 ký tự)
    API->>Svc: UnlockAsync()
    Svc->>DB: Kiểm tra Role in (Management, Admin) & is_billed == false
    Svc->>DB: Locked -> Draft, reset locked_*/reconciled_* = null, unlock_count++
    Svc->>DB: INSERT audit_logs (UNLOCK_PERIOD) + outbox_events (actual_volume.unlocked)
    API-->>Mgmt: 200 OK (Status = Draft)
    Outbox->>DB: Tiêu thụ actual_volume.unlocked -> INSERT notifications cho Ops
```

---

## 6. Sơ đồ Tuần tự 4 — Vòng đời Đa chứng từ & Cảnh báo Sắp hết hạn `30/15/7` ngày (`PB-28`)

```mermaid
sequenceDiagram
    autonumber
    participant Worker as ContractLifecycleBackgroundService / AdminJobsController
    participant Life as DocumentLifecycleService
    participant DB as PostgreSQL 17
    participant Outbox as OutboxProcessor
    participant Handler as DocumentLifecycleNotificationOutboxEventHandler

    Worker->>Life: RunAsync(asOfDate, isManualTrigger)
    Life->>DB: BEGIN TRANSACTION + SELECT pg_try_advisory_xact_lock(key)
    Life->>DB: Bước 1: Chuyển vòng đời Hợp đồng (Approved->Active/Expired, Active->Expired)
    Life->>DB: Bước 2: Chuyển vòng đời Bảng giá (Approved->Effective [Superseded+cắt valid_to], Expired)
    Life->>DB: Bước 3: Quét HĐ Active & Bảng giá Effective còn 0..30 ngày (UTC+7)
    Life->>Life: Ánh xạ mốc 30d (Info) / 15d (Warning) / 7d (Danger) -> danh sách candidateKeys
    Life->>DB: Truy vấn batch SELECT idempotency_key FROM outbox_events WHERE idempotency_key = ANY(candidateKeys)
    Life->>DB: Chỉ Enqueue các khóa chưa tồn tại (0 lỗi 23505 khi chạy lặp) + COMMIT
    Outbox->>Handler: Xử lý price_list.activated/expired & contract/price_list.expiring_soon
    Handler->>DB: Ghi notifications (Sales phụ trách + Management Active, chống trùng dedup_key)
```
