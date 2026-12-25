# Báo cáo Kết quả Kiểm thử Hệ thống & Nghiệm thu End-to-End (Test Execution Report)
## Hạng mục: Sprint 04 — `PB-11`, `PB-12`, `PB-13`, `PB-14`, `PB-27` (Tiến độ dùng chung, Vòng đời Hợp đồng tự động, Outbox Pattern, Thông báo bất đồng bộ & Gia cố Bảo mật)

| Thuộc tính | Nội dung chi tiết |
| :--- | :--- |
| **Phạm vi Product Backlog** | `PB-11` (Tiến độ phê duyệt dùng chung — 3 SP), `PB-12` (Vòng đời hợp đồng `Approved → Active → Expired` & Bảo vệ xóa `CTR-05/06` — 3 SP), `PB-13` (Dịch vụ thông báo bất đồng bộ — 8 SP), `PB-14` (Outbox Pattern & Retry `APR-07` — 8 SP), `PB-27` (Chuông & Hộp thông báo cá nhân — 3 SP) — **25 SP** + Gia cố bảo mật & hồi quy Sprint 01–03 |
| **Thuộc Sprint** | `Sprint 04` (Milestone `#4`) |
| **Mã công việc (Task)** | `TASK-71` — Kiểm thử End-to-End (E2E) toàn luồng Sprint 04 ở `1366×768` và lập Báo cáo Kiểm thử |
| **Liên kết GitHub Issues** | Issues `#104..#108` (`PB-11..14`, `PB-27`), `#116` (`TASK-63`), `#123` (`TASK-70`), `#124` (`TASK-71`) |
| **Người thực hiện** | Đặng Hữu Phú (`PhuHuuDang`) — Đảm bảo Chất lượng & Kiểm thử (QA/QC) |
| **Tài liệu đối chiếu** | `docs/specs/sprint-04-spec.md`, `docs/design/sprint-04/UI-UX-Design-Spec-Sprint04.md`, `docs/testing/test-cases-sprint-04.md` |
| **Kết luận nghiệm thu QA** | **ĐẠT (PASSED — 244/244 Automated Tests & 58/58 Test Cases PASS, 0px tràn ngang tại `1366×768`)** |

---

## 1. Mục tiêu & Phạm vi Kiểm thử Sprint 04

Báo cáo tổng hợp đầy đủ kết quả kiểm thử tự động đa tầng (Unit, API RFC 7807, PostgreSQL Schema, Integration, Fault-Injection `APR-07`, Concurrency `SKIP LOCKED`, Anti-IDOR) và kiểm thử End-to-End (E2E) trực tiếp trên trình duyệt tại độ phân giải laptop chuẩn `1366×768` (Zoom `100%`) cho Sprint 04, đồng thời xác nhận 0 lỗi hồi quy trên toàn bộ nền tảng Sprint 01–03 (`PB-01..PB-10`):

1. **Kiểm thử Đơn vị & Quy tắc Miền (`UnitTests` & `frontend/tests`)**:
   - Kiểm chứng đầy đủ hằng số `OutboxEventStatuses`, `OutboxEventTypes` (7 loại sự kiện), `NotificationSeverities`, `AuditActionConstants` (`DELETE`, `AUTO_ACTIVATE`, `AUTO_EXPIRE`, `RETRY_OUTBOX`, `SystemActors`), cùng 8 bài kiểm thử Frontend (`sprint04Helpers.test.cjs`: múi giờ Việt Nam `UTC+7`, đếm ngược ngày hiệu lực, tách tiền tố mã NV, `resolveDocumentActionUrl`, vai trò `System`, giới hạn badge `99+`, nhãn tiếng Việt 100% cho hàng đợi sự kiện và bộ dịch bảng so sánh nhật ký `parseAuditDiffRows`).
2. **Kiểm thử Chuẩn hóa Mã lỗi RFC 7807 (`Api.Tests`)**:
   - Xác minh 11 mã lỗi bổ sung/gia cố trong Sprint 04: `401 TOKEN_REVOKED`, `400 INVALID_ATTACHMENT` (trường `files`), `404 DOCUMENT_NOT_FOUND`, `404 NOTIFICATION_NOT_FOUND`, `404 OUTBOX_EVENT_NOT_FOUND`, `422 CONTRACT_DELETE_FORBIDDEN`, `422 OUTBOX_EVENT_RETRY_FORBIDDEN`, `422 LAST_ADMIN_LOCK_FORBIDDEN`, `422 ADMIN_ROLE_CHANGE_FORBIDDEN`, `422 WORKFLOW_DEFINITION_IMMUTABLE`, `422 WORKFLOW_NOT_REQUIRED`.
3. **Kiểm thử Lược đồ, Ràng buộc PostgreSQL & Dịch vụ Cốt lõi (`Infrastructure.Tests`)**:
   - Xác minh chuyển đổi mốc ngày Việt Nam (`UTC+7`, đặc biệt khung `00:00–06:59` giờ VN), hàm tính Exponential Backoff (`5s → 10s → 20s → 40s`, chặn trần `300s`), hàm tách mã nhân viên `ExtractEmployeeCode`, và `NotificationOutboxEventHandler.BuildDraftsAsync` trên đủ 7 loại sự kiện.
   - Xác minh trực tiếp ràng buộc PostgreSQL của `outbox_events` (`ux_outbox_events_idempotency_key`, `ck_outbox_events_status`, partial index `ix_outbox_events_status_next_attempt`), `notifications` (`ux_notifications_dedup_key`, `ck_notifications_severity`), `document_code_sequences` và độ rộng cột `ActorDisplay` (`varchar(200)`).
