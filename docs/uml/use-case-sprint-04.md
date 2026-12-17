# Mô hình hóa Use Case UML & Đặc tả Kịch bản Nghiệp vụ
## Phạm vi: Sprint 04 — Theo dõi Tiến độ Phê duyệt, Vòng đời Hợp đồng Tự động, Outbox Pattern & Thông báo Bất đồng bộ (`PB-11`, `PB-12`, `PB-13`, `PB-14`, `PB-27`)

| Thuộc tính | Nội dung chi tiết |
| :--- | :--- |
| **Mã Product Backlog** | `PB-11` (`#104`), `PB-12` (`#105`), `PB-13` (`#106`), `PB-14` (`#107`), `PB-27` (`#108`) |
| **Thuộc Sprint** | `Sprint 04` (Milestone `#4`) |
| **Mã công việc (Task)** | `TASK-58` — Thiết kế sơ đồ Use Case UML Sprint 04 (`UC-19`..`UC-24`) |
| **Liên kết GitHub Issues** | Issues `#104`..`#108`, Issue `#111` (`TASK-58`) |
| **Người thực hiện** | Nguyễn Khả Như (`KN12345N`) — Phân tích Nghiệp vụ (BA) |
| **Tài liệu tham chiếu** | `docs/specs/sprint-04-spec.md` (`TASK-57`), `docs/uml/use-case-sprint-03.md` |

---

## 1. Tác nhân (Actors) và Danh sách Use Case Sprint 04

### 1.1. Danh sách Tác nhân
| STT | Tác nhân | Mã vai trò / Loại | Phạm vi tham gia trong Sprint 04 |
| :---: | :--- | :---: | :--- |
| 1 | **Nhân viên (Tổng quát)** | Toàn bộ 6 vai trò (`Sales`, `Operations`, `Accounting`, `Legal`, `Management`, `Admin`) | Xem tiến độ phê duyệt dùng chung và người đang giữ hồ sơ trên danh sách/chi tiết hợp đồng; xem chuông thông báo chưa đọc trên Header; mở trang `/notifications` lọc và đánh dấu đã đọc thông báo của riêng mình. |
| 2 | **Nhân viên Kinh doanh** | `Sales` | Thực hiện xóa hợp đồng ở trạng thái Bản nháp (`Draft`) chưa trình duyệt (`CTR-06`); nhận thông báo khi hợp đồng được duyệt, bị từ chối, yêu cầu chỉnh sửa, tự động có hiệu lực hoặc hết hạn. |
| 3 | **Quản trị Hệ thống** | `Admin` | Giám sát hàng đợi sự kiện Outbox (`/admin/outbox`), kích hoạt thử gửi lại sự kiện lỗi (`Failed`) hoặc chạy xử lý ngay; kích hoạt thủ công tác vụ cập nhật vòng đời hợp đồng; thực hiện xóa bản nháp hợp đồng khi cần thiết. |
| 4 | **Tác vụ nền Vòng đời Hợp đồng** | `System Worker` (`ContractLifecycleBackgroundService`) | Chạy định kỳ theo lịch Việt Nam (`UTC+7`) để tự động chuyển `Approved → Active`, `Approved/Active → Expired`, ghi `AuditLog` hệ thống và tạo sự kiện Outbox. |
| 5 | **Tác vụ nền Xử lý Outbox** | `System Worker` (`OutboxWorkerBackgroundService`) | Quét và khóa lô sự kiện bằng `FOR UPDATE SKIP LOCKED`, chuyển phát tới `NotificationOutboxEventHandler` (chống trùng `dedup_key`), thực hiện retry backoff khi kênh gửi lỗi và đánh dấu `Failed` nếu vượt ngưỡng `max_retries`. |

