# Bộ Kịch bản Kiểm thử Chi tiết (Test Cases) — Sprint 04
## Phạm vi: `PB-11` (Tiến độ phê duyệt dùng chung), `PB-12` (Vòng đời hợp đồng tự động & `CTR-05`/`CTR-06`), `PB-13` (Thông báo bất đồng bộ), `PB-14` (Outbox Pattern & Retry `APR-07`), `PB-27` (Chuông & Hộp thông báo cá nhân) và Gia cố Bảo mật Sprint 01–03

| Thuộc tính | Nội dung chi tiết |
| :--- | :--- |
| **Mã Product Backlog** | `PB-11` (`#104`), `PB-12` (`#105`), `PB-13` (`#106`), `PB-14` (`#107`), `PB-27` (`#108`) |
| **Thuộc Sprint** | `Sprint 04` (Milestone `#4`) |
| **Mã công việc (Task)** | `TASK-63` — Viết bộ Test Cases chi tiết Sprint 04 (`PB-11..14`, `PB-27`, `APR-07`, `CTR-05/06`) |
| **Liên kết GitHub Issues** | Issues `#104..#108`, Issue `#116` (`TASK-63`) |
| **Người thực hiện** | Đặng Hữu Phú (`PhuHuuDang`) — QA & Automation Testing |
| **Tài liệu tham chiếu** | `docs/specs/sprint-04-spec.md` (`TASK-57`), `docs/uml/use-case-sprint-04.md` (`TASK-58`), `docs/testing/test-cases-sprint-03.md` |

---

## 1. Tổng hợp Phân bổ 58 Kịch bản Kiểm thử Sprint 04

| Phân hệ / PB | Mã Test Case | Số lượng | Mục tiêu kiểm chứng trọng tâm |
| :--- | :---: | :---: | :--- |
| **PB-11**: Tiến độ phê duyệt dùng chung & Người giữ hồ sơ | `TC-PB11-01` .. `TC-PB11-08` | 8 | Enrich `GET /api/contracts` (batch query), `GET /api/approvals/progress` (1 vòng / nhiều vòng / Draft), không tràn ngang `1366×768` |
| **PB-12**: Vòng đời hợp đồng tự động & Bảo vệ xóa | `TC-PB12-01` .. `TC-PB12-13` | 13 | Lịch VN `UTC+7` (`CTR-05`), 3 nhánh (`Approved→Active`, `Approved→Expired`, `Active→Expired`), idempotent, `AuditLog` `SYSTEM`, `DELETE` `Draft` vs `422` `Active` (`CTR-06`), chống tái sử dụng mã HĐ (`document_code_sequences`), Admin job trigger |
| **PB-14**: Outbox Pattern, `SKIP LOCKED` & Fault-Injection `APR-07` | `TC-PB14-01` .. `TC-PB14-12` | 12 | Schema `outbox_events`, enqueue nguyên tử cùng DB transaction, `FOR UPDATE SKIP LOCKED`, **Fault-Injection `APR-07`** (kênh thông báo lỗi → `Approved` nguyên vẹn → retry backoff → `Failed` → Admin retry → `Processed`), RBAC `/api/admin/outbox-events/**` |
| **PB-13**: Dịch vụ Thông báo bất đồng bộ (7 sự kiện & Dedup) | `TC-PB13-01` .. `TC-PB13-09` | 9 | Đủ 7 `event_type`, đúng người nhận & mức độ `severity`, truy tìm người nhận sự kiện vòng đời hợp đồng, ràng buộc `UNIQUE(dedup_key)` chống trùng khi retry |
| **PB-27**: Chuông thông báo, Trang `/notifications` & Chống IDOR | `TC-PB27-01` .. `TC-PB27-08` | 8 | Danh sách cá nhân, lọc chưa đọc, `unread-count`, `PATCH /{id}/read`, `PATCH /read-all`, **chống IDOR (`404 NOTIFICATION_NOT_FOUND`)**, đồng bộ badge Header & giao diện E2E |
| **Gia cố Bảo mật & Hồi quy Sprint 01–03** | `TC-SEC-01` .. `TC-SEC-08` | 8 | Thu hồi JWT khi đổi `Role`/mật khẩu, chặn Admin tự hạ quyền, bảo mật tệp (magic bytes, separator, `CTR-01` trên HĐ khóa, IDOR tệp chéo HĐ), bổ sung 6 kịch bản deterministic Sprint 03 |
| **Tổng cộng** | **58 Test Cases** | **58** | **Phủ 100% AC Sprint 04 + Bảo mật & Hồi quy trọng yếu Sprint 01–03** |