4. **Kiểm thử Tích hợp, Fault-Injection `APR-07`, Chống IDOR & Bảo mật (`IntegrationTests`)**:
   - Thực thi trên PostgreSQL 17 thật: tiến độ phê duyệt dùng chung & enrich danh sách hợp đồng (`PB-11`), vòng đời 3 nhánh + lịch `UTC+7` + idempotent + xóa bản nháp & chống tái sử dụng mã hợp đồng (`PB-12`), **Fault-Injection `APR-07`** (kênh thông báo lỗi vẫn giữ nguyên `Contract = Approved` → tăng retry backoff → `Failed` → Admin bấm retry → phục hồi `Processed`), khóa song song `FOR UPDATE SKIP LOCKED`, thu hồi lease quá hạn, chống trùng `dedup_key` (`PB-13/14`), chống IDOR thông báo cá nhân (`PB-27`), và toàn bộ 8 nhóm gia cố bảo mật + 6 ca hồi quy deterministic Sprint 03 (`TC-SEC-01..08`).
5. **Kiểm thử End-to-End (E2E) Trình duyệt `1366×768` (`TASK-71`)**:
   - Chạy trực tiếp toàn bộ 5 kịch bản liên phòng ban (`an.nguyen`, `dung.pham`, `huy.vo`, `admin`) trên PostgreSQL 17 sạch, đo thực tế `scrollWidth / clientWidth` của mọi bảng dữ liệu, kiểm tra Việt hóa 100%, rà soát lỗi console/mạng và tái kiểm chứng 100% sau khi khắc phục các điểm tinh chỉnh UI nhỏ.

---

## 2. Môi trường Kiểm thử & Bộ Tài khoản Kiểm chứng

### 2.1. Thông số Môi trường

| Thành phần | Phiên bản / Cấu hình | Ghi chú |
| :--- | :--- | :--- |
| **Hệ điều hành** | Windows 11 64-bit (Local) & Ubuntu Latest (GitHub Actions CI) | Pipeline `.github/workflows/ci.yml` nâng cấp đồng bộ `postgres:17-alpine`, `--no-build`, xuất báo cáo `.trx` tách theo từng project |
| **Backend Runtime** | .NET SDK `10.0.x` (ASP.NET Core Web API, EF Core `10.0.14`, Npgsql) | Build Release: `0 Warning(s), 0 Error(s)` |
| **Cơ sở dữ liệu** | PostgreSQL `17-alpine` (Docker / Testcontainers & CI Service Container) | Áp dụng đầy đủ 4 Migration (`InitialContractSchema` → `AddSprint04OutboxAndNotifications`) |
| **Frontend Runtime** | Node.js `22.x`, React `18.3`, TypeScript `5.6`, Vite `6`, Tailwind CSS `v4` | Kiểm thử thực tế ở viewport cố định `1366×768` (Zoom `100%`) |
| **Công cụ Kiểm thử** | `xUnit 2.9.3`, `WebApplicationFactory<Program>`, `Testcontainers.PostgreSql`, `node --test`, Trình duyệt Chromium E2E | Tự động hóa toàn phần trong `tests/backend/*` và `frontend/tests/*` |

### 2.2. Tài khoản tham gia Kiểm chứng E2E Sprint 04

| Vai trò (`Role`) | Tài khoản (`username`) | Mã NV | Họ tên | Vai trò trong chuỗi E2E Sprint 04 |
| :--- | :--- | :---: | :--- | :--- |
| `Sales` | `an.nguyen` | `NV-KD-001` | Nguyễn Văn An | Tạo nháp `HD-2026-001` (đính kèm PDF), tạo & xóa nháp `HD-2026-002` (`CTR-06`), gửi duyệt 2 vòng, kiểm tra chuông & `/notifications` |
| `Legal` | `dung.pham` | `NV-PC-001` | Phạm Minh Dũng | Nhận thông báo chuông Vòng 1, điều hướng thẳng vào hồ sơ, gửi Yêu cầu chỉnh sửa (`APR-03`), phê duyệt Bước 1 Vòng 2 |
| `Management` | `huy.vo` | `BGD-001` | Võ Hoàng Huy | Nhận thông báo chuông đến lượt Bước 2, phê duyệt hoàn tất hợp đồng (`Approved`) |
| `Admin` | `admin` | `QT-001` | Quản trị hệ thống | Kiểm tra `/admin/outbox` (xử lý hàng đợi & chạy cập nhật hiệu lực hợp đồng `Approved → Active`), `/audit-logs` (bảng so sánh tiếng Việt), `/admin/users` |

---

## 3. Tổng hợp Kết quả Kiểm thử Tự động (Automated Test Suites Summary)

So với **202 bài kiểm thử tự động** ở cuối Sprint 03, Sprint 04 bổ sung **42 bài kiểm thử mới** (`+34 Backend`, `+8 Frontend`), nâng tổng số lên **244 bài kiểm thử tự động** với tỷ lệ **100% PASS** (`0 Failed, 0 Skipped, 0 Warning`):

