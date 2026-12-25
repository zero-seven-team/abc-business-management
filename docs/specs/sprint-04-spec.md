# Tài liệu Đặc tả Nghiệp vụ & Hợp đồng Giao tiếp API (API Contract)
## Phạm vi: Sprint 04 — Theo dõi Tiến độ Phê duyệt, Vòng đời Hợp đồng Tự động, Outbox Pattern & Dịch vụ Thông báo Bất đồng bộ (`PB-11`, `PB-12`, `PB-13`, `PB-14`, `PB-27`)

| Thuộc tính | Nội dung chi tiết |
| :--- | :--- |
| **Mã Product Backlog** | `PB-11` (3 SP), `PB-12` (3 SP), `PB-13` (8 SP), `PB-14` (8 SP), `PB-27` (3 SP) *(Tổng: **25 SP**)* |
| **Thuộc Sprint** | `Sprint 04` (Milestone `#4`) |
| **Mã công việc (Task)** | `TASK-57` — Phân tích nghiệp vụ và chốt Đặc tả & API Contract Sprint 04 |
| **Liên kết GitHub Issues** | Issues `#104` (`PB-11`), `#105` (`PB-12`), `#106` (`PB-13`), `#107` (`PB-14`), `#108` (`PB-27`), Issue `#110` (`TASK-57`) |
| **Người phụ trách phân tích** | Nguyễn Khả Như (`KN12345N`) — Phân tích Nghiệp vụ (BA) |
| **Phiên bản tài liệu** | `v1.1` *(cập nhật đồng bộ `document_code_sequences`, `instanceVersion` và mã lỗi gia cố bảo mật Sprint 04)* |
| **Trạng thái** | Đã chốt (Baseline cho Thiết kế CSDL, Outbox/Lifecycle Workers, Backend API, Frontend UI và Kiểm thử Sprint 04) |
| **Tài liệu nền tảng** | `docs/requirements/QTKD_DATH.pdf` (Mục 1, 4.2, 4.7, 4.9, 5.1, 5.5), `docs/specs/sprint-03-spec.md` |

---

## 1. Tổng quan Phạm vi Nghiệp vụ Sprint 04

Sprint 04 hoàn thiện năng lực **truy vết tiến độ dùng chung**, **tự động hóa vòng đời hợp đồng** và **kiến trúc xử lý sự kiện bất đồng bộ bền vững (Transactional Outbox Pattern + Notification Service)** — là nền tảng tái sử dụng trực tiếp cho Bảng giá (Sprint 05), Bảng thanh toán (Sprint 06), Ký điện tử & Cảnh báo sắp hết hạn (Sprint 07) và Phụ lục hợp đồng (Sprint 08):

| Mã PB | Nhóm chức năng | Phát biểu User Story | Độ lớn (SP) | Quy tắc trọng tâm |
| :---: | :--- | :--- | :---: | :--- |
| **PB-11** | Phê duyệt | Là nhân viên, tôi muốn theo dõi tiến độ phê duyệt hồ sơ. | 3 | API & Component timeline dùng chung đa chứng từ; hiện người đang giữ hồ sơ trên `/contracts` |
| **PB-12** | Hợp đồng | Là hệ thống, tôi muốn hợp đồng Approved tự chuyển Active khi đến ngày hiệu lực và chuyển Expired khi hết hạn. | 3 | `CTR-05` (lịch VN `UTC+7`), `CTR-06` (chặn xóa `Active` `422`), `AuditLog` tác nhân `SYSTEM` |
| **PB-13** | Thông báo | Là người dùng, tôi muốn nhận thông báo bất đồng bộ khi có hồ sơ cần xử lý, bị từ chối hoặc được duyệt. | 8 | 7 loại sự kiện, `UNIQUE(dedup_key)` chống trùng, cô lập lỗi `APR-07` |
| **PB-14** | Tích hợp sự kiện | Là hệ thống, tôi muốn không mất sự kiện khi dịch vụ thông báo hoặc ký điện tử tạm thời lỗi. | 8 | Transactional Outbox, `FOR UPDATE SKIP LOCKED`, retry backoff, dead-letter `Failed`, Admin retry |
| **PB-27** | Thông báo | Là người dùng, tôi muốn xem danh sách thông báo của mình và đánh dấu đã đọc. | 3 | Chuông Header + `/notifications`, lọc chưa đọc, đánh dấu đã đọc / tất cả, chống IDOR |

---

## 2. Tiêu chí Chấp nhận Chi tiết (Acceptance Criteria)

### 2.1. `PB-11` — Theo dõi Tiến độ Phê duyệt Dùng chung Đa chứng từ
- **AC-11-01**: Danh sách hợp đồng (`GET /api/contracts` và màn hình `/contracts`) hiển thị trực tiếp thông tin người đang giữ hồ sơ cho các hợp đồng ở trạng thái `Submitted` hoặc `UnderReview` (`currentStepOrder`, `totalSteps`, `currentStepName`, `currentAssigneeName`), được nạp bằng **1 truy vấn theo lô (batch query)** tránh N+1 và hiển thị gọn trong cột `Trạng thái` để không gây tràn ngang ở độ phân giải `1366×768`.
- **AC-11-02**: Endpoint dùng chung `GET /api/approvals/progress?documentTypeCode=...&documentId=...` phục vụ mọi loại chứng từ (`CONTRACT`, `PRICE_LIST`, `PAYMENT_STATEMENT`, `ADDENDUM`), trả rõ:
  - Các bước đã hoàn thành (`completedSteps`) kèm người xử lý, quyết định, thời điểm và nhận xét.
  - Bước đang xử lý hiện tại (`currentStep`) kèm tên bước, vai trò yêu cầu và tên người đang giữ hồ sơ.
  - Các bước còn lại chưa đến lượt (`remainingSteps`).
  - Lịch sử toàn bộ các vòng trình duyệt trước đó (`rounds[]`) khi hồ sơ từng bị yêu cầu chỉnh sửa hoặc từ chối.