---

## 2. Kịch bản Kiểm thử `PB-11` — Theo dõi Tiến độ Phê duyệt Dùng chung

| Mã TC | Tên kịch bản | Tiền điều kiện | Bước thực hiện / Dữ liệu đầu vào | Kết quả mong đợi | Mức độ |
| :---: | :--- | :--- | :--- | :--- | :---: |
| **TC-PB11-01** | `GET /api/contracts` trả thông tin người đang giữ hồ sơ cho HĐ `Submitted` | HĐ H1 vừa gửi duyệt, đang ở Bước 1 giao `dung.pham` (`Legal`) | Gọi `GET /api/contracts?search=H1` | `200 OK`; phần tử H1 có `currentStepOrder = 1`, `totalSteps = 2`, `currentStepName = "Rà soát pháp chế"`, `currentAssigneeName = "NV-PC-001 \| Phạm Minh Dũng"`. | Cao |
| **TC-PB11-02** | `GET /api/contracts` cập nhật người giữ hồ sơ khi chuyển sang Bước 2 (`UnderReview`) | Pháp chế đã duyệt Bước 1, chuyển sang `huy.vo` (`Management`) | Gọi `GET /api/contracts?search=H1` | `200 OK`; `currentStepOrder = 2`, `totalSteps = 2`, `currentAssigneeName = "BGD-001 \| Võ Hoàng Huy"`. | Cao |
| **TC-PB11-03** | `GET /api/contracts` trả `null` các trường bước duyệt cho HĐ `Draft`, `Approved`, `Active`, `Rejected` | Tồn tại HĐ ở các trạng thái không đang duyệt | Gọi `GET /api/contracts` | `200 OK`; `currentStepOrder`, `totalSteps`, `currentStepName`, `currentAssigneeName` đều bằng `null`. | Trung bình |
| **TC-PB11-04** | `GET /api/approvals/progress` cho hồ sơ `Draft` chưa từng gửi duyệt | HĐ ở `Draft`, 0 `WorkflowInstance` | `GET /api/approvals/progress?documentTypeCode=CONTRACT&documentId={id}` | `200 OK`; `hasWorkflow = false`, `totalRounds = 0`, `activeRound = null`, `completedSteps = []`, `currentStep = null`, `remainingSteps = []`, `rounds = []`. | Trung bình |
| **TC-PB11-05** | `GET /api/approvals/progress` phân tách đúng `completedSteps`, `currentStep`, `remainingSteps` | Quy trình 3 bước; Bước 1 đã duyệt, Bước 2 đang chờ xử lý, Bước 3 `Pending` | Gọi `GET /api/approvals/progress?documentTypeCode=CONTRACT&documentId={id}` | `200 OK`; `completedSteps` gồm Bước 1 (kèm `actedByName`, `actedAt`, `comment`), `currentStep` là Bước 2 (`InProgress`), `remainingSteps` gồm Bước 3 (`Pending`). | Cao |
| **TC-PB11-06** | `GET /api/approvals/progress` lưu đủ lịch sử nhiều vòng duyệt (`rounds[]`) | HĐ bị `RequestRevision` ở Vòng 1, sau đó sửa và gửi duyệt lại ở Vòng 2 | Gọi `GET /api/approvals/progress?documentTypeCode=CONTRACT&documentId={id}` | `200 OK`; `totalRounds = 2`, `activeRound.roundNumber = 2`, `rounds` chứa đủ Vòng 2 và Vòng 1 (có nhận xét yêu cầu sửa ở Vòng 1). | Cao |
| **TC-PB11-07** | Mọi vai trò đăng nhập đều gọi được `GET /api/approvals/progress` với cờ `canCurrentUserAct` chính xác | Đăng nhập lần lượt `Sales`, `Legal`, `Management` (assignee vs non-assignee) | Gọi `GET /api/approvals/progress` | Tất cả trả `200 OK`; duy nhất đúng `AssigneeUserId` ở `currentStep` nhận `canCurrentUserAct = true`. | Cao |
| **TC-PB11-08** | Giao diện `/contracts` & `/contracts/:id` hiển thị đúng ở `1366×768` không tràn ngang | Mở trình duyệt kích thước `1366×768` | Kiểm tra cột `Trạng thái` trên `/contracts` và `<ApprovalProgressTimeline />` trên `/contracts/:id` | Cột `Trạng thái` hiển thị sub-line *"Chờ: ..."* gọn dưới badge, bảng giữ nguyên 8 cột (`scrollWidth <= clientWidth`), timeline phân màu đúng 3 nhóm bước. | Cao |