| STT | Bộ kiểm thử (Test Suite) | Tệp kiểm thử mới bổ sung ở Sprint 04 | Số lượng Test | Thay đổi so với Sprint 03 | Kết quả | Trọng tâm kiểm chứng |
| :-: | :--- | :--- | :-: | :-: | :-: | :--- |
| 1 | `AbcBusinessManagement.UnitTests` | `Sprint04DomainConstantsTests.cs` (`+2`) | **72** | `+2` | **72 / 72 Pass** | Hằng số `OutboxEventStatuses`, 7 `OutboxEventTypes`, `NotificationSeverities`, `AuditActionConstants` Sprint 04 |
| 2 | `AbcBusinessManagement.Api.Tests` | `Sprint04ErrorHandlingTests.cs` (`+11`) | **42** | `+11` | **42 / 42 Pass** | Ánh xạ RFC 7807 cho 11 mã lỗi mới/gia cố (`TOKEN_REVOKED`, `CONTRACT_DELETE_FORBIDDEN`, `NOTIFICATION_NOT_FOUND`, `OUTBOX_EVENT_*`, `LAST_ADMIN_LOCK_FORBIDDEN`...) |
| 3 | `AbcBusinessManagement.Infrastructure.Tests` | `Sprint04CoreAndSchemaTests.cs` (`+14`) | **37** | `+14` | **37 / 37 Pass** | `SystemDateTimeProvider` (`UTC+7`), Exponential Backoff, `ExtractEmployeeCode`, 7 sự kiện `BuildDraftsAsync`, ràng buộc `outbox_events`/`notifications`/`document_code_sequences` & `varchar(200)` |
| 4 | `AbcBusinessManagement.IntegrationTests` | `Sprint04OutboxNotificationsLifecycleTests.cs` (`+7` kịch bản tích hợp lớn) + `ApiDatabaseFixture.cs` (dọn temp upload) | **75** | `+7` | **75 / 75 Pass** | `PB-11`, `PB-12` (`CTR-05/06` + sequence non-reuse), **Fault-Injection `APR-07`**, `SKIP LOCKED` đồng thời, `dedup_key`, Anti-IDOR `PB-27`, `TC-SEC-01..08` |
| 5 | `frontend/tests/*.test.cjs` + Build | `sprint04Helpers.test.cjs` (`+8`) + `tsc -b && vite build` | **18** + Build | `+8` | **18 / 18 Pass** | Ngày/giờ VN `UTC+7`, `daysUntilVietnamDate`, `stripEmployeeCodePrefix`, `resolveDocumentActionUrl`, vai trò `System`, badge `99+`, nhãn Outbox & `parseAuditDiffRows` |
| **Tổng** | **Toàn bộ Test Suites (Sprint 01 – 04)** | **5 Test Projects / Suites** | **244** | **`+42`** | **244 / 244 (100% Pass)** | **0 hồi quy, 0 cảnh báo biên dịch, CI xanh 100%** |

---

## 4. Kết quả Thực thi Chi tiết 58 Kịch bản Kiểm thử Sprint 04 (`TC-PB11-01` .. `TC-SEC-08`)

### 4.1. Phân hệ `PB-11` — Tiến độ Phê duyệt Dùng chung & Người giữ Hồ sơ (8/8 PASS)

| Mã TC | Tên kịch bản kiểm thử | Phương thức kiểm chứng | Kết quả thực tế ghi nhận | Trạng thái |
| :---: | :--- | :--- | :--- | :---: |
| **TC-PB11-01** | `GET /api/contracts` trả thông tin người giữ hồ sơ cho HĐ `Submitted` | `Pb11_ApprovalProgressAndContractHolderEnrichment` + E2E `/contracts` | `200 OK`; `currentStepOrder = 1`, `totalSteps = 2`, `currentAssigneeName` chứa `Phạm Minh Dũng`. | **PASS** |
| **TC-PB11-02** | `GET /api/contracts` cập nhật người giữ hồ sơ khi chuyển sang Bước 2 | `Pb11_ApprovalProgressAndContractHolderEnrichment` | `200 OK`; cập nhật đúng `currentStepOrder = 2`, `currentAssigneeName` chứa `Võ Hoàng Huy`. | **PASS** |
| **TC-PB11-03** | `GET /api/contracts` trả `null` các trường bước duyệt cho HĐ không đang duyệt | `Pb11_ApprovalProgressAndContractHolderEnrichment` | `Draft`, `Approved`, `Active`, `Rejected` đều có `currentStepOrder = null`, `currentAssigneeName = null`. | **PASS** |
| **TC-PB11-04** | `GET /api/approvals/progress` cho hồ sơ `Draft` chưa gửi duyệt | `Pb11_ApprovalProgressAndContractHolderEnrichment` + E2E `/contracts/:id` | `200 OK`; `hasWorkflow = false`, `totalRounds = 0`, `activeRound = null`; UI hiện đúng trạng thái bản nháp. | **PASS** |
| **TC-PB11-05** | `GET /api/approvals/progress` phân tách `completedSteps`, `currentStep`, `remainingSteps` | `Pb11_ApprovalProgressAndContractHolderEnrichment` + E2E | Phân tách đúng 3 nhóm bước kèm `instanceVersion` phục vụ Optimistic Concurrency. | **PASS** |
| **TC-PB11-06** | `GET /api/approvals/progress` lưu đủ lịch sử nhiều vòng duyệt (`rounds[]`) | `Pb11_ApprovalProgressAndContractHolderEnrichment` + E2E (`HD-2026-001`) | `totalRounds = 2`; UI hiển thị thanh chuyển `Vòng 2 — Đang xử lý` và `Vòng 1 — Yêu cầu chỉnh sửa`. | **PASS** |
| **TC-PB11-07** | Mọi vai trò gọi được `/progress` với cờ `canCurrentUserAct` chính xác | `Pb11_ApprovalProgressAndContractHolderEnrichment` | Chỉ đúng `AssigneeUserId` tại `currentStep` nhận `canCurrentUserAct = true`; `Sales` nhận `false`. | **PASS** |
| **TC-PB11-08** | Giao diện `/contracts` & `/contracts/:id` hiển thị chuẩn `1366×768` | E2E trình duyệt `1366×768` | Bảng `/contracts` giữ đúng 8 cột, `scrollWidth / clientWidth = 1076.67 / 1076.67px` (`0.00px` tràn ngang); sub-line *"Chờ: Phạm Minh Dũng (1/2)"* gọn dưới badge. | **PASS** |

