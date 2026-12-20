# Thiết kế Kỹ thuật UML: Sơ đồ Lớp (Class Diagram) & Sơ đồ Tuần tự (Sequence Diagrams) — Sprint 04

| Thông tin tài liệu | Chi tiết |
| :--- | :--- |
| **Dự án** | Hệ thống Quản trị Kinh doanh — Công ty ABC (`ABC Business Management`) |
| **Sprint** | Sprint 04 (Milestone `#4`) |
| **Hạng mục (Product Backlog)** | `PB-11 (#104)`, `PB-12 (#105)`, `PB-13 (#106)`, `PB-14 (#107)`, `PB-27 (#108)` |
| **Mã công việc** | `TASK-64` — Vẽ Class Diagram và Sequence Diagrams cho Outbox, Notification và Lifecycle Job Sprint 04 (Issue `#117`) |
| **Người thực hiện** | Thạch Ý (`ThachY-23120411`) |
| **Tài liệu tham chiếu** | [`sprint-04-spec.md`](../specs/sprint-04-spec.md), [`use-case-sprint-04.md`](./use-case-sprint-04.md), [`class-sequence-sprint-03.md`](./class-sequence-sprint-03.md) |
| **Phiên bản** | `v1.0` |

---

## 1. Tổng quan Kiến trúc Kỹ thuật Sprint 04

Sprint 04 mở rộng kiến trúc 4 tầng (`Domain` → `Application` → `Infrastructure` → `Api`) với 4 trụ cột vận hành bền vững:

1. **Transactional Outbox Pattern (`PB-14`, `APR-07`)**:
   - Sự kiện nghiệp vụ (`OutboxEvent`) được ghi vào PostgreSQL **trong cùng giao dịch ACID** với `WorkflowEngineService` và `ContractLifecycleService`.
   - `OutboxWorkerBackgroundService` + `OutboxProcessor` khóa lô bằng `SELECT ... FOR UPDATE SKIP LOCKED` kèm thời hạn lease (`locked_until`), áp dụng exponential retry backoff và cô lập hoàn toàn sự cố dịch vụ thông báo khỏi giao dịch phê duyệt chính.
   - Cơ chế đăng ký đa handler `IOutboxEventHandler` theo `EventType` sẵn sàng mở rộng cho Ký điện tử (`PB-24/25`) và Cảnh báo sắp hết hạn (`PB-28`) ở Sprint 07.
2. **Dịch vụ Thông báo Bất đồng bộ & Chống IDOR (`PB-13`, `PB-27`)**:
   - `NotificationOutboxEventHandler` xử lý 7 sự kiện chuẩn và chuyển qua `INotificationDeliveryChannel` (`InAppNotificationDeliveryChannel`) với ràng buộc `UNIQUE(dedup_key)` chống gửi trùng khi retry.
   - `NotificationService` & `NotificationsController` luôn lọc cứng `recipient_user_id == currentUser.UserId` (`404 NOTIFICATION_NOT_FOUND` nếu truy cập chéo).
3. **Tự động hóa Vòng đời Hợp đồng (`PB-12`, `CTR-05`, `CTR-06`)**:
   - `ContractLifecycleService` chạy theo lịch Việt Nam (`IDateTimeProvider`, `Asia/Ho_Chi_Minh` / `UTC+7`), khóa `pg_try_advisory_xact_lock`, truyền tường minh tác nhân `SYSTEM | Tác vụ tự động` khi chạy nền, và xử lý đủ 3 nhánh (`Approved → Active`, `Approved → Expired`, `Active → Expired`).
   - `DELETE /api/contracts/{id}` chỉ cho xóa `Draft` chưa có `WorkflowInstance`; chặn cứng `Active` và các trạng thái khác với `422 CONTRACT_DELETE_FORBIDDEN`. Bảng `document_code_sequences` đảm bảo mã hợp đồng đã xóa không bao giờ bị tái sử dụng.