- **AC-11-03**: Thành phần Frontend `<ApprovalProgressTimeline />` tái sử dụng được cho nhiều màn hình chi tiết chứng từ, tách biệt rõ trực quan 3 trạng thái: đã duyệt (xanh lục), đang chờ xử lý (hổ phách nổi bật), chưa đến lượt (xám trung tính).

### 2.2. `PB-12` — Tự động hóa Vòng đời Hợp đồng & Bảo vệ Xóa (`CTR-05`, `CTR-06`)
- **AC-12-01 (`CTR-05` — Lịch Việt Nam `UTC+7`)**: Toàn bộ phép so sánh ngày hiệu lực `effectiveFrom` / `effectiveTo` sử dụng ngày hiện tại theo múi giờ Việt Nam (`Asia/Ho_Chi_Minh`, fallback `SE Asia Standard Time` trên Windows) qua giao diện `IDateTimeProvider` để không lệch ngày trong khung `00:00–06:59` giờ Việt Nam.
- **AC-12-02 (3 nhánh chuyển trạng thái & tính bất biến khi chạy lặp)**:
  1. `Approved` → `Active`: khi `effectiveFrom <= todayVN <= effectiveTo` (ghi `AuditLog` hành động `AUTO_ACTIVATE`, phát sự kiện Outbox `contract.activated`).
  2. `Approved` → `Expired`: khi `effectiveTo < todayVN` (xử lý trường hợp hợp đồng được duyệt muộn đã quá hạn, ghi `AuditLog` `AUTO_EXPIRE`, phát sự kiện Outbox `contract.expired`).
  3. `Active` → `Expired`: khi `effectiveTo < todayVN` (ghi `AuditLog` `AUTO_EXPIRE`, phát sự kiện Outbox `contract.expired`).
  - Hợp đồng `Approved` có `effectiveFrom > todayVN` giữ nguyên `Approved` (không kích hoạt sớm).
  - Chạy tác vụ lặp lại nhiều lần trong cùng một ngày phải **idempotent** (`0` chuyển đổi dư, không ghi trùng `AuditLog`, không sinh trùng sự kiện Outbox).
- **AC-12-03 (Khóa phân tán & Tác nhân Nhật ký tường minh)**:
  - Tác vụ sử dụng khóa giao dịch PostgreSQL `pg_try_advisory_xact_lock` để tránh 2 tiến trình nền chạy chồng lên nhau.
  - Khi chạy tự động từ `ContractLifecycleBackgroundService`, bản ghi `AuditLog` **bắt buộc truyền tường minh** `ActorId = null`, `ActorName = "SYSTEM | Tác vụ tự động"`, `ActorRole = "System"` (tuyệt đối không để `CurrentUserService` fallback về nhân viên mặc định).
  - Khi Quản trị viên (`Admin`) gọi thủ công `POST /api/admin/jobs/contract-lifecycle/run`, bản ghi `AuditLog` ghi nhận rõ người kích hoạt từ JWT kèm ghi chú kích hoạt thủ công.
- **AC-12-04 (`CTR-06` — Chặn xóa hợp đồng `Active`)**:
  - Cung cấp `DELETE /api/contracts/{id}` dành cho `Sales` và `Admin`.
  - Chỉ cho phép xóa khi hợp đồng đang ở trạng thái `Draft` **và chưa có bất kỳ `WorkflowInstance` nào** (xóa sạch bản ghi hợp đồng, tệp đính kèm liên kết và ghi 1 bản ghi `AuditLog` hành động `DELETE` lưu snapshot JSON trước khi xóa trong cùng giao dịch).
  - Hợp đồng ở trạng thái `Active` (và mọi trạng thái khác ngoài `Draft` chưa trình duyệt: `Submitted`, `UnderReview`, `RevisionRequested`, `Approved`, `Expired`, `Cancelled`, `Rejected`) bị từ chối với **`422 Unprocessable Entity`** (`CONTRACT_DELETE_FORBIDDEN`).

### 2.3. `PB-14` — Transactional Outbox Pattern & Retry Worker (`APR-07`, Mục 5.5)
- **AC-14-01 (Ghi sự kiện nguyên tử trong cùng Transaction)**: Mọi nghiệp vụ phát sự kiện (`WorkflowEngineService`: `Submit`, `Approve`, `Reject`, `RequestRevision`; `ContractLifecycleService`: `AutoActivate`, `AutoExpire`) đều ghi bản ghi vào bảng `outbox_events` (`status = 'Pending'`) **trong cùng DB transaction** với lệnh cập nhật trạng thái hồ sơ và `AuditLog`. Nếu giao dịch nghiệp vụ rollback thì sự kiện cũng rollback; nếu đã commit thì sự kiện chắc chắn được lưu bền vững.
- **AC-14-02 (Khóa hàng đợi đa tiến trình `FOR UPDATE SKIP LOCKED`)**: `OutboxProcessor` claim lô sự kiện bằng truy vấn PostgreSQL `FOR UPDATE SKIP LOCKED` kèm thời hạn khóa `locked_until` để nhiều worker chạy song song không xử lý trùng 1 sự kiện và có thể thu hồi lại sự kiện bị treo (`Processing` quá hạn `locked_until`).
- **AC-14-03 (Cô lập lỗi & Retry Exponential Backoff — `APR-07`)**: Khi `IOutboxEventHandler` (hoặc kênh gửi `INotificationDeliveryChannel`) ném ngoại lệ:
  - Dữ liệu nghiệp vụ chính (`Contract`, `WorkflowInstance`) đã commit trước đó **giữ nguyên trạng thái 100%**.
  - Sự kiện Outbox tăng `retry_count += 1`, lưu thông báo lỗi vào `last_error`:
    - Nếu `retry_count < max_retries`: chuyển về `Pending` và đặt `next_attempt_at = UtcNow + min(baseDelaySeconds * 2^(retry_count - 1), maxDelaySeconds)`.
    - Nếu `retry_count >= max_retries`: chuyển sang `Failed` (dead-letter) chờ Quản trị viên kiểm tra và kích hoạt gửi lại.