### 1.2. Danh sách Use Case Sprint 04 (`UC-19` .. `UC-24`)
| Mã UC | Tên Use Case | Liên kết PB | Quan hệ UML |
| :---: | :--- | :---: | :--- |
| **UC-19** | Theo dõi tiến độ phê duyệt hồ sơ dùng chung & người đang giữ hồ sơ | `PB-11` | `<<include>>` UC-02 |
| **UC-20** | Xóa hợp đồng bản nháp & bảo vệ chặn xóa hợp đồng hiệu lực (`CTR-06`) | `PB-12` | `<<include>>` UC-02, UC-10 |
| **UC-21** | Tự động cập nhật trạng thái hiệu lực & hết hạn hợp đồng (`CTR-05`) | `PB-12` | `<<include>>` UC-10, UC-22 |
| **UC-22** | Lưu và chuyển phát sự kiện bất đồng bộ qua Outbox Pattern (`APR-07`) | `PB-13`, `PB-14` | `<<extend>>` UC-14, UC-17, UC-18, UC-21 |
| **UC-23** | Xem chuông thông báo, danh sách thông báo cá nhân & đánh dấu đã đọc | `PB-27` | `<<include>>` UC-02 |
| **UC-24** | Giám sát hàng đợi Outbox, thử gửi lại sự kiện lỗi & chạy tác vụ vòng đời | `PB-12`, `PB-14` | `<<include>>` UC-02, UC-10 |

---

## 2. Sơ đồ Use Case Tổng thể Sprint 04

### 2.1. Biểu diễn trực quan (Mermaid Flowchart)

```mermaid
flowchart LR
    Employee(["Nhân viên<br/>(6 phòng ban)"])
    Sales(["Nhân viên Kinh doanh<br/>(Sales)"])
    Admin(["Quản trị Hệ thống<br/>(Admin)"])
    LifecycleWorker(["Tác vụ nền<br/>Vòng đời Hợp đồng"])
    OutboxWorker(["Tác vụ nền<br/>Outbox Worker"])

    Sales -.->|"kế thừa"| Employee
    Admin -.->|"kế thừa"| Employee

    subgraph System["Hệ thống Quản trị Kinh doanh ABC — Phạm vi Sprint 04"]
        UC19(["UC-19: Theo dõi tiến độ phê duyệt dùng chung"])
        UC20(["UC-20: Xóa hợp đồng Draft & chặn xóa Active (CTR-06)"])
        UC21(["UC-21: Tự động chuyển Approved → Active → Expired (CTR-05)"])
        UC22(["UC-22: Xử lý Outbox & sinh Thông báo bất đồng bộ (APR-07)"])
        UC23(["UC-23: Xem chuông & đánh dấu đã đọc thông báo cá nhân"])
        UC24(["UC-24: Giám sát Outbox, Retry sự kiện & chạy Job thủ công"])
        UC10(["UC-10: Ghi nhận Audit Log (Append-Only)"])

        UC20 -. "«include»" .-> UC10
        UC21 -. "«include»" .-> UC10
        UC21 -. "«include»" .-> UC22
        UC24 -. "«include»" .-> UC10
        UC24 -. "«extend»" .-> UC21
        UC24 -. "«extend»" .-> UC22
    end

    Employee --> UC19
    Employee --> UC23
    Sales --> UC20
    Admin --> UC20
    Admin --> UC24
    LifecycleWorker --> UC21
    OutboxWorker --> UC22
```

### 2.2. Mã nguồn PlantUML chuẩn

```plantuml
@startuml Sprint04_UseCase_Diagram
left to right direction
skinparam packageStyle rectangle

actor "Nhân viên (6 phòng ban)" as Employee
actor "Nhân viên Kinh doanh" as Sales
actor "Quản trị Hệ thống" as Admin
actor "Tác vụ nền Vòng đời\n(Lifecycle Worker)" as LifecycleWorker
actor "Tác vụ nền Outbox\n(Outbox Worker)" as OutboxWorker

Sales --|> Employee
Admin --|> Employee

rectangle "Hệ thống Quản trị Kinh doanh ABC — Sprint 04" {
  usecase "UC-19: Theo dõi tiến độ phê duyệt\ndùng chung & người đang xử lý" as UC19
  usecase "UC-20: Xóa hợp đồng Bản nháp\n& chặn xóa Active (CTR-06)" as UC20
  usecase "UC-21: Tự động cập nhật hiệu lực\nApproved -> Active -> Expired (CTR-05)" as UC21
  usecase "UC-22: Xử lý Outbox bất đồng bộ\n& gửi Thông báo (APR-07)" as UC22
  usecase "UC-23: Xem chuông, danh sách\n& đánh dấu đã đọc thông báo cá nhân" as UC23
  usecase "UC-24: Giám sát Outbox, Retry lỗi\n& kích hoạt Job thủ công" as UC24
  usecase "UC-10: Ghi nhận Audit Log\n(Append-Only)" as UC10

  UC20 ..> UC10 : <<include>>
  UC21 ..> UC10 : <<include>>
  UC21 ..> UC22 : <<include>>
  UC24 ..> UC10 : <<include>>
  UC24 ..> UC21 : <<extend>>
  UC24 ..> UC22 : <<extend>>
}

Employee --> UC19
Employee --> UC23
Sales --> UC20
Admin --> UC20
Admin --> UC24
LifecycleWorker --> UC21
OutboxWorker --> UC22
@enduml
```