---

## 3. Kịch bản Kiểm thử `PB-12` — Vòng đời Hợp đồng Tự động (`CTR-05`) & Bảo vệ Xóa (`CTR-06`)

| Mã TC | Tên kịch bản | Tiền điều kiện | Bước thực hiện / Dữ liệu đầu vào | Kết quả mong đợi | Mức độ |
| :---: | :--- | :--- | :--- | :--- | :---: |
| **TC-PB12-01** | `Approved → Active` đúng ngày hiệu lực (`effectiveFrom <= todayVN <= effectiveTo`) | HĐ `Approved`, `effectiveFrom = 2026-12-17`, `effectiveTo = 2027-12-17` | Chạy `ContractLifecycleService.RunAsync` với `todayVN = 2026-12-17` | `activatedCount = 1`, `expiredCount = 0`; HĐ chuyển `Active`, ghi `AuditLog` (`AUTO_ACTIVATE`), sinh 1 Outbox `contract.activated`. | Cao |
| **TC-PB12-02** | Không kích hoạt sớm HĐ `Approved` có `effectiveFrom > todayVN` | HĐ `Approved`, `effectiveFrom = 2026-12-18` | Chạy `RunAsync` với `todayVN = 2026-12-17` | `activatedCount = 0`; HĐ giữ nguyên `Approved`, không phát sinh `AuditLog` hay Outbox. | Cao |
| **TC-PB12-03** | `Active → Expired` khi quá `effectiveTo` (`effectiveTo < todayVN`) | HĐ `Active`, `effectiveTo = 2026-12-16` | Chạy `RunAsync` với `todayVN = 2026-12-17` | `expiredCount = 1`; HĐ chuyển `Expired`, ghi `AuditLog` (`AUTO_EXPIRE`), sinh 1 Outbox `contract.expired`. | Cao |
| **TC-PB12-04** | Giữ nguyên `Active` vào đúng ngày cuối cùng `effectiveTo == todayVN` | HĐ `Active`, `effectiveTo = 2026-12-17` | Chạy `RunAsync` với `todayVN = 2026-12-17` | `expiredCount = 0`; HĐ vẫn ở trạng thái `Active`. | Cao |
| **TC-PB12-05** | `Approved → Expired` khi hợp đồng duyệt muộn đã quá `effectiveTo` | HĐ `Approved`, `effectiveFrom = 2026-11-01`, `effectiveTo = 2026-12-10` | Chạy `RunAsync` với `todayVN = 2026-12-17` | `expiredCount = 1`; HĐ chuyển thẳng `Expired`, ghi `AuditLog` (`AUTO_EXPIRE`), sinh Outbox `contract.expired`. | Cao |
| **TC-PB12-06** | Đánh giá đúng lịch Việt Nam `UTC+7` trong khung `00:00–06:59` giờ VN (`CTR-05`) | Thời điểm UTC là `2026-12-16T17:30:00Z` (= `2026-12-17 00:30` VN); HĐ `Approved` có `effectiveFrom = 2026-12-17` | Kiểm thử Unit & Integration với `FakeDateTimeProvider` trả `2026-12-16T17:30:00Z` | `TodayVietnam = 2026-12-17` → HĐ được kích hoạt sang `Active` đúng ngày Việt Nam (không bị trễ sang 07:00 sáng). | Cao |
| **TC-PB12-07** | Tính idempotent khi chạy tác vụ vòng đời 2 lần liên tiếp trong cùng ngày | Đã chạy lần 1 kích hoạt HĐ H1 và hết hạn HĐ H2 | Gọi `RunAsync` lần 2 với cùng `todayVN` | `activatedCount = 0`, `expiredCount = 0`; không tạo thêm `AuditLog` hay `OutboxEvent` trùng lặp. | Cao |
| **TC-PB12-08** | Kiểm chứng tác nhân `AuditLog` tường minh khi chạy nền (`SYSTEM \| Tác vụ tự động`) vs Admin chạy thủ công | Chạy nền không có `HttpContext` & gọi API bằng JWT `Admin` | Kiểm tra bảng `audit_logs` sau 2 trường hợp | Chạy nền ghi `actor_id = NULL`, `actor_name = "SYSTEM \| Tác vụ tự động"`, `actor_role = "System"` (tuyệt đối không fallback về `NV-KD-001`); chạy thủ công ghi đúng `Admin`. | Cao |
| **TC-PB12-09** | RBAC cho `POST /api/admin/jobs/contract-lifecycle/run` | Đăng nhập `Sales`, `Legal`, `Management` và `Admin` | Gọi `POST /api/admin/jobs/contract-lifecycle/run` | `Admin` nhận `200 OK` kèm kết quả thống kê; 5 vai trò còn lại nhận `403 Forbidden`. | Cao |
| **TC-PB12-10** | `DELETE /api/contracts/{id}` xóa thành công hợp đồng `Draft` chưa từng trình duyệt (`CTR-06`) | Đăng nhập `Sales` hoặc `Admin`; HĐ ở `Draft`, 0 `WorkflowInstance`, có 1 tệp đính kèm | Gọi `DELETE /api/contracts/{id}` | `204 No Content`; bản ghi hợp đồng và tệp đính kèm bị xóa; tồn tại `AuditLog` (`action = "DELETE"`, lưu snapshot `oldValuesJson`). | Cao |
| **TC-PB12-11** | `DELETE /api/contracts/{id}` chặn cứng hợp đồng `Active` và mọi trạng thái khác (`CTR-06`) | Lần lượt tạo HĐ ở `Active`, `Approved`, `Submitted`, `UnderReview`, `RevisionRequested`, `Rejected`, `Expired` và `Draft` từng có `WorkflowInstance` | Gọi `DELETE /api/contracts/{id}` | Tất cả trả **`422 Unprocessable Entity`** (`errorCode = "CONTRACT_DELETE_FORBIDDEN"`); dữ liệu hợp đồng giữ nguyên. | Cao |
| **TC-PB12-12** | RBAC cho `DELETE /api/contracts/{id}` | Đăng nhập `Operations`, `Accounting`, `Legal`, `Management` | Gọi `DELETE /api/contracts/{draftId}` | Tất cả trả `403 Forbidden`. | Trung bình |
| **TC-PB12-13** | **Chống tái sử dụng mã hợp đồng sau khi xóa bản nháp (`document_code_sequences`)** | Tạo HĐ `Draft` nhận mã mới nhất `HD-2026-0XX`, sau đó gọi `DELETE /api/contracts/{id}` | Gọi `POST /api/contracts` tạo hợp đồng mới tiếp theo | Hợp đồng mới nhận mã **`HD-2026-(0XX+1)`** (không tái sử dụng mã `0XX` đã xóa); giữ nguyên tính đơn nhất `EntityCode` trong `audit_logs`. | Cao |