- **AC-14-04 (Giám sát & Thử gửi lại cho `Admin`)**: `Admin` xem danh sách sự kiện Outbox theo trạng thái/loại sự kiện (`GET /api/admin/outbox-events`), gọi `POST /api/admin/outbox-events/{id}/retry` (chỉ áp dụng cho `Failed` hoặc `Pending`; sự kiện đã `Processed` trả `422 OUTBOX_EVENT_RETRY_FORBIDDEN`; ghi `AuditLog` `RETRY_OUTBOX`) và gọi `POST /api/admin/outbox-events/process-now` để kích hoạt xử lý ngay lập tức.
- **AC-14-05 (Tính mở rộng cho Sprint 07)**: Cơ chế đăng ký `IOutboxEventHandler` theo `EventType` cho phép Sprint 07 gắn thêm `ESignOutboxEventHandler` (`PB-24/25`) và `ExpiryAlertOutboxEventHandler` (`PB-28`) mà không cần sửa lõi `OutboxProcessor`.

### 2.4. `PB-13` — Dịch vụ Thông báo Bất đồng bộ (`Mục 4.9`, `APR-07`)
- **AC-13-01**: `NotificationOutboxEventHandler` xử lý đầy đủ **7 loại sự kiện** (`workflow.submitted`, `workflow.step_approved`, `workflow.approved`, `workflow.rejected`, `workflow.revision_requested`, `contract.activated`, `contract.expired`) và ánh xạ đúng danh sách người nhận, mức độ (`Info`/`Success`/`Warning`/`Danger`), tiêu đề/nội dung tiếng Việt nghiệp vụ và đường dẫn `action_url`.
- **AC-13-02 (Truy tìm người nhận cho sự kiện vòng đời hợp đồng)**: Khi phát sự kiện `contract.activated` / `contract.expired`, hệ thống ưu tiên lấy `SubmittedByUserId` từ `WorkflowInstance` đã duyệt gần nhất của hợp đồng; trường hợp hợp đồng không có lịch sử workflow (dữ liệu seed/đặc biệt), hệ thống tách mã nhân viên trước dấu ` | ` trong `Contract.CreatedBy` để tra trong `users.employee_code`.
- **AC-13-03 (Chống sinh thông báo trùng khi Retry)**: Mỗi thông báo mang khóa chống trùng duy nhất `dedup_key = "{outboxEventId}:{recipientUserId}"` được bảo vệ bằng chỉ mục `UNIQUE (dedup_key)` ở PostgreSQL (`InAppNotificationDeliveryChannel` bỏ qua an toàn nếu `dedup_key` đã tồn tại). Do đó ngay cả khi sự kiện Outbox được retry nhiều lần, người nhận chỉ nhận **duy nhất 1 bản ghi thông báo**.
- **AC-13-04 (Tách kênh gửi để kiểm thử Fault-Injection `APR-07`)**: Việc ghi thông báo đi qua giao diện `INotificationDeliveryChannel` (mặc định là `InAppNotificationDeliveryChannel`), cho phép kiểm thử tự động thay thế bằng kênh giả lập lỗi tạm thời mà không ảnh hưởng tới `WorkflowEngineService`.

### 2.5. `PB-27` — Chuông Thông báo trên Header & Trang Thông báo Cá nhân
- **AC-27-01**: Mọi nhân viên đã đăng nhập (cả 6 vai trò) thấy biểu tượng chuông kèm badge số thông báo chưa đọc trên thanh `Header` (hiển thị tối đa `99+`, giữ toàn bộ `Header` gọn trên 1 dòng ở `1366×768`) và dropdown xem nhanh 5 thông báo gần nhất.
- **AC-27-02**: Trang `/notifications` hỗ trợ lọc *Tất cả / Chưa đọc*, phân trang, bấm vào một thông báo sẽ tự đánh dấu đã đọc (nếu chưa đọc) và điều hướng thẳng đến `actionUrl` (VD: `/contracts/{id}`), kèm nút *Đánh dấu tất cả đã đọc*.
- **AC-27-03 (Chống IDOR nghiêm ngặt)**: Toàn bộ các endpoint `/api/notifications/**` luôn lọc cứng theo `recipient_user_id == currentUser.UserId`. Nếu người dùng A gọi `PATCH /api/notifications/{idCuaB}/read`, hệ thống trả về **`404 Not Found`** (`NOTIFICATION_NOT_FOUND`) và tuyệt đối không tiết lộ thông tin bản ghi của người dùng B. `PATCH /api/notifications/read-all` chỉ cập nhật các thông báo chưa đọc thuộc về chính `currentUser.UserId`.

---

## 3. Sơ đồ Chuyển Trạng thái Vòng đời Hợp đồng Mở rộng (`CTR-05`, `CTR-06`)

```mermaid
stateDiagram-v2
    [*] --> Draft : Tạo mới (PB-01) / Nhân bản từ Rejected (CTR-04)
    Draft --> [*] : Xóa bản nháp (DELETE - chỉ khi 0 WorkflowInstance, CTR-06)
    Draft --> Submitted : Gửi duyệt (PB-09, enqueue workflow.submitted)
    Submitted --> UnderReview : Duyệt bước trung gian (enqueue workflow.step_approved)
    Submitted --> Approved : Duyệt bước cuối 1 bước (enqueue workflow.approved)
    UnderReview --> Approved : Duyệt bước cuối (enqueue workflow.approved)
    Submitted --> RevisionRequested : Yêu cầu sửa (enqueue workflow.revision_requested)
    UnderReview --> RevisionRequested : Yêu cầu sửa (enqueue workflow.revision_requested)
    RevisionRequested --> Submitted : Gửi duyệt lại (enqueue workflow.submitted)
    Submitted --> Rejected : Từ chối (enqueue workflow.rejected)
    UnderReview --> Rejected : Từ chối (enqueue workflow.rejected)
    Approved --> Active : Tự động (effectiveFrom <= todayVN <= effectiveTo, CTR-05)
    Approved --> Expired : Tự động (effectiveTo < todayVN, CTR-05)
    Active --> Expired : Tự động (effectiveTo < todayVN, CTR-05)
    Active --> Active : Cấm xóa (DELETE -> 422 CONTRACT_DELETE_FORBIDDEN, CTR-06)
```