### 4.2. Phân hệ `PB-12` — Vòng đời Hợp đồng Tự động (`CTR-05`) & Bảo vệ Xóa (`CTR-06`) (13/13 PASS)

| Mã TC | Tên kịch bản kiểm thử | Phương thức kiểm chứng | Kết quả thực tế ghi nhận | Trạng thái |
| :---: | :--- | :--- | :--- | :---: |
| **TC-PB12-01** | `Approved → Active` đúng ngày hiệu lực (`effectiveFrom <= todayVN <= effectiveTo`) | `Pb12_ContractLifecycleBranches...` + E2E `/admin/outbox` | Chuyển `Active`, ghi `AuditLog` (`AUTO_ACTIVATE`), sinh 1 Outbox `contract.activated`. | **PASS** |
| **TC-PB12-02** | Không kích hoạt sớm HĐ `Approved` có `effectiveFrom > todayVN` | `Pb12_ContractLifecycleBranches...` | Giữ nguyên `Approved`, không sinh `AuditLog` hay Outbox thừa. | **PASS** |
| **TC-PB12-03** | `Active → Expired` khi quá `effectiveTo` (`effectiveTo < todayVN`) | `Pb12_ContractLifecycleBranches...` | Chuyển `Expired`, ghi `AuditLog` (`AUTO_EXPIRE`), sinh Outbox `contract.expired`. | **PASS** |
| **TC-PB12-04** | Giữ nguyên `Active` vào đúng ngày cuối `effectiveTo == todayVN` | `Pb12_ContractLifecycleBranches...` | Giữ nguyên `Active`, không chuyển hết hạn sớm. | **PASS** |
| **TC-PB12-05** | `Approved → Expired` khi hợp đồng duyệt muộn đã quá `effectiveTo` | `Pb12_ContractLifecycleBranches...` | Chuyển thẳng `Expired`, ghi `AuditLog` (`AUTO_EXPIRE`), sinh Outbox `contract.expired`. | **PASS** |
| **TC-PB12-06** | Đánh giá đúng lịch Việt Nam `UTC+7` trong khung `00:00–06:59` VN (`CTR-05`) | `SystemDateTimeProvider_ConvertsUtc...` + `FixedDateTimeProvider(17:30Z)` | Mốc `2026-12-16T17:30:00Z` tính đúng `TodayVietnam = 2026-12-17` và kích hoạt hợp đồng đúng ngày VN. | **PASS** |
| **TC-PB12-07** | Tính idempotent khi chạy tác vụ vòng đời 2 lần liên tiếp cùng ngày | `Pb12_ContractLifecycleBranches...` | Lần chạy 2 trả `activatedCount = 0`, `expiredCount = 0`, không sinh log/outbox trùng. | **PASS** |
| **TC-PB12-08** | Kiểm chứng tác nhân `AuditLog` chạy nền (`SYSTEM`) vs Admin thủ công | `Pb12_ContractLifecycleBranches...` + E2E `/audit-logs` | Chạy nền ghi `actorId = NULL`, `actorName = "SYSTEM \| Tác vụ tự động"`, `actorRole = "System"`; chạy thủ công ghi đúng `Admin`. | **PASS** |
| **TC-PB12-09** | RBAC cho `POST /api/admin/jobs/contract-lifecycle/run` | `Pb12_ContractLifecycleBranches...` | `Admin` nhận `200 OK`; vai trò ngoài `Admin` nhận `403 Forbidden`. | **PASS** |
| **TC-PB12-10** | `DELETE /api/contracts/{id}` xóa thành công bản nháp chưa trình duyệt (`CTR-06`) | `Pb12_Ctr06_DeleteContract...` + E2E (`HD-2026-002`) | `204 No Content`, xóa tệp đính kèm, ghi `AuditLog` (`DELETE`), UI chuyển `/contracts` kèm thông báo xanh. | **PASS** |
| **TC-PB12-11** | `DELETE /api/contracts/{id}` chặn cứng HĐ `Active` & mọi trạng thái khác | `Pb12_Ctr06_DeleteContract...` | `Submitted`, `RevisionRequested` (đã có workflow), `Active` đều bị chặn **`422 CONTRACT_DELETE_FORBIDDEN`**. | **PASS** |
| **TC-PB12-12** | RBAC cho `DELETE /api/contracts/{id}` | `Pb12_Ctr06_DeleteContract...` | Vai trò ngoài `Sales`/`Admin` (`Legal`) nhận `403 Forbidden`. | **PASS** |
| **TC-PB12-13** | Chống tái sử dụng mã hợp đồng sau khi xóa nháp (`document_code_sequences`) | `Pb12_Ctr06_DeleteContract...` | Hợp đồng tạo kế tiếp mang số thứ tự lớn hơn mã vừa xóa, bảo toàn tính duy nhất lịch sử kiểm toán. | **PASS** |

### 4.3. Phân hệ `PB-14` — Outbox Pattern, `SKIP LOCKED` & Fault-Injection `APR-07` (12/12 PASS)