---

## 3. Đặc tả Chi tiết Các Use Case Trọng tâm (`UC-19` .. `UC-24`)

### 3.1. `UC-19` — Theo dõi Tiến độ Phê duyệt Dùng chung & Người đang giữ Hồ sơ (`PB-11`)
- **Tác nhân chính**: Nhân viên (tất cả 6 phòng ban).
- **Tiền điều kiện**: Người dùng đã đăng nhập hợp lệ bằng JWT.
- **Luồng chính**:
  1. Tại màn hình Danh sách hợp đồng (`/contracts`), hệ thống nạp dữ liệu qua `GET /api/contracts` kèm 1 truy vấn batch lấy bước duyệt đang mở cho các hợp đồng `Submitted`/`UnderReview`, hiển thị dòng phụ gọn *"Chờ: {Tên người duyệt} ({Bước}/{Tổng})"* ngay dưới badge trạng thái mà không thêm cột gây tràn ngang.
  2. Khi người dùng mở Chi tiết hợp đồng (`/contracts/:id`), thành phần `<ApprovalProgressTimeline />` gọi `GET /api/approvals/progress?documentTypeCode=CONTRACT&documentId={id}`.
  3. Hệ thống hiển thị trực quan:
     - Các bước đã hoàn thành (kèm người xử lý, quyết định, thời điểm, nhận xét).
     - Bước đang chờ xử lý nổi bật với tên người đang giữ hồ sơ.
     - Các bước còn lại chưa đến lượt.
     - Bộ chuyển đổi giữa các vòng duyệt nếu hồ sơ từng được yêu cầu chỉnh sửa và trình duyệt lại.
- **Luồng thay thế**:
  - Hồ sơ ở trạng thái `Draft` chưa từng trình duyệt: API trả `hasWorkflow = false`, giao diện hiển thị trạng thái chờ gửi duyệt gọn gàng.

### 3.2. `UC-20` — Xóa Hợp đồng Bản nháp & Bảo vệ Chặn xóa Hợp đồng Hiệu lực (`CTR-06`, `PB-12`)
- **Tác nhân chính**: Nhân viên Kinh doanh (`Sales`) hoặc Quản trị Hệ thống (`Admin`).
- **Tiền điều kiện**: Đăng nhập với vai trò `Sales` hoặc `Admin`; hợp đồng tồn tại trong CSDL.
- **Luồng chính**:
  1. Người dùng mở Chi tiết hợp đồng ở trạng thái `Draft` chưa từng gửi duyệt và bấm nút **Xóa bản nháp**.
  2. Giao diện mở hộp thoại xác nhận; sau khi xác nhận, gọi `DELETE /api/contracts/{id}`.
  3. Backend kiểm tra hợp đồng tồn tại, `Status == Draft` và không có `WorkflowInstance` nào liên kết.
  4. Trong cùng giao dịch PostgreSQL, hệ thống ghi 1 bản ghi `AuditLog` (`action = DELETE`, lưu snapshot `oldValuesJson` của hợp đồng), xóa tệp đính kèm và bản ghi hợp đồng, sau đó trả `204 No Content`.
- **Luồng ngoại lệ**:
  - Hợp đồng ở trạng thái `Active` (hoặc `Submitted`, `UnderReview`, `RevisionRequested`, `Approved`, `Expired`, `Cancelled`, `Rejected`) → trả **`422 Unprocessable Entity`** (`CONTRACT_DELETE_FORBIDDEN`), giữ nguyên dữ liệu hợp đồng.
  - Người dùng thuộc vai trò khác (`Operations`, `Accounting`, `Legal`, `Management`) gọi API → trả `403 Forbidden`.