---

## 4. Kịch bản Kiểm thử `PB-14` — Outbox Pattern, Locking & Fault-Injection (`APR-07`)

| Mã TC | Tên kịch bản | Tiền điều kiện | Bước thực hiện / Dữ liệu đầu vào | Kết quả mong đợi | Mức độ |
| :---: | :--- | :--- | :--- | :--- | :---: |
| **TC-PB14-01** | Schema & Constraints bảng `outbox_events` và `notifications` trên PostgreSQL thật | Migration `AddSprint04OutboxAndNotifications` đã chạy | Kiểm tra cột, CHECK `status`/`severity`/`retry_count >= 0`/`max_retries >= 1`, unique index `ux_outbox_events_idempotency_key`, partial index `ix_outbox_events_status_next_attempt`, `ux_notifications_dedup_key` | Đầy đủ ràng buộc, chèn sai `status`/`severity` hoặc trùng `idempotency_key`/`dedup_key` bị PostgreSQL từ chối (`23514` / `23505`); `MigrateAsync("0")` rollback sạch và migrate lại thành công. | Cao |
| **TC-PB14-02** | Ghi `outbox_events` nguyên tử trong cùng transaction khi gửi duyệt / duyệt / từ chối / yêu cầu sửa | Worker nền tắt (`Testing`) | Thực hiện `Submit`, `Approve` Bước 1, `Approve` Bước 2 | Ngay sau mỗi API `200`/`201`, bảng `outbox_events` có ngay bản ghi tương ứng ở trạng thái `Pending` với `payload_json` hợp lệ. | Cao |
| **TC-PB14-03** | `OutboxProcessor` xử lý thành công lô sự kiện `Pending` | Có sự kiện `Pending` với `next_attempt_at <= NOW()` | Gọi `IOutboxProcessor.ProcessPendingBatchAsync()` | Sự kiện chuyển `Processed`, có `processed_at`, `locked_until = null`, `last_error = null`; sinh thông báo tương ứng trong `notifications`. | Cao |
| **TC-PB14-04** | **Fault-Injection `APR-07` — Kênh thông báo lỗi không làm hỏng giao dịch `Approved`** | Thay `INotificationDeliveryChannel` bằng mock ném `InvalidOperationException("Notification channel down")` | Thực hiện phê duyệt bước cuối `POST /api/approvals/.../approve`, sau đó gọi `ProcessPendingBatchAsync()` | API duyệt vẫn trả **`200 OK`**, `Contract.Status == "Approved"` nguyên vẹn trong DB; `OutboxEvent` tăng `retry_count = 1`, `status = "Pending"`, `last_error` lưu lỗi và `next_attempt_at > NOW()` (exponential backoff). | Cao |
| **TC-PB14-05** | **Fault-Injection `APR-07` — Chạm `max_retries` chuyển `Failed` (dead-letter) và phục hồi khi Admin bấm Retry** | Tiếp nối `TC-PB14-04`, chạy đủ `max_retries` lần khi kênh còn lỗi → `status == "Failed"` | Khôi phục mock kênh thông báo hoạt động lại; Admin gọi `POST /api/admin/outbox-events/{id}/retry` rồi `POST /api/admin/outbox-events/process-now` | Sau retry, sự kiện về `Pending` (`retryCount = 0`), ghi `AuditLog` (`RETRY_OUTBOX`); sau `process-now`, sự kiện chuyển **`Processed`** và sinh đúng **1** thông báo cho người trình duyệt. | Cao |
| **TC-PB14-06** | Tính toán độ trễ Retry Exponential Backoff chính xác | Unit Test `OutboxProcessor` (`base = 5s`, `max = 300s`) | Kiểm tra `retryCount = 1, 2, 3, 4, 10` | Delay lần lượt là `5s`, `10s`, `20s`, `40s` và bị chặn trần tại `300s`. | Trung bình |
| **TC-PB14-07** | Khóa `FOR UPDATE SKIP LOCKED` ngăn 2 worker song song xử lý trùng 1 sự kiện | 2 luồng `Task.WhenAll` cùng gọi `ProcessPendingBatchAsync()` với 1 sự kiện `Pending` | Chạy đồng thời trên PostgreSQL thật | Duy nhất 1 luồng claim & xử lý sự kiện; không lỗi deadlock/500; bảng `notifications` chỉ có đúng 1 bản ghi. | Cao |
| **TC-PB14-08** | Thu hồi sự kiện bị treo (`Processing` quá hạn `locked_until`) | Bản ghi `status = 'Processing'` với `locked_until = NOW() - 1 phút` | Gọi `ProcessPendingBatchAsync()` | Worker claim lại được sự kiện bị treo và xử lý sang `Processed`. | Trung bình |
| **TC-PB14-09** | `GET /api/admin/outbox-events` hỗ trợ lọc `status`, `eventType`, phân trang và thống kê `summary` | Có các sự kiện ở nhiều trạng thái | Admin gọi `GET /api/admin/outbox-events?status=Failed&page=1&pageSize=10` | `200 OK`; trả đúng danh sách lọc kèm `summary` (`pendingCount`, `processingCount`, `processedCount`, `failedCount`). | Cao |
| **TC-PB14-10** | Chặn retry sự kiện đã `Processed` hoặc đang `Processing` | Có sự kiện `status = "Processed"` | Admin gọi `POST /api/admin/outbox-events/{id}/retry` | **`422 Unprocessable Entity`** (`errorCode = "OUTBOX_EVENT_RETRY_FORBIDDEN"`). | Cao |
| **TC-PB14-11** | Retry sự kiện không tồn tại trả `404` | `id = Guid.NewGuid()` | Admin gọi `POST /api/admin/outbox-events/{id}/retry` | **`404 Not Found`** (`errorCode = "OUTBOX_EVENT_NOT_FOUND"`). | Trung bình |
| **TC-PB14-12** | RBAC khóa cứng `/api/admin/outbox-events/**` cho riêng `Admin` | Đăng nhập 5 vai trò ngoài `Admin` | Gọi `GET /api/admin/outbox-events`, `POST /{id}/retry`, `POST /process-now` | Toàn bộ trả `403 Forbidden`. | Cao |