| Mã TC | Tên kịch bản kiểm thử | Phương thức kiểm chứng | Kết quả thực tế ghi nhận | Trạng thái |
| :---: | :--- | :--- | :--- | :---: |
| **TC-PB14-01** | Schema & ràng buộc bảng `outbox_events`, `notifications` trên PostgreSQL thật | `OutboxNotificationsAndSequenceTables_EnforcePostgresConstraints...` | Đủ ràng buộc `23505`/`23514` (`ux_outbox_events_idempotency_key`, `ck_outbox_events_status`, `ux_notifications_dedup_key`, `ck_notifications_severity`, partial index). | **PASS** |
| **TC-PB14-02** | Ghi `outbox_events` nguyên tử trong cùng transaction phê duyệt | `Pb13AndPb14_FaultInjectionApr07...` | Ngay sau `Submit`/`Approve`, bảng `outbox_events` có bản ghi `Pending` cùng giao dịch DB. | **PASS** |
| **TC-PB14-03** | `OutboxProcessor` xử lý thành công lô sự kiện `Pending` | `Pb13AndPb14_FaultInjectionApr07...` + E2E `/admin/outbox` | Sự kiện chuyển `Processed`, gán `processedAt`, xóa `lockedUntil` & `lastError`. | **PASS** |
| **TC-PB14-04** | **Fault-Injection `APR-07`** — Kênh thông báo lỗi không làm hỏng `Approved` | `Pb13AndPb14_FaultInjectionApr07...` (`FailingDeliveryChannel`) | `Contract.Status` giữ nguyên **`Approved`**; Outbox tăng `retryCount = 1`, `status = Pending`, lưu `lastError` và đẩy `nextAttemptAt > createdAt`. | **PASS** |
| **TC-PB14-05** | **Fault-Injection `APR-07`** — Chạm `max_retries` → `Failed` → Admin Retry phục hồi | `Pb13AndPb14_FaultInjectionApr07...` | Lần lỗi thứ 2 chuyển `Failed`; Admin gọi `/retry` về `Pending` (`retryCount = 0`) + `AuditLog` (`RETRY_OUTBOX`); `/process-now` chuyển `Processed` và sinh đúng **1** thông báo `Success`. | **PASS** |
| **TC-PB14-06** | Tính toán Exponential Backoff chính xác (`5s..300s`) | `OutboxProcessor_ComputeRetryDelaySeconds...` | `retryCount = 1, 2, 3, 4, 10` trả chính xác `5, 10, 20, 40, 300` giây. | **PASS** |
| **TC-PB14-07** | Khóa `FOR UPDATE SKIP LOCKED` ngăn 2 worker xử lý song song trùng sự kiện | `Pb13AndPb14_FaultInjectionApr07...` (`Task.WhenAll` 2 scope độc lập) | 0 lỗi deadlock/500, bảng `notifications` chỉ tạo đúng **1** bản ghi cho sự kiện chạy song song. | **PASS** |
| **TC-PB14-08** | Thu hồi sự kiện bị treo (`Processing` quá hạn `locked_until`) | `Pb13AndPb14_FaultInjectionApr07...` | Worker thu hồi được sự kiện quá hạn lease và hoàn tất `Processed` (kèm chốt chặn 0-handler ném lỗi thay vì âm thầm `Processed`). | **PASS** |
| **TC-PB14-09** | `GET /api/admin/outbox-events` lọc `status`, `eventType`, phân trang & `summary` | `Pb13AndPb14_FaultInjectionApr07...` + E2E `/admin/outbox` | Trả đúng danh sách lọc kèm đủ 4 chỉ số `summary`; giao diện Việt hóa 100%, `0.00px` tràn ngang. | **PASS** |
| **TC-PB14-10** | Chặn retry sự kiện đã `Processed` | `Pb13AndPb14_FaultInjectionApr07...` | Trả **`422 OUTBOX_EVENT_RETRY_FORBIDDEN`**. | **PASS** |
| **TC-PB14-11** | Retry sự kiện không tồn tại trả `404` | `Pb13AndPb14_FaultInjectionApr07...` | Trả **`404 OUTBOX_EVENT_NOT_FOUND`**. | **PASS** |
| **TC-PB14-12** | RBAC khóa cứng `/api/admin/outbox-events/**` cho riêng `Admin` | `Pb13AndPb14_FaultInjectionApr07...` | Non-Admin (`Sales`, `Legal`) nhận `403 Forbidden`. | **PASS** |

### 4.4. Phân hệ `PB-13` — Dịch vụ Thông báo Bất đồng bộ (9/9 PASS)