### 3.3. `UC-21` — Tự động Cập nhật Hiệu lực & Hết hạn Hợp đồng (`CTR-05`, `PB-12`)
- **Tác nhân chính**: Tác vụ nền Vòng đời Hợp đồng (`ContractLifecycleBackgroundService`) hoặc Quản trị viên kích hoạt thủ công qua `UC-24`.
- **Tiền điều kiện**: PostgreSQL đang hoạt động; không có tiến trình lifecycle khác đang giữ advisory lock.
- **Luồng chính**:
  1. Tác vụ mở giao dịch PostgreSQL và chiếm khóa `pg_try_advisory_xact_lock`. Nếu không chiếm được khóa (tiến trình khác đang chạy), thoát an toàn với `lockAcquired = false`.
  2. Xác định ngày hiện tại `todayVN` theo múi giờ Việt Nam (`Asia/Ho_Chi_Minh` / `UTC+7`) qua `IDateTimeProvider`.
  3. Quét và cập nhật đúng 3 nhánh:
     - `Approved` có `effectiveFrom <= todayVN <= effectiveTo` → `Active` (`AuditLog` `AUTO_ACTIVATE`, enqueue Outbox `contract.activated`).
     - `Approved` có `effectiveTo < todayVN` → `Expired` (`AuditLog` `AUTO_EXPIRE`, enqueue Outbox `contract.expired`).
     - `Active` có `effectiveTo < todayVN` → `Expired` (`AuditLog` `AUTO_EXPIRE`, enqueue Outbox `contract.expired`).
  4. Nếu chạy nền tự động, ghi `AuditLog` với tác nhân tường minh `ActorId = null`, `ActorName = "SYSTEM | Tác vụ tự động"`, `ActorRole = "System"`.
  5. Commit giao dịch (bảo đảm cập nhật trạng thái, `AuditLog` và `outbox_events` hoàn toàn nguyên tử).
- **Luồng thay thế**:
  - Hợp đồng `Approved` có `effectiveFrom > todayVN`: bỏ qua, giữ nguyên `Approved`.
  - Chạy lại lần thứ 2 trong cùng ngày: không có hợp đồng nào thỏa điều kiện → `activatedCount = 0`, `expiredCount = 0` (idempotent 100%).

### 3.4. `UC-22` — Lưu & Chuyển phát Sự kiện Bất đồng bộ qua Outbox Pattern (`APR-07`, `PB-13`, `PB-14`)
- **Tác nhân chính**: Tác vụ nền Outbox (`OutboxWorkerBackgroundService` / `OutboxProcessor`).
- **Tiền điều kiện**: Có bản ghi trong `outbox_events` ở trạng thái `Pending` với `next_attempt_at <= NOW()` (hoặc `Processing` đã quá hạn `locked_until`).
- **Luồng chính**:
  1. Trong mỗi chu kỳ quét, `OutboxProcessor` mở giao dịch claim lô bản ghi bằng `SELECT ... FROM outbox_events ... FOR UPDATE SKIP LOCKED`, cập nhật `status = 'Processing'` và `locked_until = NOW() + leaseSeconds`.
  2. Với từng sự kiện đã claim, bộ điều phối gọi `NotificationOutboxEventHandler` tương ứng với `event_type` (7 loại sự kiện).
  3. Handler giải mã `payload_json`, xác định danh sách người nhận và gọi `INotificationDeliveryChannel.DeliverAsync(...)` tạo bản ghi `notifications` với `dedup_key = "{outboxEventId}:{recipientUserId}"` (bỏ qua an toàn nếu `dedup_key` đã tồn tại).
  4. Khi thành công, cập nhật `outbox_events`: `status = 'Processed'`, `processed_at = NOW()`, `locked_until = NULL`, `last_error = NULL`.