---

## 4. Ma trận Phân quyền RBAC & Chống IDOR Sprint 04

| Endpoint | `Sales` | `Operations` | `Accounting` | `Legal` | `Management` | `Admin` | Ghi chú ngữ cảnh / Bảo mật |
| :--- | :---: | :---: | :---: | :---: | :---: | :---: | :--- |
| `GET /api/contracts` *(mở rộng)* | Xem | Xem | Xem | Xem | Xem | Xem | Bổ sung 4 trường bước duyệt hiện tại (batch query) |
| `DELETE /api/contracts/{id}` | **Có** | `403` | `403` | `403` | `403` | **Có** | Chỉ xóa `Draft` chưa có `WorkflowInstance`; `Active`/khác → `422` (`CTR-06`) |
| `GET /api/approvals/progress` | Xem | Xem | Xem | Xem | Xem | Xem | Dùng chung đa chứng từ (`documentTypeCode`, `documentId`) |
| `POST /api/admin/jobs/contract-lifecycle/run` | `403` | `403` | `403` | `403` | `403` | **Có** | Chỉ `Admin`; chạy vòng đời hợp đồng theo ngày VN `UTC+7` |
| `GET /api/notifications` | Cá nhân | Cá nhân | Cá nhân | Cá nhân | Cá nhân | Cá nhân | Chỉ trả thông báo của `currentUser.UserId` |
| `GET /api/notifications/unread-count` | Cá nhân | Cá nhân | Cá nhân | Cá nhân | Cá nhân | Cá nhân | Đếm số thông báo chưa đọc của `currentUser.UserId` |
| `PATCH /api/notifications/{id}/read` | Cá nhân | Cá nhân | Cá nhân | Cá nhân | Cá nhân | Cá nhân | Chống IDOR: sai chủ sở hữu → `404 NOTIFICATION_NOT_FOUND` |
| `PATCH /api/notifications/read-all` | Cá nhân | Cá nhân | Cá nhân | Cá nhân | Cá nhân | Cá nhân | Chỉ đánh dấu đã đọc cho `currentUser.UserId` |
| `GET /api/admin/outbox-events` | `403` | `403` | `403` | `403` | `403` | **Có** | Chỉ `Admin` giám sát hàng đợi sự kiện |
| `POST /api/admin/outbox-events/{id}/retry` | `403` | `403` | `403` | `403` | `403` | **Có** | Chỉ `Admin`; chỉ retry `Failed`/`Pending`, ghi `AuditLog` |
| `POST /api/admin/outbox-events/process-now` | `403` | `403` | `403` | `403` | `403` | **Có** | Chỉ `Admin`; kích hoạt `OutboxProcessor` xử lý lô hiện tại |

---

## 5. Đặc tả Cơ sở Dữ liệu PostgreSQL (Migration Sprint 04)

Tên Migration EF Core: **`AddSprint04OutboxAndNotifications`** (hỗ trợ đầy đủ `Up` và `Down`, bảo toàn 100% dữ liệu & seed Sprint 01–03).

### 5.1. Bảng `outbox_events`

| Cột CSDL | Thuộc tính C# | Kiểu PostgreSQL | Bắt buộc | Ràng buộc & Ghi chú |
| :--- | :--- | :--- | :---: | :--- |
| `id` | `Id` | `UUID` | Có | Primary Key |
| `event_type` | `EventType` | `VARCHAR(100)` | Có | Thuộc 7 mã sự kiện chuẩn (mở rộng thêm ở Sprint 07) |
| `aggregate_type` | `AggregateType` | `VARCHAR(50)` | Có | VD: `WorkflowInstance`, `Contract` |
| `aggregate_id` | `AggregateId` | `UUID` | Có | Khóa định danh đối tượng phát sinh sự kiện |
| `payload_json` | `PayloadJson` | `JSONB` | Có | Dữ liệu sự kiện tự đủ để handler xử lý độc lập |
| `idempotency_key` | `IdempotencyKey` | `VARCHAR(150)` | Có | `UNIQUE` (`ux_outbox_events_idempotency_key`) chống ghi trùng sự kiện |
| `status` | `Status` | `VARCHAR(20)` | Có | Mặc định `'Pending'`; `CHECK (status IN ('Pending','Processing','Processed','Failed'))` |
| `retry_count` | `RetryCount` | `INTEGER` | Có | Mặc định `0`; `CHECK (retry_count >= 0)` |
| `max_retries` | `MaxRetries` | `INTEGER` | Có | Mặc định `5`; `CHECK (max_retries >= 1)` |
| `next_attempt_at` | `NextAttemptAt` | `TIMESTAMPTZ` | Có | Thời điểm UTC sớm nhất worker được phép lấy xử lý |
| `locked_until` | `LockedUntil` | `TIMESTAMPTZ` | Không | Thời điểm UTC hết hạn lease khi đang ở trạng thái `Processing` |
| `last_error` | `LastError` | `TEXT` | Không | Nội dung ngoại lệ lần xử lý thất bại gần nhất (tối đa 2000 ký tự) |
| `created_at` | `CreatedAt` | `TIMESTAMPTZ` | Có | Thời điểm UTC tạo sự kiện |
| `processed_at` | `ProcessedAt` | `TIMESTAMPTZ` | Không | Thời điểm UTC xử lý thành công (`status = 'Processed'`) |

**Chỉ mục bắt buộc trên `outbox_events`**:
- `ux_outbox_events_idempotency_key`: `UNIQUE (idempotency_key)`
- `ix_outbox_events_status_next_attempt`: Partial Index trên `(status, next_attempt_at)` `WHERE status IN ('Pending', 'Processing')`
- `ix_outbox_events_created_at`: Index trên `(created_at DESC)` phục vụ trang quản trị `/admin/outbox`

### 5.2. Bảng `notifications`