4. **Theo dõi Tiến độ Phê duyệt Dùng chung Đa chứng từ (`PB-11`)**:
   - `GET /api/approvals/progress` tách rõ `completedSteps`, `currentStep`, `remainingSteps`, `rounds[]` thông qua `IDocumentApprovalHandler.GetProgressHeaderAsync`.
   - `GET /api/contracts` nạp thêm thông tin người đang giữ hồ sơ bằng 1 truy vấn batch tránh N+1.

---

## 2. Sơ đồ Lớp Mở rộng (UML Class Diagram — Sprint 04)

```mermaid
classDiagram
    direction TB

    class OutboxEvent {
        +Guid Id
        +string EventType
        +string AggregateType
        +Guid AggregateId
        +string PayloadJson
        +string IdempotencyKey
        +string Status
        +int RetryCount
        +int MaxRetries
        +DateTime NextAttemptAt
        +DateTime? LockedUntil
        +string? LastError
        +DateTime CreatedAt
        +DateTime? ProcessedAt
    }

    class Notification {
        +Guid Id
        +Guid RecipientUserId
        +Guid? OutboxEventId
        +string EventType
        +string Title
        +string Message
        +string Severity
        +string? EntityType
        +Guid? EntityId
        +string? EntityCode
        +string? ActionUrl
        +string DedupKey
        +bool IsRead
        +DateTime? ReadAt
        +DateTime CreatedAt
    }

    class DocumentCodeSequence {
        +string DocumentTypeCode
        +int Year
        +int LastNumber
        +DateTime UpdatedAt
    }

    class IDateTimeProvider {
        <<interface>>
        +DateTime UtcNow
        +DateOnly TodayVietnam
        +DateTime ToVietnamTime(DateTime utc)
        +DateTime StartOfVietnamDayUtc(DateOnly vnDate)
        +DateTime EndOfVietnamDayUtc(DateOnly vnDate)
    }

    class IDocumentCodeGenerator {
        <<interface>>
        +GenerateNextCodeAsync(typeCode, prefix) Task~string~
    }

    class IOutboxService {
        <<interface>>
        +Enqueue(OutboxEventInput input) OutboxEvent
    }

    class IOutboxProcessor {
        <<interface>>
        +ProcessPendingBatchAsync() Task~OutboxProcessBatchResult~
    }

    class IOutboxEventHandler {
        <<interface>>
        +IReadOnlyCollection~string~ SupportedEventTypes
        +HandleAsync(OutboxEvent ev) Task
    }

    class INotificationDeliveryChannel {
        <<interface>>
        +DeliverAsync(NotificationDraft draft) Task
    }

    class IContractLifecycleService {
        <<interface>>
        +RunAsync(DateOnly? asOfDate, bool isManualTrigger) Task~ContractLifecycleRunResult~
    }

    class INotificationService {
        <<interface>>
        +GetMyNotificationsAsync(query) Task~NotificationPagedResponse~
        +GetUnreadCountAsync() Task~UnreadCountResponse~
        +MarkAsReadAsync(id) Task~NotificationResponse~
        +MarkAllAsReadAsync() Task~MarkAllReadResponse~
    }

    class IOutboxAdminService {
        <<interface>>
        +GetEventsAsync(query) Task~OutboxEventPagedResponse~
        +RetryEventAsync(id) Task~OutboxEventResponse~
        +ProcessNowAsync() Task~OutboxProcessBatchResult~
    }

    class OutboxProcessor
    class NotificationOutboxEventHandler
    class InAppNotificationDeliveryChannel
    class ContractLifecycleService
    class NotificationService
    class OutboxAdminService
    class OutboxWorkerBackgroundService
    class ContractLifecycleBackgroundService
    class NotificationsController
    class OutboxAdminController
    class AdminJobsController

    OutboxEvent "0..1" <-- "0..*" Notification : source event
    OutboxProcessor ..|> IOutboxProcessor
    OutboxProcessor --> IOutboxEventHandler : dispatches by EventType
    NotificationOutboxEventHandler ..|> IOutboxEventHandler
    NotificationOutboxEventHandler --> INotificationDeliveryChannel : delivers drafts
    InAppNotificationDeliveryChannel ..|> INotificationDeliveryChannel
    InAppNotificationDeliveryChannel --> Notification : persists (dedup_key)
    OutboxWorkerBackgroundService --> IOutboxProcessor : polls periodically
    ContractLifecycleService ..|> IContractLifecycleService
    ContractLifecycleService --> IDateTimeProvider : UTC+7 Vietnam date
    ContractLifecycleService --> IOutboxService : enqueues lifecycle events
    ContractLifecycleBackgroundService --> IContractLifecycleService : polls periodically
    NotificationService ..|> INotificationService
    OutboxAdminService ..|> IOutboxAdminService
    OutboxAdminService --> IOutboxProcessor : triggers process-now
    NotificationsController --> INotificationService
    OutboxAdminController --> IOutboxAdminService
    AdminJobsController --> IContractLifecycleService
```