---

## 5. Kịch bản Kiểm thử `PB-13` — Dịch vụ Thông báo Bất đồng bộ (7 Sự kiện & Dedup)

| Mã TC | Tên kịch bản | Tiền điều kiện | Bước thực hiện / Dữ liệu đầu vào | Kết quả mong đợi | Mức độ |
| :---: | :--- | :--- | :--- | :--- | :---: |
| **TC-PB13-01** | Sự kiện `workflow.submitted` gửi thông báo `Warning` cho đúng Assignee Bước 1 | Sales gửi duyệt HĐ, Bước 1 giao Pháp chế (`dung.pham`) | Chạy `ProcessPendingBatchAsync()` | `dung.pham` nhận đúng 1 thông báo (`severity = Warning`, `actionUrl = /contracts/{id}`); các user khác không nhận. | Cao |
| **TC-PB13-02** | Sự kiện `workflow.step_approved` gửi đồng thời Assignee Bước kế (`Warning`) & Người trình duyệt (`Info`) | Pháp chế duyệt Bước 1, Bước 2 giao `huy.vo` (`Management`) | Chạy `ProcessPendingBatchAsync()` | `huy.vo` nhận thông báo `Warning` (*đến lượt duyệt Bước 2*); `an.nguyen` (Sales) nhận thông báo `Info` (*đã duyệt Bước 1*). | Cao |
| **TC-PB13-03** | Sự kiện `workflow.approved` gửi thông báo `Success` cho Người trình duyệt | Ban Giám đốc duyệt Bước cuối | Chạy `ProcessPendingBatchAsync()` | Người trình duyệt nhận thông báo `Success` (*đã phê duyệt hoàn tất*). | Cao |
| **TC-PB13-04** | Sự kiện `workflow.rejected` gửi thông báo `Danger` kèm lý do từ chối | Pháp chế từ chối kèm lý do *"Điều khoản phạt chưa hợp lệ"* | Chạy `ProcessPendingBatchAsync()` | Người trình duyệt nhận thông báo `Danger` có chứa nội dung lý do từ chối. | Cao |
| **TC-PB13-05** | Sự kiện `workflow.revision_requested` gửi thông báo `Warning` kèm nội dung yêu cầu sửa | Pháp chế yêu cầu chỉnh sửa kèm lý do cụ thể | Chạy `ProcessPendingBatchAsync()` | Người trình duyệt nhận thông báo `Warning` có chứa nội dung yêu cầu chỉnh sửa. | Cao |
| **TC-PB13-06** | Sự kiện `contract.activated` gửi thông báo `Success` cho người trình duyệt gần nhất | HĐ đã duyệt được `ContractLifecycleService` chuyển `Active` | Chạy `ProcessPendingBatchAsync()` | `SubmittedByUserId` của `WorkflowInstance` đã duyệt gần nhất nhận thông báo `Success`. | Cao |
| **TC-PB13-07** | Sự kiện `contract.expired` fallback đúng sang người tạo hợp đồng (`Contract.CreatedBy`) khi không có `WorkflowInstance` | HĐ `Active` tạo seed/không có workflow instance bị quá hạn `effectiveTo` | Chạy `ContractLifecycleService` + `ProcessPendingBatchAsync()` | Hệ thống tách mã NV trước ` \| ` trong `Contract.CreatedBy`, tra đúng `users.employee_code` và tạo thông báo `Warning` không lỗi null. | Cao |
| **TC-PB13-08** | **Chống sinh thông báo trùng khi Retry nhờ `UNIQUE(dedup_key)`** | Sự kiện `outboxEventId` đã tạo 1 thông báo với `dedup_key = "{outboxEventId}:{userId}"` | Gọi lại `NotificationOutboxEventHandler.HandleAsync` lần 2 với cùng `OutboxEvent` | Không ném lỗi crash; số dòng trong `notifications` cho cặp `(outboxEventId, userId)` vẫn là **1**. | Cao |
| **TC-PB13-09** | Sự kiện `workflow.step_approved` không gửi trùng thông báo `Info` nếu người duyệt bước trung gian chính là người trình duyệt | `SubmittedByUserId == ActedByUserId` | Chạy handler cho `workflow.step_approved` | Chỉ tạo thông báo cho Assignee bước kế tiếp, không tự gửi thông báo thừa cho người vừa bấm nút. | Trung bình |