| Cột CSDL | Thuộc tính C# | Kiểu PostgreSQL | Bắt buộc | Ràng buộc & Ghi chú |
| :--- | :--- | :--- | :---: | :--- |
| `id` | `Id` | `UUID` | Có | Primary Key |
| `recipient_user_id` | `RecipientUserId` | `UUID` | Có | FK → `users(id)` (`ON DELETE CASCADE`) |
| `outbox_event_id` | `OutboxEventId` | `UUID` | Không | FK → `outbox_events(id)` (`ON DELETE SET NULL`) |
| `event_type` | `EventType` | `VARCHAR(100)` | Có | Mã sự kiện nguồn (VD: `workflow.approved`) |
| `title` | `Title` | `VARCHAR(250)` | Có | Tiêu đề ngắn gọn tiếng Việt nghiệp vụ |
| `message` | `Message` | `TEXT` | Có | Nội dung chi tiết (kèm mã hồ sơ, bước duyệt hoặc lý do) |
| `severity` | `Severity` | `VARCHAR(20)` | Có | Mặc định `'Info'`; `CHECK (severity IN ('Info','Success','Warning','Danger'))` |
| `entity_type` | `EntityType` | `VARCHAR(50)` | Không | VD: `Contract` |
| `entity_id` | `EntityId` | `UUID` | Không | Mã định danh hồ sơ liên kết |
| `entity_code` | `EntityCode` | `VARCHAR(50)` | Không | VD: `HD-2026-001` |
| `action_url` | `ActionUrl` | `VARCHAR(300)` | Không | Đường dẫn Frontend điều hướng (VD: `/contracts/{id}`) |
| `dedup_key` | `DedupKey` | `VARCHAR(200)` | Có | `UNIQUE` (`ux_notifications_dedup_key`), chuẩn `{outboxEventId}:{recipientUserId}` |
| `is_read` | `IsRead` | `BOOLEAN` | Có | Mặc định `false` |
| `read_at` | `ReadAt` | `TIMESTAMPTZ` | Không | Thời điểm UTC người dùng đánh dấu đã đọc |
| `created_at` | `CreatedAt` | `TIMESTAMPTZ` | Có | Thời điểm UTC tạo thông báo |

**Chỉ mục bắt buộc trên `notifications`**:
- `ux_notifications_dedup_key`: `UNIQUE (dedup_key)`
- `ix_notifications_recipient_read_created`: Index trên `(recipient_user_id, is_read, created_at DESC)`

### 5.3. Bảng `document_code_sequences` & Gia cố Lược đồ Sprint 04
Để ngăn việc tái sử dụng mã hợp đồng cũ sau khi xóa bản nháp (`DELETE /api/contracts/{id}` — `CTR-06`) làm sai lệch truy vết `audit_logs`, đồng thời dùng chung cho cấp mã `BG-YYYY-NNN` (Bảng giá), `BTT-YYYY-NNN` (Bảng thanh toán) và `PL-YYYY-NNN` (Phụ lục) ở Sprint 05–08, Migration Sprint 04 bổ sung bảng `document_code_sequences`:

| Cột CSDL | Thuộc tính C# | Kiểu PostgreSQL | Bắt buộc | Ràng buộc & Ghi chú |
| :--- | :--- | :--- | :---: | :--- |
| `document_type_code` | `DocumentTypeCode` | `VARCHAR(50)` | Có | Khóa chính kép `(document_type_code, year)` |
| `year` | `Year` | `INTEGER` | Có | `CHECK (year >= 2000 AND year <= 2999)` |
| `last_number` | `LastNumber` | `INTEGER` | Có | Mặc định `0`; `CHECK (last_number >= 0)`; cấp số nguyên tử qua `INSERT ... ON CONFLICT DO UPDATE SET last_number = last_number + 1 RETURNING last_number` |
| `updated_at` | `UpdatedAt` | `TIMESTAMPTZ` | Có | Thời điểm UTC cập nhật gần nhất |

Ngoài ra, Migration đồng thời:
- Nới rộng 8 cột lưu định dạng `ActorDisplay` (`contracts.created_by`, `contracts.updated_by`, `contract_attachments.uploaded_by`, `workflow_definitions.created_by`, `audit_logs.actor_name`, `workflow_instances.submitted_by_name`, `workflow_step_instances.assignee_name`, `workflow_step_instances.acted_by_name`) lên `VARCHAR(200)`.
- Bổ sung 2 chỉ mục trên bảng `contracts` là `ix_contracts_status_effective_dates (status, effective_from, effective_to)` (tối ưu Job `PB-12`) và `ix_contracts_created_at (created_at DESC)`.

### 5.4. Cấu hình Tác vụ Nền (`BackgroundWorkersOptions`)
Trong `appsettings.json` (môi trường `Development` / `Production`):
```json
"BackgroundWorkers": {
  "EnableOutboxWorker": true,
  "OutboxPollIntervalSeconds": 5,
  "OutboxBatchSize": 20,
  "OutboxLeaseSeconds": 60,
  "OutboxBaseRetryDelaySeconds": 5,
  "OutboxMaxRetryDelaySeconds": 300,
  "OutboxDefaultMaxRetries": 5,
  "EnableContractLifecycleWorker": true,
  "ContractLifecyclePollIntervalMinutes": 60
}
```
> **Quy chuẩn cho môi trường `Testing` / CI**: Khi `ASPNETCORE_ENVIRONMENT = Testing` (`.github/workflows/ci.yml` và `ApiDatabaseFixture`), cả `EnableOutboxWorker` và `EnableContractLifecycleWorker` mặc định tắt (`false`) để các ca kiểm thử tích hợp gọi trực tiếp `IOutboxProcessor.ProcessPendingBatchAsync()` và `IContractLifecycleService.RunAsync()` một cách tất định (deterministic), không phát sinh race condition nền.

---

## 6. Ma trận 7 Sự kiện Outbox → Thông báo (`PB-13`, `PB-14`)