---

## 3. Sơ đồ Tuần tự (UML Sequence Diagrams — 4 Luồng Trọng tâm Sprint 04)

### 3.1. Luồng 1 — Phê duyệt Ghi Outbox Nguyên tử, Xử lý Bất đồng bộ & Phục hồi Lỗi (`APR-07`, `PB-13`, `PB-14`)

```mermaid
sequenceDiagram
    autonumber
    actor Approver as Người duyệt (Pháp chế / BGD)
    participant API as ApprovalsController / WorkflowEngineService
    participant DB as PostgreSQL (ACID Transaction)
    participant Worker as OutboxWorkerBackgroundService / OutboxProcessor
    participant Handler as NotificationOutboxEventHandler
    participant Channel as INotificationDeliveryChannel
    actor Admin as Quản trị Hệ thống (Admin)

    Approver->>API: POST /api/approvals/instances/{id}/steps/{stepId}/approve
    API->>DB: BEGIN TX + SELECT id FROM workflow_instances FOR UPDATE
    API->>DB: Kiểm tra APR-01, ExpectedVersion, APR-02
    API->>DB: Cập nhật Step=Approved, Contract=Approved
    API->>DB: INSERT audit_logs (APPROVE)
    API->>DB: INSERT outbox_events (status='Pending', event_type='workflow.approved')
    API->>DB: COMMIT
    API-->>Approver: 200 OK (Giao dịch duyệt hoàn tất độc lập với Notification)

    Worker->>DB: BEGIN TX + SELECT ... FROM outbox_events WHERE ... FOR UPDATE SKIP LOCKED
    Worker->>DB: UPDATE status='Processing', locked_until=NOW()+60s + COMMIT
    Worker->>Handler: HandleAsync(outboxEvent)
    Handler->>Channel: DeliverAsync(NotificationDraft { dedupKey })

    alt Kênh thông báo tạm thời lỗi (APR-07)
        Channel-->>Handler: Throw Exception
        Worker->>DB: Clear ChangeTracker; retry_count++, last_error, status=(Pending+backoff hoặc Failed)
        Note over DB: Trạng thái Contract=Approved giữ nguyên 100%, không mất sự kiện!
        Admin->>DB: POST /api/admin/outbox-events/{id}/retry (đặt lại Pending, retry_count=0 + AuditLog)
        Admin->>Worker: POST /api/admin/outbox-events/process-now
    end

    Channel->>DB: INSERT notifications (chống trùng qua UNIQUE dedup_key)
    Worker->>DB: UPDATE outbox_events SET status='Processed', processed_at=NOW(), locked_until=NULL
```

### 3.2. Luồng 2 — Tác vụ Tự động Chuyển Trạng thái Vòng đời Hợp đồng (`CTR-05`, `PB-12`)