- **Luồng ngoại lệ (`APR-07` — Dịch vụ thông báo tạm lỗi)**:
  1. Kênh gửi `INotificationDeliveryChannel` ném ngoại lệ tạm thời.
  2. Dữ liệu phê duyệt / vòng đời hợp đồng đã commit trước đó **hoàn toàn không bị ảnh hưởng**.
  3. Worker tăng `retry_count += 1`, lưu nội dung lỗi vào `last_error` và giải phóng `locked_until = NULL`:
     - Nếu `retry_count < max_retries`: chuyển về `Pending` và tính `next_attempt_at` theo exponential backoff.
     - Nếu `retry_count >= max_retries`: chuyển sang `Failed` (dead-letter) chờ `Admin` xử lý qua `UC-24`.

### 3.5. `UC-23` — Xem Chuông Thông báo, Danh sách Thông báo Cá nhân & Đánh dấu Đã đọc (`PB-27`)
- **Tác nhân chính**: Nhân viên (tất cả 6 phòng ban).
- **Tiền điều kiện**: Người dùng đã đăng nhập hợp lệ.
- **Luồng chính**:
  1. Sau khi đăng nhập, thành phần `NotificationBell` trên `Header` gọi `GET /api/notifications/unread-count` hiển thị số thông báo chưa đọc.
  2. Khi người dùng bấm vào chuông, dropdown gọi `GET /api/notifications?page=1&pageSize=5` hiển thị 5 thông báo gần nhất kèm thời gian và trạng thái đọc.
  3. Người dùng bấm vào 1 thông báo (trên dropdown hoặc trang `/notifications`): nếu chưa đọc, hệ thống gọi `PATCH /api/notifications/{id}/read`, giảm ngay bộ đếm chưa đọc và điều hướng thẳng đến `actionUrl` (VD: `/contracts/{id}`).
  4. Tại trang `/notifications`, người dùng có thể lọc *Tất cả / Chưa đọc*, chuyển trang, hoặc bấm **Đánh dấu tất cả đã đọc** (`PATCH /api/notifications/read-all`).
- **Luồng ngoại lệ (Chống IDOR)**:
  - Nếu người dùng A gửi `PATCH /api/notifications/{idCuaB}/read` với mã thông báo thuộc người dùng B → hệ thống trả **`404 NOTIFICATION_NOT_FOUND`** và không thay đổi dữ liệu của người dùng B.

### 3.6. `UC-24` — Giám sát Hàng đợi Outbox, Thử gửi lại Sự kiện Lỗi & Chạy Tác vụ Vòng đời (`PB-12`, `PB-14`)
- **Tác nhân chính**: Quản trị Hệ thống (`Admin`).
- **Tiền điều kiện**: Đăng nhập với vai trò `Admin`.
- **Luồng chính**:
  1. Quản trị viên mở màn hình `/admin/outbox`, hệ thống gọi `GET /api/admin/outbox-events` hiển thị bảng sự kiện kèm bộ đếm thống kê (`Pending`, `Processing`, `Processed`, `Failed`) và lọc theo trạng thái / loại sự kiện.
  2. Với sự kiện ở trạng thái `Failed` (hoặc `Pending` muốn đẩy ngay), Quản trị viên bấm **Thử gửi lại** (`POST /api/admin/outbox-events/{id}/retry`) để đặt lại `status = 'Pending'`, `retry_count = 0`, ghi `AuditLog` (`RETRY_OUTBOX`).
  3. Quản trị viên có thể bấm **Xử lý hàng đợi ngay** (`POST /api/admin/outbox-events/process-now`) để kích hoạt `OutboxProcessor` chạy ngay không cần chờ chu kỳ polling.
  4. Quản trị viên có thể bấm **Chạy cập nhật hiệu lực hợp đồng** (`POST /api/admin/jobs/contract-lifecycle/run`) để thực thi `UC-21` tức thì và xem báo cáo số hợp đồng vừa kích hoạt / hết hạn.
- **Luồng ngoại lệ**:
  - Người dùng không có vai trò `Admin` gọi API → `403 Forbidden`.
  - Gọi thử gửi lại sự kiện đã `Processed` hoặc đang `Processing` → `422 OUTBOX_EVENT_RETRY_FORBIDDEN`.
  - Mã sự kiện không tồn tại → `404 OUTBOX_EVENT_NOT_FOUND`.