| `event_type` | Nguồn phát sinh | `idempotency_key` gợi ý | Người nhận (`recipient_user_id`) | `severity` | Mẫu Tiêu đề & Nội dung | `action_url` |
| :--- | :--- | :--- | :--- | :---: | :--- | :--- |
| `workflow.submitted` | `WorkflowEngineService.SubmitDocumentAsync` | `wf-submit:{instanceId}` | Assignee Bước 1 | `Warning` | **Hồ sơ `{code}` cần bạn phê duyệt** — *`{submittedByName}` đã gửi duyệt hồ sơ `{code}` ({title}) tại Bước 1 ({stepName}).* | `/contracts/{docId}` |
| `workflow.step_approved` | `WorkflowEngineService.ApproveStepAsync` *(bước giữa)* | `wf-step-approve:{stepId}` | (1) Assignee Bước kế tiếp (`Warning`)<br>(2) Người trình duyệt (`Info`, nếu `submittedByUserId != actedByUserId`) | `Warning` / `Info` | (1) **Hồ sơ `{code}` đến lượt bạn phê duyệt** — *Bước `{k}` đã được duyệt; hồ sơ đang chờ bạn xử lý tại Bước `{k+1}` ({nextStepName}).*<br>(2) **Hồ sơ `{code}` đã được duyệt Bước `{k}`** — *`{actedByName}` đã phê duyệt Bước `{k}` ({stepName}), chuyển tiếp tới `{nextAssigneeName}`.* | `/contracts/{docId}` |
| `workflow.approved` | `WorkflowEngineService.ApproveStepAsync` *(bước cuối)* | `wf-approve:{instanceId}` | Người trình duyệt (`SubmittedByUserId`) | `Success` | **Hồ sơ `{code}` đã được phê duyệt hoàn tất** — *`{actedByName}` đã phê duyệt bước cuối cùng. Hồ sơ sẵn sàng kích hoạt hiệu lực.* | `/contracts/{docId}` |
| `workflow.rejected` | `WorkflowEngineService.RejectStepAsync` | `wf-reject:{stepId}` | Người trình duyệt (`SubmittedByUserId`) | `Danger` | **Hồ sơ `{code}` đã bị từ chối** — *`{actedByName}` đã từ chối tại Bước `{k}` ({stepName}). Lý do: {comment}.* | `/contracts/{docId}` |
| `workflow.revision_requested` | `WorkflowEngineService.RequestRevisionAsync` | `wf-revise:{stepId}` | Người trình duyệt (`SubmittedByUserId`) | `Warning` | **Hồ sơ `{code}` yêu cầu chỉnh sửa** — *`{actedByName}` yêu cầu bổ sung/chỉnh sửa tại Bước `{k}` ({stepName}). Nội dung: {comment}.* | `/contracts/{docId}` |
| `contract.activated` | `ContractLifecycleService.RunAsync` (`Approved → Active`) | `ctr-activate:{contractId}:{date}` | Người trình duyệt gần nhất (fallback: người tạo hợp đồng) | `Success` | **Hợp đồng `{code}` đã có hiệu lực** — *Hợp đồng `{code}` ({title}) đã tự động chuyển sang trạng thái Đang hiệu lực từ ngày `{effectiveFrom}`.* | `/contracts/{contractId}` |
| `contract.expired` | `ContractLifecycleService.RunAsync` (`Approved/Active → Expired`) | `ctr-expire:{contractId}:{date}` | Người trình duyệt gần nhất (fallback: người tạo hợp đồng) | `Warning` | **Hợp đồng `{code}` đã hết hiệu lực** — *Hợp đồng `{code}` ({title}) đã tự động chuyển sang trạng thái Hết hạn sau ngày `{effectiveTo}`.* | `/contracts/{contractId}` |

> **Cơ chế xử lý Retry Backoff (`OutboxProcessor`)**:
> - Công thức độ trễ: `delaySeconds = min(baseDelaySeconds * 2^(retryCount - 1), maxDelaySeconds)` (mặc định: lần 1 đợi `5s`, lần 2 đợi `10s`, lần 3 đợi `20s`, lần 4 đợi `40s`, lần 5 đạt `max_retries = 5` → chuyển trạng thái `Failed`).
> - Khi Quản trị viên bấm **Thử gửi lại** (`POST /api/admin/outbox-events/{id}/retry`), bản ghi được đặt lại `status = 'Pending'`, `retry_count = 0`, `next_attempt_at = UtcNow`, `locked_until = null`, `last_error = null`.

---

## 7. Hợp đồng Giao tiếp RESTful API (API Contract Sprint 04)

### 7.1. Mở rộng Nhóm API Hợp đồng (`/api/contracts`)
- **`GET /api/contracts`** (`[Authorize]`) — Mở rộng `ContractSummaryResponse` thêm 4 trường nullable (chỉ có giá trị khi hợp đồng đang ở trạng thái `Submitted` hoặc `UnderReview` và có `WorkflowInstance` ở trạng thái `InProgress`):
  ```json
  {
    "id": "uuid",
    "contractCode": "HD-2026-001",
    "title": "Hợp đồng dịch vụ vận tải container 2026",
    "customerId": "uuid",
    "customerName": "Công ty TNHH Xuất Nhập Khẩu Minh Phát",
    "status": "UnderReview",
    "effectiveFrom": "2026-12-01",
    "effectiveTo": "2027-11-30",
    "contractValue": 250000000,
    "createdBy": "NV-KD-001 | Nguyễn Văn An",
    "createdAt": "2026-12-15T08:00:00Z",
    "currentStepOrder": 2,
    "totalSteps": 2,
    "currentStepName": "Phê duyệt Ban Giám đốc",
    "currentAssigneeName": "BGD-001 | Võ Hoàng Huy"
  }
  ```