```mermaid
sequenceDiagram
    autonumber
    participant Trigger as LifecycleBackgroundService / AdminJobsController
    participant Service as ContractLifecycleService
    participant Clock as IDateTimeProvider (Asia/Ho_Chi_Minh)
    participant DB as PostgreSQL

    Trigger->>Service: RunAsync(asOfDate: null, isManualTrigger)
    Service->>Clock: Lấy TodayVietnam (UTC+7) & UtcNow
    Service->>DB: BEGIN TX + SELECT pg_try_advisory_xact_lock(740202604)
    alt Không chiếm được khóa (tiến trình khác đang chạy)
        Service-->>Trigger: ContractLifecycleRunResult { lockAcquired = false }
    else Đã chiếm được khóa
        Service->>DB: SELECT contracts WHERE (Approved & effectiveFrom<=todayVN) OR (Active & effectiveTo<todayVN)
        Service->>DB: Batch resolve người nhận (WorkflowInstance.SubmittedByUserId -> fallback CreatedBy)
        loop Từng hợp đồng thỏa điều kiện
            alt effectiveTo < todayVN (nhánh Approved->Expired hoặc Active->Expired)
                Service->>DB: Contract.Status = Expired; AuditLog (AUTO_EXPIRE, Actor=SYSTEM/Admin)
                Service->>DB: INSERT outbox_events (contract.expired, idempotency_key theo ngày)
            else Approved & effectiveFrom <= todayVN <= effectiveTo
                Service->>DB: Contract.Status = Active; AuditLog (AUTO_ACTIVATE, Actor=SYSTEM/Admin)
                Service->>DB: INSERT outbox_events (contract.activated, idempotency_key theo ngày)
            end
        end
        Service->>DB: SaveChangesAsync + COMMIT
        Service-->>Trigger: ContractLifecycleRunResult { evaluatedDate, activatedCount, expiredCount, codes }
    end
```

### 3.3. Luồng 3 — Tra cứu Tiến độ Phê duyệt Dùng chung (`PB-11`) & Bảo vệ Xóa Hợp đồng (`CTR-06`)

```mermaid
sequenceDiagram
    autonumber
    actor User as Nhân viên / Sales
    participant ApprovalsAPI as ApprovalsController
    participant ContractsAPI as ContractsController
    participant Engine as WorkflowEngineService / ContractService
    participant DB as PostgreSQL

    Note over User,DB: A. Tra cứu tiến độ phê duyệt dùng chung đa chứng từ (PB-11)
    User->>ApprovalsAPI: GET /api/approvals/progress?documentTypeCode=CONTRACT&documentId={id}
    ApprovalsAPI->>Engine: GetDocumentProgressAsync("CONTRACT", id)
    Engine->>DB: IDocumentApprovalHandler.GetProgressHeaderAsync(id)
    Engine->>DB: SELECT workflow_instances + steps ORDER BY submitted_at DESC
    Engine-->>ApprovalsAPI: DocumentApprovalProgressResponse (completedSteps, currentStep, remainingSteps, rounds[])
    ApprovalsAPI-->>User: 200 OK

    Note over User,DB: B. Xóa hợp đồng Bản nháp & Bảo vệ chặn xóa Active (CTR-06)
    User->>ContractsAPI: DELETE /api/contracts/{id}
    ContractsAPI->>Engine: ContractService.DeleteAsync(id)
    Engine->>DB: BEGIN TX + SELECT id FROM contracts WHERE id={id} FOR UPDATE
    alt Status != Draft HOẶC đã có WorkflowInstance
        Engine-->>ContractsAPI: Throw DomainException(CONTRACT_DELETE_FORBIDDEN)
        ContractsAPI-->>User: 422 Unprocessable Entity (CONTRACT_DELETE_FORBIDDEN)
    else Draft sạch (0 WorkflowInstance)
        Engine->>DB: INSERT audit_logs (DELETE + oldValuesJson)
        Engine->>DB: DELETE contract (+ attachments) + xóa tệp vật lý + COMMIT
        ContractsAPI-->>User: 204 No Content (document_code_sequences giữ nguyên không tái sử dụng mã cũ)
    end
```