---

## 6. Kịch bản Kiểm thử `PB-27` — Chuông & Danh sách Thông báo Cá nhân (Chống IDOR)

| Mã TC | Tên kịch bản | Tiền điều kiện | Bước thực hiện / Dữ liệu đầu vào | Kết quả mong đợi | Mức độ |
| :---: | :--- | :--- | :--- | :--- | :---: |
| **TC-PB27-01** | `GET /api/notifications` chỉ trả thông báo của chính người đang đăng nhập | User A có 3 thông báo, User B có 2 thông báo | User A gọi `GET /api/notifications` | `200 OK`; `totalItems = 3`, mọi mục đều thuộc User A, sắp xếp `createdAt DESC`, `unreadCount = 3`. | Cao |
| **TC-PB27-02** | Lọc thông báo chưa đọc (`unreadOnly=true`) và phân trang | User A có 2 chưa đọc, 1 đã đọc | Gọi `GET /api/notifications?unreadOnly=true&page=1&pageSize=10` | `200 OK`; chỉ trả 2 mục `isRead = false`, `unreadCount = 2`. | Cao |
| **TC-PB27-03** | `GET /api/notifications/unread-count` trả đúng số lượng chưa đọc | User A có 2 thông báo chưa đọc | Gọi `GET /api/notifications/unread-count` | `200 OK`; `{ "unreadCount": 2 }`. | Trung bình |
| **TC-PB27-04** | `PATCH /api/notifications/{id}/read` đánh dấu đã đọc và idempotent | User A sở hữu thông báo N1 chưa đọc | Gọi `PATCH /api/notifications/{N1}/read` 2 lần liên tiếp | Cả 2 lần trả `200 OK`; `isRead = true`, `readAt` giữ nguyên mốc lần đọc đầu; `unreadCount` giảm đi 1. | Cao |
| **TC-PB27-05** | **Chống IDOR: User A không thể đánh dấu đã đọc thông báo của User B** | Thông báo N2 thuộc về User B | User A gọi `PATCH /api/notifications/{N2}/read` | Trả **`404 Not Found`** (`errorCode = "NOTIFICATION_NOT_FOUND"`); thông báo N2 của User B vẫn giữ nguyên `isRead = false`. | Cao |
| **TC-PB27-06** | `PATCH /api/notifications/read-all` chỉ đánh dấu đã đọc cho đúng người gọi | User A có 3 chưa đọc; User B có 2 chưa đọc | User A gọi `PATCH /api/notifications/read-all` | `200 OK` `{ "markedCount": 3, "unreadCount": 0 }`; kiểm tra User B vẫn còn nguyên `unreadCount = 2`. | Cao |
| **TC-PB27-07** | Chặn truy cập ẩn danh (`401`) vào toàn bộ `/api/notifications/**` | Không đính kèm JWT | Gọi các endpoint `/api/notifications/**` | Toàn bộ trả `401 Unauthorized` chuẩn RFC 7807. | Trung bình |
| **TC-PB27-08** | Luồng E2E trình duyệt `1366×768`: Chuông Header + Dropdown + `/notifications` + Điều hướng | Sales trình duyệt → Pháp chế & BGD duyệt hoàn tất | Kiểm tra `NotificationBell` ở mỗi vai trò, bấm mở `/contracts/:id`, bấm *Đánh dấu tất cả đã đọc* | Header giữ thẳng 1 dòng, badge đếm chính xác, bấm mục giảm ngay badge và mở đúng hợp đồng, tải lại trang giữ nguyên trạng thái đã đọc. | Cao |