- **`DELETE /api/contracts/{id}`** (`[Authorize(Roles = "Sales,Admin")]` — `CTR-06`):
  - Nếu không tồn tại hợp đồng → `404 CONTRACT_NOT_FOUND`.
  - Nếu `contract.Status != "Draft"` hoặc hợp đồng đã từng có `WorkflowInstance` → **`422 Unprocessable Entity`** (`CONTRACT_DELETE_FORBIDDEN`).
  - Nếu hợp lệ: xóa hợp đồng cùng các tệp đính kèm liên kết và ghi 1 bản ghi `AuditLog` (`entityType = "Contract"`, `action = "DELETE"`, `oldStatus = "Draft"`, `oldValuesJson` chứa snapshot hợp đồng) trong cùng transaction → trả **`204 No Content`**.

### 7.2. API Tiến độ Phê duyệt Dùng chung (`/api/approvals/progress`)
- **`GET /api/approvals/progress?documentTypeCode=CONTRACT&documentId={id}`** (`[Authorize]`)
  - Response `200 OK` (`DocumentApprovalProgressResponse`):
    ```json
    {
      "documentTypeCode": "CONTRACT",
      "documentId": "uuid",
      "documentCode": "HD-2026-001",
      "documentTitle": "Hợp đồng dịch vụ vận tải container 2026",
      "documentStatus": "UnderReview",
      "hasWorkflow": true,
      "totalRounds": 2,
      "activeRound": {
        "roundNumber": 2,
        "workflowInstanceId": "uuid",
        "workflowDefinitionVersion": 1,
        "instanceVersion": 2,
        "status": "InProgress",
        "currentStepOrder": 2,
        "totalSteps": 2,
        "submittedByName": "NV-KD-001 | Nguyễn Văn An",
        "submittedAt": "2026-12-16T09:10:00Z",
        "completedAt": null
      },
      "completedSteps": [
        {
          "stepInstanceId": "uuid",
          "stepOrder": 1,
          "stepName": "Rà soát pháp chế",
          "requiredRole": "Legal",
          "assigneeUserId": "uuid",
          "assigneeName": "NV-PC-001 | Phạm Minh Dũng",
          "status": "Approved",
          "decision": "Approve",
          "comment": "Điều khoản pháp lý đầy đủ.",
          "actedByName": "NV-PC-001 | Phạm Minh Dũng",
          "actedAt": "2026-12-16T09:20:00Z",
          "canCurrentUserAct": false
        }
      ],
      "currentStep": {
        "stepInstanceId": "uuid",
        "stepOrder": 2,
        "stepName": "Phê duyệt Ban Giám đốc",
        "requiredRole": "Management",
        "assigneeUserId": "uuid",
        "assigneeName": "BGD-001 | Võ Hoàng Huy",
        "status": "InProgress",
        "decision": null,
        "comment": null,
        "actedByName": null,
        "actedAt": null,
        "canCurrentUserAct": true
      },
      "remainingSteps": [],
      "rounds": [ ... ]
    }
    ```
  - Trường hợp hồ sơ chưa từng gửi duyệt (`Draft`): vẫn trả `200 OK` với `hasWorkflow = false`, `totalRounds = 0`, `activeRound = null`, `completedSteps = []`, `currentStep = null`, `remainingSteps = []`, `rounds = []`.

### 7.3. API Tác vụ Vòng đời Hợp đồng (`/api/admin/jobs`)
- **`POST /api/admin/jobs/contract-lifecycle/run`** (`[Authorize(Roles = "Admin")]`)
  - Đánh giá toàn bộ hợp đồng theo ngày hiện tại Việt Nam (`IDateTimeProvider.TodayVietnam`), ghi `AuditLog` (`AUTO_ACTIVATE` / `AUTO_EXPIRE`) kèm thông tin Admin kích hoạt và enqueue sự kiện Outbox.
  - Response `200 OK` (`ContractLifecycleRunResultDto`):
    ```json
    {
      "evaluatedDate": "2026-12-17",
      "lockAcquired": true,
      "activatedCount": 2,
      "expiredCount": 1,
      "activatedContractCodes": ["HD-2026-004", "HD-2026-005"],
      "expiredContractCodes": ["HD-2026-001"],
      "executedAtUtc": "2026-12-17T10:15:00Z"
    }
    ```

### 7.4. Nhóm API Thông báo Cá nhân (`/api/notifications`)
- **`GET /api/notifications?unreadOnly=false&page=1&pageSize=20`** (`[Authorize]`)
  - Lọc cứng `recipient_user_id == currentUser.UserId`, sắp xếp `created_at DESC`.
  - Response `200 OK` (`NotificationPagedResponse`):
    ```json
    {
      "items": [
        {
          "id": "uuid",
          "eventType": "workflow.approved",
          "title": "Hồ sơ HD-2026-001 đã được phê duyệt hoàn tất",
          "message": "BGD-001 | Võ Hoàng Huy đã phê duyệt bước cuối cùng. Hồ sơ sẵn sàng kích hoạt hiệu lực.",
          "severity": "Success",
          "entityType": "Contract",
          "entityId": "uuid",
          "entityCode": "HD-2026-001",
          "actionUrl": "/contracts/uuid",
          "isRead": false,
          "readAt": null,
          "createdAt": "2026-12-17T10:00:00Z"
        }
      ],
      "page": 1,
      "pageSize": 20,
      "totalItems": 1,
      "totalPages": 1,
      "unreadCount": 1
    }
    ```
- **`GET /api/notifications/unread-count`** (`[Authorize]`)
  - Response `200 OK`: `{ "unreadCount": 3 }`
- **`PATCH /api/notifications/{id}/read`** (`[Authorize]`)
  - Chỉ cho phép cập nhật khi `id` tồn tại **và** `recipient_user_id == currentUser.UserId`; ngược lại trả `404 NOTIFICATION_NOT_FOUND`.
  - Nếu đã đọc trước đó, giữ nguyên `readAt` ban đầu và trả `200 OK` (idempotent).
  - Response `200 OK`: `NotificationDto`.
- **`PATCH /api/notifications/read-all`** (`[Authorize]`)
  - Đánh dấu toàn bộ thông báo `is_read = false` của `currentUser.UserId` thành `is_read = true`, `read_at = UtcNow`.
  - Response `200 OK`: `{ "markedCount": 3, "unreadCount": 0 }`.