### 3.4. Luồng 4 — Hộp Thông báo Cá nhân Chống IDOR (`PB-27`)

```mermaid
sequenceDiagram
    autonumber
    actor UserA as Người dùng A (JWT userId = A)
    participant API as NotificationsController
    participant Service as NotificationService
    participant DB as PostgreSQL

    UserA->>API: GET /api/notifications/unread-count
    API->>Service: GetUnreadCountAsync()
    Service->>DB: SELECT COUNT(*) FROM notifications WHERE recipient_user_id = A AND is_read = false
    API-->>UserA: 200 OK { unreadCount }

    UserA->>API: PATCH /api/notifications/{notifId}/read
    API->>Service: MarkAsReadAsync(notifId)
    Service->>DB: SELECT * FROM notifications WHERE id = notifId AND recipient_user_id = A
    alt Không tồn tại hoặc thuộc về Người dùng B (IDOR)
        Service-->>API: Throw DomainException(NOTIFICATION_NOT_FOUND)
        API-->>UserA: 404 Not Found (NOTIFICATION_NOT_FOUND)
    else Đúng chủ sở hữu A
        Service->>DB: UPDATE is_read = true, read_at = COALESCE(read_at, NOW())
        API-->>UserA: 200 OK (NotificationResponse)
    end
```

---

## 4. Mã nguồn PlantUML Chuẩn (Class Diagram Sprint 04)

```plantuml
@startuml Sprint04_Class_Diagram
skinparam classAttributeIconSize 0

package "Domain.Entities" {
  class OutboxEvent {
    +Id: Guid
    +EventType: string
    +AggregateType: string
    +AggregateId: Guid
    +PayloadJson: string
    +IdempotencyKey: string
    +Status: string
    +RetryCount: int
    +MaxRetries: int
    +NextAttemptAt: DateTime
    +LockedUntil: DateTime?
    +LastError: string?
    +ProcessedAt: DateTime?
  }

  class Notification {
    +Id: Guid
    +RecipientUserId: Guid
    +OutboxEventId: Guid?
    +EventType: string
    +Title: string
    +Message: string
    +Severity: string
    +ActionUrl: string?
    +DedupKey: string
    +IsRead: bool
    +ReadAt: DateTime?
  }

  class DocumentCodeSequence {
    +DocumentTypeCode: string
    +Year: int
    +LastNumber: int
    +UpdatedAt: DateTime
  }
}

package "Application.Interfaces" {
  interface IDateTimeProvider
  interface IDocumentCodeGenerator
  interface IOutboxService
  interface IOutboxProcessor
  interface IOutboxEventHandler
  interface INotificationDeliveryChannel
  interface IContractLifecycleService
  interface INotificationService
  interface IOutboxAdminService
}

package "Infrastructure.Services" {
  class OutboxProcessor
  class NotificationOutboxEventHandler
  class InAppNotificationDeliveryChannel
  class ContractLifecycleService
  class NotificationService
  class OutboxAdminService
}

OutboxEvent "0..1" <-- "0..*" Notification
OutboxProcessor ..|> IOutboxProcessor
OutboxProcessor --> IOutboxEventHandler
NotificationOutboxEventHandler ..|> IOutboxEventHandler
NotificationOutboxEventHandler --> INotificationDeliveryChannel
InAppNotificationDeliveryChannel ..|> INotificationDeliveryChannel
ContractLifecycleService ..|> IContractLifecycleService
ContractLifecycleService --> IDateTimeProvider
ContractLifecycleService --> IOutboxService
NotificationService ..|> INotificationService
OutboxAdminService ..|> IOutboxAdminService
@enduml
```