---

## 7. Kịch bản Kiểm thử Gia cố Bảo mật & Hồi quy Sprint 01–03

| Mã TC | Tên kịch bản | Tiền điều kiện | Bước thực hiện / Dữ liệu đầu vào | Kết quả mong đợi | Mức độ |
| :---: | :--- | :--- | :--- | :--- | :---: |
| **TC-SEC-01** | Thu hồi JWT tức thì khi Admin đổi `Role` hoặc đặt lại mật khẩu của tài khoản | User U đang giữ JWT hợp lệ; Admin đổi `Role` hoặc reset password cho U | User U tiếp tục gọi API bằng JWT cũ | Bị từ chối ngay lập tức với **`401 Unauthorized`** (không còn hiệu lực suốt 60 phút). | Cao |
| **TC-SEC-02** | Chặn Admin tự hạ vai trò chính mình hoặc hạ vai trò Admin hoạt động cuối cùng | Đăng nhập `Admin` | `PUT /api/users/{selfAdminId}` với `role = "Sales"` | **`422 Unprocessable Entity`** (`errorCode = "ADMIN_ROLE_CHANGE_FORBIDDEN"`). | Cao |
| **TC-SEC-03** | Chặn tải tệp giả mạo chữ ký (magic bytes) & kiểm soát `CTR-01` tệp trên HĐ bị khóa | Tệp `.pdf` chứa nội dung text/HTML giả; HĐ ở `Submitted`/`Active`/`Rejected` | Upload tệp giả lên HĐ `Draft`; upload/xóa tệp trên HĐ `Submitted`/`Active` | Tệp giả bị chặn `422 INVALID_ATTACHMENT`; upload/xóa tệp trên HĐ bị khóa bị chặn `422 CONTRACT_EDIT_FORBIDDEN`. | Cao |
| **TC-SEC-04** | Chống IDOR tệp đính kèm chéo hợp đồng | Hợp đồng H1 có tệp A1; tồn tại hợp đồng H2 | Gọi `GET` và `DELETE /api/contracts/{H2}/attachments/{A1}` | Trả **`404 Not Found`**; tệp A1 của H1 không bị lộ hay xóa. | Cao |
| **TC-SEC-05** | Thống nhất `PUT /api/contracts/{id}` lên HĐ `Rejected` trả `CONTRACT_REJECTED_IMMUTABLE` | HĐ ở trạng thái `Rejected` | Gọi `PUT /api/contracts/{id}` | Trả **`422 Unprocessable Entity`** (`errorCode = "CONTRACT_REJECTED_IMMUTABLE"`). | Cao |
| **TC-SEC-06** | Chặn `PUT /api/workflow-definitions/{id}` sửa đè quy trình đang `Active` hoặc đã có `WorkflowInstance` | Quy trình v1 đang `isActive = true` hoặc đã có instance | Admin gọi `PUT /api/workflow-definitions/{v1Id}` | Trả **`422 Unprocessable Entity`** (`errorCode = "WORKFLOW_DEFINITION_IMMUTABLE"`). | Cao |
| **TC-SEC-07** | Lọc `GET /api/audit-logs` theo `fromDate`/`toDate` ngày VN và exact-match `EntityType`/`Action` | Có log trong ngày hiện tại VN với `action = "AUTO_ACTIVATE"` | Gọi `GET /api/audit-logs?fromDate=2026-12-17&toDate=2026-12-17&action=AUTO_ACTIVATE` | Trả đầy đủ log trong ngày `17/12/2026` VN và không nhầm ký tự `_` là wildcard. | Cao |
| **TC-SEC-08** | Bổ sung đủ 6 Integration Test deterministic còn thiếu của Sprint 03 (`AUD-08`) | Môi trường PostgreSQL Integration Tests | Chạy 6 test: `defaultAssignee` `Locked` (`TC-PB08-12`), Submit KH `Inactive` (`TC-PB09-04`), Submit thiếu workflow `Active` (`TC-PB09-10`), `instanceId` không tồn tại (`TC-PB10-20`), duyệt bước trên phiên đã kết thúc (`TC-PB10-09`), từ chối Bước 2 tuần tự (`TC-PB10-13`) | Toàn bộ 6 ca PASS 100% deterministic không phụ thuộc thứ tự chạy. | Cao |