### 7.5. Nhóm API Quản trị & Retry Outbox (`/api/admin/outbox-events`)
- **`GET /api/admin/outbox-events?status=&eventType=&page=1&pageSize=20`** (`[Authorize(Roles = "Admin")]`)
  - Sắp xếp `created_at DESC`.
  - Response `200 OK` (`OutboxEventPagedResponse`):
    ```json
    {
      "items": [
        {
          "id": "uuid",
          "eventType": "workflow.approved",
          "aggregateType": "WorkflowInstance",
          "aggregateId": "uuid",
          "idempotencyKey": "wf-approve:uuid",
          "status": "Processed",
          "retryCount": 0,
          "maxRetries": 5,
          "nextAttemptAt": "2026-12-17T10:00:00Z",
          "lockedUntil": null,
          "lastError": null,
          "createdAt": "2026-12-17T10:00:00Z",
          "processedAt": "2026-12-17T10:00:03Z"
        }
      ],
      "page": 1,
      "pageSize": 20,
      "totalItems": 12,
      "totalPages": 1,
      "summary": {
        "pendingCount": 0,
        "processingCount": 0,
        "processedCount": 11,
        "failedCount": 1
      }
    }
    ```
- **`POST /api/admin/outbox-events/{id}/retry`** (`[Authorize(Roles = "Admin")]`)
  - Không tìm thấy → `404 OUTBOX_EVENT_NOT_FOUND`.
  - Nếu `status` là `Processed` hoặc `Processing` → `422 OUTBOX_EVENT_RETRY_FORBIDDEN`.
  - Nếu `status` là `Failed` hoặc `Pending`: đặt lại `status = "Pending"`, `retry_count = 0`, `next_attempt_at = UtcNow`, `locked_until = null`, `last_error = null`, ghi 1 `AuditLog` (`entityType = "OutboxEvent"`, `action = "RETRY_OUTBOX"`) → trả `200 OK` (`OutboxEventDto`).
- **`POST /api/admin/outbox-events/process-now`** (`[Authorize(Roles = "Admin")]`)
  - Gọi trực tiếp `IOutboxProcessor.ProcessPendingBatchAsync()` xử lý lô sự kiện đến hạn.
  - Response `200 OK`: `{ "claimedCount": 2, "processedCount": 2, "retriedCount": 0, "failedCount": 0, "executedAtUtc": "2026-12-17T10:05:00Z" }`.

---

## 8. Danh mục Mã lỗi Chuẩn hóa RFC 7807 (`ProblemDetails`) Bổ sung & Gia cố Sprint 04

| HTTP Status | `errorCode` | Ngữ cảnh phát sinh | Quy tắc liên quan |
| :---: | :--- | :--- | :---: |
| `422` | `CONTRACT_DELETE_FORBIDDEN` | Cố xóa hợp đồng đang `Active` hoặc không ở `Draft` / đã có lịch sử phê duyệt | `CTR-06`, `PB-12` |
| `404` | `NOTIFICATION_NOT_FOUND` | Không tìm thấy thông báo hoặc thông báo thuộc về người dùng khác (chống IDOR) | `PB-27` |
| `404` | `OUTBOX_EVENT_NOT_FOUND` | Không tìm thấy bản ghi sự kiện trong bảng `outbox_events` | `PB-14` |
| `422` | `OUTBOX_EVENT_RETRY_FORBIDDEN` | Cố kích hoạt thử gửi lại sự kiện đã `Processed` hoặc đang `Processing` | `PB-14` |
| `404` | `DOCUMENT_NOT_FOUND` | Không tìm thấy hồ sơ chứng từ khi truy vấn tiến độ đa chứng từ | `PB-11` |
| `401` | `TOKEN_REVOKED` | Phiên JWT bị thu hồi tức thì do tài khoản đổi vai trò hoặc đặt lại mật khẩu | Bảo mật Sprint 04 |
| `422` | `ADMIN_ROLE_CHANGE_FORBIDDEN` | Chặn Quản trị viên tự hạ vai trò chính mình hoặc hạ vai trò Admin hoạt động cuối cùng | Bảo mật Sprint 04 |
| `422` | `LAST_ADMIN_LOCK_FORBIDDEN` | Chặn khóa tài khoản Quản trị viên hoạt động cuối cùng trong hệ thống | Bảo mật Sprint 04 |
| `422` | `WORKFLOW_DEFINITION_IMMUTABLE` | Chặn chỉnh sửa trực tiếp phiên bản quy trình đang `Active` hoặc đã phát sinh hồ sơ trình duyệt | `PB-08` |
| `422` | `WORKFLOW_NOT_REQUIRED` | Loại hồ sơ không cấu hình yêu cầu quy trình phê duyệt | `PB-08` |
| `400` | `INVALID_ATTACHMENT` | Tệp đính kèm sai định dạng, giả mạo chữ ký (magic bytes) hoặc vượt giới hạn dung lượng/số lượng | `CTR-02`, Bảo mật |

---

## 9. Chuẩn hóa Hành động Ghi nhận Nhật ký (`audit_logs`) Sprint 04

Mở rộng `AuditActionConstants` (giữ nguyên tính append-only bất biến):
- **`EntityTypes` bổ sung**: `OutboxEvent`, `Notification`.
- **`Actions` bổ sung**:
  - `DELETE` (trên `Contract`: `Draft` → `null`, lưu snapshot JSON đầy đủ trước khi xóa).
  - `AUTO_ACTIVATE` (trên `Contract`: `Approved` → `Active`, ghi tác nhân `SYSTEM | Tác vụ tự động` nếu chạy nền hoặc thông tin `Admin` nếu chạy thủ công).
  - `AUTO_EXPIRE` (trên `Contract`: `Approved`/`Active` → `Expired`, ghi tác nhân `SYSTEM | Tác vụ tự động` nếu chạy nền hoặc thông tin `Admin` nếu chạy thủ công).
  - `RETRY_OUTBOX` (trên `OutboxEvent`: `Failed`/`Pending` → `Pending`, ghi `Admin` thao tác và thông tin lỗi cũ trong `oldValuesJson`).