| Mã TC | Tên kịch bản kiểm thử | Phương thức kiểm chứng | Kết quả thực tế ghi nhận | Trạng thái |
| :---: | :--- | :--- | :--- | :---: |
| **TC-PB13-01** | `workflow.submitted` gửi thông báo `Warning` cho Assignee Bước 1 | `NotificationOutboxEventHandler_BuildDraftsAsync` + E2E (`dung.pham`) | `dung.pham` nhận đúng 1 thông báo `Warning`, `actionUrl = /contracts/{id}`. | **PASS** |
| **TC-PB13-02** | `workflow.step_approved` gửi đồng thời Assignee kế (`Warning`) & Người trình (`Info`) | `NotificationOutboxEventHandler_BuildDraftsAsync` + E2E (`huy.vo` & `an.nguyen`) | Tạo đúng 2 thông báo đúng vai trò và sắc thái màu. | **PASS** |
| **TC-PB13-03** | `workflow.approved` gửi thông báo `Success` cho Người trình duyệt | `NotificationOutboxEventHandler_BuildDraftsAsync` + E2E (`an.nguyen`) | `an.nguyen` nhận thông báo tích xanh `Success`. | **PASS** |
| **TC-PB13-04** | `workflow.rejected` gửi thông báo `Danger` kèm lý do từ chối | `NotificationOutboxEventHandler_BuildDraftsAsync` | Thông báo `Danger` chứa đúng nguyên văn lý do từ chối. | **PASS** |
| **TC-PB13-05** | `workflow.revision_requested` gửi thông báo `Warning` kèm nội dung yêu cầu sửa | `NotificationOutboxEventHandler_BuildDraftsAsync` + E2E (`an.nguyen`) | Thông báo `Warning` chứa đầy đủ nội dung yêu cầu chỉnh sửa. | **PASS** |
| **TC-PB13-06** | `contract.activated` gửi thông báo `Success` cho người trình duyệt gần nhất | `NotificationOutboxEventHandler_BuildDraftsAsync` + E2E | Sinh thông báo `Success` kích hoạt hiệu lực chính xác. | **PASS** |
| **TC-PB13-07** | `contract.expired` fallback sang `Contract.CreatedBy` khi chưa có workflow instance | `NotificationOutboxEventHandler_BuildDraftsAsync` + `Pb12_ContractLifecycleBranches` | Tách mã NV trước `\|` và gửi thông báo `Warning` chính xác tới `SalesUserId`. | **PASS** |
| **TC-PB13-08** | Chống sinh thông báo trùng khi Retry nhờ `UNIQUE(dedup_key)` | `Pb13AndPb14_FaultInjectionApr07...` | Gọi lại `HandleAsync` lần 2 trên cùng sự kiện không crash; tổng số thông báo giữ nguyên **1**. | **PASS** |
| **TC-PB13-09** | Không gửi trùng thông báo `Info` khi `SubmittedByUserId == ActedByUserId` | `NotificationOutboxEventHandler_BuildDraftsAsync` | Chỉ sinh duy nhất 1 thông báo cho Assignee bước kế tiếp. | **PASS** |

### 4.5. Phân hệ `PB-27` — Chuông & Hộp Thông báo Cá nhân Chống IDOR (8/8 PASS)

| Mã TC | Tên kịch bản kiểm thử | Phương thức kiểm chứng | Kết quả thực tế ghi nhận | Trạng thái |
| :---: | :--- | :--- | :--- | :---: |
| **TC-PB27-01** | `GET /api/notifications` chỉ trả thông báo của chính người đăng nhập | `Pb27_PersonalNotificationsApi...` | Chỉ trả thông báo của `SalesUserId`, không lộ thông báo của `LegalUserId`. | **PASS** |
| **TC-PB27-02** | Lọc `unreadOnly=true` và phân trang | `Pb27_PersonalNotificationsApi...` + E2E `/notifications` | Lọc chuẩn mục chưa đọc, cập nhật đồng bộ `unreadCount`. | **PASS** |
| **TC-PB27-03** | `GET /api/notifications/unread-count` trả đúng số lượng chưa đọc | `Pb27_PersonalNotificationsApi...` + E2E Header/Sidebar | Trả chính xác số lượng chưa đọc và đồng bộ 2 badge Header/Sidebar. | **PASS** |
| **TC-PB27-04** | `PATCH /api/notifications/{id}/read` đánh dấu đã đọc & idempotent | `Pb27_PersonalNotificationsApi...` | 2 lần gọi liên tiếp đều `200 OK`, giữ nguyên `isRead = true` và mốc `readAt`. | **PASS** |
| **TC-PB27-05** | **Chống IDOR**: User A không thể đánh dấu đã đọc thông báo của User B | `Pb27_PersonalNotificationsApi...` | Trả **`404 NOTIFICATION_NOT_FOUND`**; thông báo của Legal giữ nguyên chưa đọc. | **PASS** |
| **TC-PB27-06** | `PATCH /api/notifications/read-all` chỉ tác động lên người gọi | `Pb27_PersonalNotificationsApi...` | `Sales` về `0`, `Legal` giữ nguyên `unreadCount` không đổi. | **PASS** |
| **TC-PB27-07** | Chặn truy cập ẩn danh (`401`) vào toàn bộ `/api/notifications/**` | `Pb27_PersonalNotificationsApi...` | Cả 4 endpoint trả `401 Unauthorized`. | **PASS** |
| **TC-PB27-08** | E2E trình duyệt `1366×768`: Chuông Header + Dropdown + `/notifications` + Điều hướng | E2E trình duyệt (`an.nguyen`, `dung.pham`, `huy.vo`) | Header thẳng 1 dòng (`56px`), bấm thông báo tự giảm badge về `0` và mở thẳng `/contracts/:id`, phân biệt rõ 3 sắc thái màu. | **PASS** |

### 4.6. Gia cố Bảo mật & Hồi quy Sprint 01–03 (`TC-SEC-01` .. `TC-SEC-08`) (8/8 PASS)

| Mã TC | Tên kịch bản kiểm thử | Phương thức kiểm chứng | Kết quả thực tế ghi nhận | Trạng thái |
| :---: | :--- | :--- | :--- | :---: |
| **TC-SEC-01** | Thu hồi JWT tức thì khi Admin đổi `Role` hoặc đặt lại mật khẩu | `SecurityHardening_JwtRevocation...` | JWT cũ lập tức bị từ chối **`401 Unauthorized`** ngay sau khi Admin đổi vai trò hoặc reset mật khẩu. | **PASS** |
| **TC-SEC-02** | Chặn Admin tự hạ vai trò chính mình & bảo vệ Admin hoạt động cuối cùng | `SecurityHardening_JwtRevocation...` + `Sprint04ErrorHandlingTests` | Trả **`422 ADMIN_ROLE_CHANGE_FORBIDDEN`** (và `422 LAST_ADMIN_LOCK_FORBIDDEN` cho thao tác khóa). | **PASS** |
| **TC-SEC-03** | Chặn magic bytes giả & kiểm soát `CTR-01` tệp trên HĐ bị khóa | `SecurityHardening_JwtRevocation...` | Tệp `.pdf` giả HTML trả **`400 INVALID_ATTACHMENT`** (khớp `GlobalExceptionHandler.cs` & `ErrorHandlingTests.cs`); tên tệp chứa `\` được làm sạch an toàn; upload/xóa tệp trên HĐ `Submitted` bị chặn **`422 CONTRACT_EDIT_FORBIDDEN`**. | **PASS** |
| **TC-SEC-04** | Chống IDOR tệp đính kèm chéo hợp đồng | `SecurityHardening_JwtRevocation...` | `GET /download` và `DELETE` chéo hợp đồng đều trả **`404 Not Found`**. | **PASS** |
| **TC-SEC-05** | `PUT /api/contracts/{id}` lên HĐ `Rejected` trả `CONTRACT_REJECTED_IMMUTABLE` | `SecurityHardening_JwtRevocation...` | Trả **`422 CONTRACT_REJECTED_IMMUTABLE`**. | **PASS** |
| **TC-SEC-06** | Chặn `PUT /api/workflow-definitions/{id}` sửa đè quy trình Active/đã dùng | `SecurityHardening_JwtRevocation...` | Trả **`422 WORKFLOW_DEFINITION_IMMUTABLE`**. | **PASS** |
| **TC-SEC-07** | Lọc `GET /api/audit-logs` theo ngày VN & exact-match `action`/`entityType` | `SecurityHardening_JwtRevocation...` | Lọc đúng bản ghi trong ngày VN hiện tại và exact-match `UPLOAD_ATTACHMENT` (không coi `_` là wildcard). | **PASS** |
| **TC-SEC-08** | 6 ca Integration Test deterministic bổ sung từ Sprint 03 (`AUD-08`) | `Sprint03DeterministicEdgeCases_AllSixAud08Cases...` | Toàn bộ 6 ca (`TC-PB08-12`, `TC-PB09-04`, `TC-PB09-10`, `TC-PB10-20`, `TC-PB10-09`, `TC-PB10-13`) đều **PASS** 100% deterministic. | **PASS** |

---

## 5. Nhật ký Thực thi E2E Trực tiếp trên Trình duyệt (`1366×768`, PostgreSQL 17 Thật)

### 5.1. Chuỗi Luồng Nghiệp vụ E2E Đã Thực thi

| Chặng E2E | Tài khoản | Thao tác thực tế trên giao diện | Kết quả xác minh |
| :---: | :--- | :--- | :--- |
| **1** | `an.nguyen` (`NV-KD-001`) | Kiểm tra `/login`, `/` (4 KPI), `/customers` (Modal chi tiết & Thêm KH); tạo **`HD-2026-001`** (150.000.000 ₫, đính kèm `ho-so-e2e-s04.pdf`); tạo & xóa bản nháp **`HD-2026-002`** (`CTR-06`); gửi duyệt `HD-2026-001` cho `dung.pham` & `huy.vo`. | `HD-2026-002` xóa sạch kèm thông báo xanh; `HD-2026-001` hiển thị chuẩn `150.000.000 ₫` (hết lỗi lặp `VND`), bảng `/contracts` hiển thị sub-line *"Chờ: Phạm Minh Dũng (1/2)"*, cột tóm tắt `/contracts/new` (`lg:top-20`) không bị Header đè. |
| **2** | `dung.pham` (`NV-PC-001`) | Kiểm tra badge chuông Header & Sidebar (`= 1`), bấm thông báo mở thẳng `HD-2026-001`; mở `/approvals`, kiểm tra chặn lý do `< 5` ký tự (`APR-03`), gửi Yêu cầu chỉnh sửa Vòng 1. | Bấm thông báo tự giảm badge về `0` và mở đúng hồ sơ; gửi trả chỉnh sửa Vòng 1 thành công. |
| **3** | `an.nguyen` (`NV-KD-001`) | Nhận thông báo cảnh báo màu vàng/cam trên chuông; kiểm tra `/notifications` (2 tab `Tất cả` / `Chưa đọc`, `Đánh dấu tất cả đã đọc`); kiểm tra lịch sử Vòng 1 trên `<ApprovalProgressTimeline />` và trình duyệt lại Vòng 2. | Đồng bộ badge Header/Sidebar về `0`; `<ApprovalProgressTimeline />` ghi rõ nhận xét yêu cầu sửa Vòng 1; trình lại Vòng 2 thành công. |
| **4** | `dung.pham` → `huy.vo` → `an.nguyen` | `dung.pham` duyệt Bước 1 Vòng 2 (`Vòng 2` + `Vòng 1`); `huy.vo` bấm thông báo chuông mở hồ sơ và duyệt Bước 2 (`Approved`); `an.nguyen` kiểm tra chuông 3 sắc thái màu (Xanh lá / Xanh dương / Vàng cam). | Hợp đồng chuyển `Đã phê duyệt`; chuông `an.nguyen` nhận đủ thông báo `Success` hoàn tất phê duyệt. |
| **5** | `admin` (`QT-001`) | Kiểm tra `/admin/outbox` (bấm *Xử lý hàng đợi ngay* & *Chạy cập nhật hiệu lực hợp đồng* kích hoạt `HD-2026-001` → `Đang hiệu lực`); kiểm tra `/audit-logs` (17 bản ghi, mở Modal bảng so sánh tiếng Việt + nút JSON mở rộng); kiểm tra `/admin/users` & Modal Thêm người dùng. | `/admin/outbox` Việt hóa 100%; `/audit-logs` hiển thị badge xanh `Thành công` cho `Đăng nhập` và bảng so sánh tiếng Việt trực quan; Modal Người dùng & Khách hàng có chân cố định không bị cắt ở chiều cao `768px`. |

### 5.2. Bảng Đo Bố cục Đáp ứng `1366×768` (Sau Tinh chỉnh Hồi quy)

| Màn hình | Số cột bảng | `table.scrollWidth / clientWidth` | Độ tràn ngang | Chiều cao Header / `th` | Lỗi Console / HTTP | Kết quả |
| :--- | :-: | :-: | :-: | :-: | :-: | :---: |
| `/contracts` | 8 cột | `1076.67 / 1076.67 px` | **`0.00 px`** | `56 px` / `36.3 px` (1 dòng) | `0 / 0` | **PASS** |
| `/customers` | 6 cột | `1076.67 / 1076.67 px` | **`0.00 px`** | `56 px` / `36.3 px` (1 dòng) | `0 / 0` | **PASS** |
| `/approvals` | 6 cột | `1076.67 / 1076.67 px` | **`0.00 px`** | `56 px` / `36.0 px` (1 dòng) | `0 / 0` | **PASS** |
| `/admin/outbox` | 6 cột | `1076.67 / 1076.67 px` | **`0.00 px`** | `56 px` / `36.3 px` (1 dòng) | `0 / 0` | **PASS** |
| `/audit-logs` | 7 cột | `1061.33 / 1061.33 px` | **`0.00 px`** | `56 px` / `36.3 px` (1 dòng) | `0 / 0` | **PASS** |
| `/admin/users` | 7 cột | `1076.67 / 1076.67 px` | **`0.00 px`** | `56 px` / `36.3 px` (1 dòng) | `0 / 0` | **PASS** |

---

## 6. Theo dõi Khuyết tật (Defect Log) & Kết luận Cổng Chất lượng (Release Gate)

Trong lượt chạy E2E đầu tiên trên trình duyệt `1366×768`, QA phát hiện 6 điểm tinh chỉnh giao diện/trải nghiệm (0 lỗi nghiêm trọng/cao về nghiệp vụ hay bảo mật) và đã phối hợp Frontend khắc phục triệt để, tái kiểm chứng đạt 100%:

| Mã lỗi | Mức độ | Mô tả ghi nhận tại lượt E2E 1 | Biện pháp khắc phục & Kết quả tái kiểm chứng | Trạng thái |
| :---: | :-: | :--- | :--- | :---: |
| `DEF-S04-01` | Trung bình | Bảng `/customers` (`+59.33px`), `/audit-logs` (`+26.71px`) và `/contracts` (`+8.35px`) phát sinh tràn ngang nhẹ tại `1366×768`. | Thu gọn khoảng đệm ngang, gọn cụm nút thao tác `/customers` và đổi tiêu đề cột 4 thành *Người liên hệ*. Tái đo cả 3 bảng đều đạt **`0.00px` tràn ngang**. | **Đã đóng (Verified)** |
| `DEF-S04-02` | Nhỏ | Bảng so sánh tiếng Việt trong Modal `/audit-logs` còn sót khóa kỹ thuật `isManualTrigger`. | Bổ sung ánh xạ `isManualTrigger → "Kích hoạt thủ công"` trong `types/auditLog.ts`. Tái kiểm chứng hiển thị chuẩn tiếng Việt 100%. | **Đã đóng (Verified)** |
| `DEF-S04-03` | Nhỏ | Trên `/audit-logs`, dòng lịch sử `Tạo mới` của bản nháp đã bị xóa cứng (`HD-2026-002`) vẫn hiển thị liên kết tới trang chi tiết không còn tồn tại. | Nhận diện các hợp đồng đã có bản ghi `DELETE` để tắt liên kết điều hướng trên các dòng lịch sử liên quan. | **Đã đóng (Verified)** |
| `DEF-S04-04` | Nhỏ | Khi điều hướng từ `/customers` sang `/contracts/new?customerId=...`, thẻ tóm tắt đã nhận khách hàng nhưng ô `<select>` chưa tự cập nhật nhãn hiển thị do tải bất đồng bộ. | Đồng bộ `setValue('customerId', ...)` sau khi danh sách khách hàng tải xong. Tái kiểm chứng ô `<select>` hiển thị ngay `KH-ABC-001`. | **Đã đóng (Verified)** |
| `DEF-S04-05` | Thấp | Trên `/admin/outbox`, sự kiện mới ở trạng thái `Đang chờ xử lý` (`0/5` lượt thử) hiển thị nút *Thử gửi lại*. | Chỉ hiển thị nút *Thử gửi lại* khi trạng thái là `Gửi thất bại` hoặc đã từng lỗi (`retryCount > 0`); sự kiện mới hiển thị nhãn *Chờ xử lý*. | **Đã đóng (Verified)** |
| `DEF-S04-06` | Thấp | Thẻ cột trái màn hình `/login` còn nhãn mã tiếng Anh `ABC-PORTAL`. | Chuyển sang nhãn tiếng Việt *Cổng nội bộ*. | **Đã đóng (Verified)** |

### Kết luận Nghiệm thu QA Sprint 04
- **Tỷ lệ kịch bản kiểm thử**: `58 / 58` kịch bản (`100% PASS`).
- **Tỷ lệ kiểm thử tự động**: `244 / 244` tests (`226 Backend + 18 Frontend`, `100% PASS`, `0 Warning, 0 Error`).
- **Khuyết tật còn mở (Critical / High / Medium / Low)**: **`0 / 0 / 0 / 0`**.
- **Trạng thái khuyến nghị**: **ĐẠT CHUẨN NGHIỆM THU — Sẵn sàng chốt Sprint 04 Review & Demo.**
