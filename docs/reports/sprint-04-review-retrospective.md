# Biên bản Họp Sprint Review & Sprint Retrospective — Sprint 04
## Dự án: Hệ thống Quản trị Kinh doanh — Công ty ABC Logistics (`ABC Business Management`)

| Thuộc tính | Nội dung chi tiết |
| :--- | :--- |
| **Giai đoạn nghiệm thu** | **Sprint 04** (`PB-11`, `PB-12`, `PB-13`, `PB-14`, `PB-27` — Tổng **25 Story Points**) |
| **Mã công việc (Task)** | `TASK-73` — Chuẩn bị kịch bản Live Demo khép kín và lập Biên bản Sprint 04 Review & Retrospective |
| **Liên kết GitHub Issues** | Milestone `#4`, Parent Issues `#104..#108` (`PB-11..14`, `PB-27`), Issue `#126` (`TASK-73`) |
| **Người chủ trì & thư ký** | Nguyễn Khả Như (`KN12345N`) — Phân tích Nghiệp vụ (BA) & Quản lý Dự án (PM) |
| **Thành viên tham dự** | Trần Ngọc Long (`LONGTRAN2700`), Nguyễn Khả Như (`KN12345N`), Lê Quang Linh (`linh285`), Thạch Ý (`ThachY-23120411`), Đặng Hữu Phú (`PhuHuuDang`) |
| **Kết quả nghiệm thu** | **ĐỒNG Ý NGHIỆM THU 100% (`PB-11..14`, `PB-27` — 25/25 SP Đạt toàn bộ Acceptance Criteria & Definition of Done)** |

---

# PHẦN I — BIÊN BẢN HỌP SPRINT 04 REVIEW (NGHIỆM THU SẢN PHẨM)

## 1. Mục tiêu Buổi Sprint 04 Review

1. Trình diễn trực tiếp (Live Demo) luồng vận hành khép kín của **Tiến độ Phê duyệt Dùng chung (`PB-11`)**, **Vòng đời Hợp đồng Tự động `UTC+7` & Bảo vệ Xóa `CTR-05/06` (`PB-12`)**, **Transactional Outbox Pattern & Cô lập Lỗi `APR-07` (`PB-14`)**, **Thông báo Bất đồng bộ (`PB-13`)** và **Chuông/Hộp Thông báo Cá nhân Chống IDOR (`PB-27`)** trên hệ thống thực tế (`React + .NET 10 + PostgreSQL 17`) ở độ phân giải chuẩn `1366×768`.
2. Đối chiếu đầy đủ tiêu chí nghiệm thu của **5 User Stories (25 SP)**, **58 kịch bản kiểm thử (`TC-PB11-01..TC-SEC-08`)**, **244 bài kiểm thử tự động trên CI** (`0 Warning, 0 Error`), và chốt kế hoạch khởi chạy **Sprint 05 (`PB-16..PB-20` — Bảng giá & Sản lượng)**.

---

## 2. Kịch bản Trình diễn Trực tiếp Khép kín Sprint 04 (Live Demo Walkthrough)

| Bước Demo | Phân hệ / Màn hình Trình diễn | Người trình bày | Thao tác thực hiện & Kết quả quan sát thực tế |
| :---: | :--- | :--- | :--- |
| **Bước 1** | **Khởi tạo Hợp đồng, Bảo vệ Xóa `CTR-06` & Chống tái sử dụng mã (`PB-12`)** | Trần Ngọc Long & Thạch Ý | - Đăng nhập `an.nguyen / Sales@123` → Từ `/customers`, bấm **Tạo hợp đồng** cho `KH-ABC-001` (ô chọn khách hàng tự điền sẵn). <br>- Tạo **`HD-2026-001`** (`150.000.000 ₫`, đính kèm PDF hợp lệ) → kiểm tra đơn vị tiền tệ hiển thị chuẩn `150.000.000 ₫`, khối `<ApprovalProgressTimeline />` hiển thị trạng thái Bản nháp. <br>- Tạo thêm **`HD-2026-002`** (nháp) → bấm **Xóa bản nháp** và xác nhận → hệ thống xóa sạch, ghi `AuditLog` (`Xóa bản nháp`), đồng thời chứng minh hợp đồng tạo kế tiếp tăng lên `HD-2026-003` nhờ `document_code_sequences` (không tái sử dụng mã đã xóa). |
| **Bước 2** | **Gửi duyệt & Theo dõi Người giữ Hồ sơ trên Danh sách (`/contracts` — `PB-11`)** | Trần Ngọc Long | - Gửi duyệt **`HD-2026-001`** (Bước 1: `dung.pham`, Bước 2: `huy.vo`). <br>- Mở `/contracts` ở `1366×768`: bảng giữ đúng 8 cột với **`0.00px` tràn ngang**, cột *Trạng thái* hiển thị gọn badge `Đã gửi duyệt` kèm dòng phụ **`Chờ: Phạm Minh Dũng (1/2)`** (nạp qua 1 batch query), bấm tiêu đề cột để sắp xếp mượt mà. |
| **Bước 3** | **Chuông Thông báo Liên phòng ban & Luồng Đa vòng (`PB-13`, `PB-27`)** | Trần Ngọc Long & Thạch Ý | - Đăng nhập `dung.pham / Legal@123`: `<NotificationBell />` trên Header và mục `Thông báo` trên Sidebar đồng bộ badge `1`. Bấm thông báo *"Hồ sơ HD-2026-001 cần bạn phê duyệt"* → tự đánh dấu đã đọc (badge về `0`) và mở thẳng `/contracts/{id}`. <br>- Pháp chế gửi **Yêu cầu chỉnh sửa** Vòng 1 (kiểm chứng `APR-03` chặn lý do `< 5` ký tự) → `an.nguyen` nhận ngay thông báo cảnh báo màu vàng/cam trên chuông, mở `/notifications` kiểm chứng tab *Tất cả / Chưa đọc* & *Đánh dấu tất cả đã đọc*, sau đó gửi duyệt lại **Vòng 2**. <br>- `dung.pham` duyệt Bước 1 Vòng 2 → `<ApprovalProgressTimeline />` hiển thị thanh chuyển **`Vòng 2 — Đang xử lý`** và **`Vòng 1 — Yêu cầu chỉnh sửa`** đầy đủ lịch sử. |
| **Bước 4** | **Hoàn tất Phê duyệt, Thông báo Thành công & Chống IDOR (`PB-27`)** | Thạch Ý & Đặng Hữu Phú | - Đăng nhập `huy.vo / Director@123`: nhận thông báo *"đến lượt bạn phê duyệt"*, bấm mở hồ sơ và phê duyệt Bước 2 → `HD-2026-001` chuyển **`Đã phê duyệt`**. <br>- `an.nguyen` đăng nhập lại → dropdown chuông hiển thị đủ 3 sắc thái màu (tích xanh lá *Hoàn tất*, xanh dương *Bước 1*, cảnh báo vàng *Vòng 1*). <br>- Trình diễn kiểm thử Anti-IDOR trên API: tài khoản này gọi `PATCH /api/notifications/{idCuaNguoiKhac}/read` bị từ chối **`404 NOTIFICATION_NOT_FOUND`**. |
| **Bước 5** | **Giám sát Sự kiện `/admin/outbox` & Fault-Injection `APR-07` (`PB-14`)** | Lê Quang Linh & Đặng Hữu Phú | - Đăng nhập `admin / Admin@123` → Mở `/admin/outbox` (*Giám sát sự kiện & Tác vụ tự động*): giao diện **100% tiếng Việt** (`0` thuật ngữ kỹ thuật tiếng Anh thô), 4 thẻ thống kê, bảng 6 cột **`0.00px` tràn ngang**. <br>- Bấm **Xử lý hàng đợi ngay** để xử lý sự kiện chờ; trình diễn kịch bản **Fault-Injection `APR-07`** (kênh thông báo tạm lỗi vẫn giữ nguyên `Contract = Approved`, Outbox tự retry backoff → `Failed` → Admin bấm **Thử gửi lại** phục hồi `Đã hoàn tất` với đúng 1 thông báo nhờ `UNIQUE(dedup_key)`). |
| **Bước 6** | **Vòng đời Tự động `CTR-05` (`Approved → Active`), Bảo vệ Xóa `Active` & Nhật ký Tiếng Việt (`/audit-logs`)** | Lê Quang Linh & Trần Ngọc Long | - Trên `/admin/outbox`, bấm **Chạy cập nhật hiệu lực hợp đồng** → hệ thống đối soát theo ngày Việt Nam (`UTC+7`), tự động chuyển `HD-2026-001` từ `Đã phê duyệt` sang **`Đang hiệu lực`** (`Active`) và hiện banner kết quả rõ ràng. <br>- Chứng minh hợp đồng `Active` bị khóa xóa **`422 CONTRACT_DELETE_FORBIDDEN`** (`CTR-06`). <br>- Mở `/audit-logs` (`0.00px` tràn ngang): hành động `Đăng nhập` hiển thị badge `Thành công`, lọc theo khoảng ngày Việt Nam, bấm **Xem** mở Modal **bảng so sánh tiếng Việt** (*Trường thông tin \| Trước thay đổi \| Sau thay đổi* gồm nhãn *Kích hoạt thủ công*) kèm nút mở rộng *Xem dữ liệu kỹ thuật (JSON)*. |
| **Bước 7** | **Bằng chứng Cổng Chất lượng CI (`244 tests`, PostgreSQL 17)** | Đặng Hữu Phú | - Trình chiếu GitHub Actions CI xanh 100%: `dotnet build --configuration Release` đạt **`0 Warning(s), 0 Error(s)`**, **244 / 244 bài kiểm thử tự động** (`226 Backend + 18 Frontend`, gồm Fault-Injection `APR-07`, `SKIP LOCKED`, `CTR-05/06`, Anti-IDOR, `TC-SEC-01..08`) vượt qua toàn bộ trên `postgres:17-alpine`. |

---

## 3. Bảng Đối chiếu Nghiệm thu 5 User Stories (`PB-11..14`, `PB-27`) & DoD

### 3.1. Đối chiếu Nghiệm thu theo Product Backlog

| Mã PB | Story Points | Tiêu chí Chấp nhận Cốt lõi (Acceptance Criteria) | Bằng chứng Nghiệm thu (Code / API / Test) | Kết quả |
| :---: | :---: | :--- | :--- | :---: |
| **PB-11** | 3 SP | API dùng chung `GET /api/approvals/progress` (phân tách 3 nhóm bước + nhiều vòng + `instanceVersion`); `<ApprovalProgressTimeline />` tái sử dụng đa chứng từ; `GET /api/contracts` batch query hiện người giữ hồ sơ gọn trong 8 cột `0.00px` tràn ngang ở `1366×768`. | `ApprovalsController`, `WorkflowEngineService`, `ContractService`, `ApprovalProgressTimeline.tsx`, `ContractsListPage.tsx`, `TC-PB11-01..08` | **ĐẠT** |
| **PB-12** | 3 SP | Tác vụ vòng đời theo lịch Việt Nam `UTC+7` (`Approved → Active/Expired`, `Active → Expired`, idempotent, khóa `pg_try_advisory_xact_lock`, `AuditLog` `SYSTEM` vs `Admin`); `DELETE /api/contracts/{id}` chặn xóa `Active` (`422 CONTRACT_DELETE_FORBIDDEN`) & `document_code_sequences` chống tái sử dụng mã hợp đồng. | `ContractLifecycleService`, `SystemDateTimeProvider`, `DocumentCodeGenerator`, `AdminJobsController`, `ContractsController`, `TC-PB12-01..13` | **ĐẠT** |
| **PB-13** | 8 SP | `NotificationOutboxEventHandler` xử lý đủ 7 loại sự kiện phê duyệt & vòng đời hợp đồng, fallback tìm người tạo từ `Contract.CreatedBy`, `UNIQUE(dedup_key)` chống trùng khi retry, tách `INotificationDeliveryChannel` cô lập lỗi `APR-07`. | `NotificationOutboxEventHandler`, `InAppNotificationDeliveryChannel`, `Sprint04CoreAndSchemaTests`, `TC-PB13-01..09` | **ĐẠT** |
| **PB-14** | 8 SP | Bảng `outbox_events` ghi nguyên tử trong cùng transaction DB; `OutboxProcessor` khóa `FOR UPDATE SKIP LOCKED` + lease guard + 0-handler guard + Exponential Backoff (`5s..300s`) + Dead-Letter `Failed`; API & trang `/admin/outbox` Việt hóa 100% cho `Admin` xử lý ngay và thử gửi lại (`RETRY_OUTBOX`). | `OutboxService`, `OutboxProcessor`, `OutboxAdminController`, `OutboxAdminPage.tsx`, Fault-Injection `TC-PB14-01..12` | **ĐẠT** |
| **PB-27** | 3 SP | Chuông `<NotificationBell />` trên Header (badge `99+`, dropdown 5 mục gần nhất) đồng bộ với trang `/notifications` cho 6 vai trò; lọc chưa đọc, đánh dấu 1/tất cả đã đọc; chống IDOR tuyệt đối trả `404 NOTIFICATION_NOT_FOUND`. | `NotificationsController`, `NotificationService`, `NotificationBell.tsx`, `NotificationsPage.tsx`, `TC-PB27-01..08` | **ĐẠT** |

### 3.2. Kiểm tra Tiêu chuẩn Hoàn thành Chung (Definition of Done — DoD)
- [x] Đầy đủ tài liệu Đặc tả & API Contract `v1.1` (`TASK-57`, `TASK-72`), Use Case UML `UC-19..24` (`TASK-58`), UI/UX Design Spec (`TASK-62`), Class & Sequence Diagrams (`TASK-64`), 58 Test Cases (`TASK-63`) và Báo cáo E2E (`TASK-71`).
- [x] Toàn bộ mã nguồn Backend (`.NET 10`) và Frontend (`React 18.3 + TypeScript`) biên dịch sạch (`0 Warning(s), 0 Error(s)` — đã xử lý dứt điểm cảnh báo bảo mật NuGet `NU1903`).
- [x] Cơ sở dữ liệu PostgreSQL 17 áp dụng sạch đủ 4 Migrations (`outbox_events`, `notifications`, `document_code_sequences`, `varchar(200)` & 2 index mới trên `contracts`).
- [x] **244 / 244 bài kiểm thử tự động** (`226 Backend + 18 Frontend`, gồm Fault-Injection `APR-07`, `SKIP LOCKED`, `CTR-05/06`, Anti-IDOR và `TC-SEC-01..08`) và **58 / 58 kịch bản Sprint 04** đạt 100% trên GitHub Actions CI (`postgres:17-alpine`).
- [x] **0.00px tràn ngang** tại `1366×768` trên toàn bộ 6 màn hình bảng danh sách, `0` lỗi console/HTTP ngoài ý muốn.
- [x] Hoàn tất 18/18 Task Issues (`#109..#126`), đồng bộ `README.md`, `Sprint_Plan.xlsx` và Báo cáo Tổng kết Sprint 04.

### 3.3. Theo dõi Hạng mục Chờ Xác nhận với Giảng viên Hướng dẫn (`Mục 6 đề bài`)
- **Phạm vi AI Agent (`PB-15` → `PB-31` Sprint 08)**: Đã hoàn thiện hồ sơ kiến trúc `ABC Ops Copilot` (`docs/specs/ai-agent-scope-proposal.md`) ở trạng thái sẵn sàng xin xác nhận/góp ý điều chỉnh từ giảng viên trước khi bước vào Sprint 08.
- **Kho mã nguồn (GitHub vs GitLab)**: Duy trì làm việc chính trên GitHub (`zero-seven-team/abc-business-management`, giảng viên có quyền Read trực tiếp) và sẵn sàng đồng bộ mirror sang GitLab nếu giảng viên yêu cầu bổ sung khi nghiệm thu cuối kỳ.

---

# PHẦN II — BIÊN BẢN HỌP SPRINT 04 RETROSPECTIVE (CẢI TIẾN QUY TRÌNH)

## 1. Đánh giá Kết quả Thực thi Action Items từ Sprint 03

| Mã hành động | Nội dung đề ra cuối Sprint 03 | Kết quả thực hiện trong Sprint 04 | Trạng thái |
| :---: | :--- | :--- | :---: |
| **AI-S03-01** | Thiết kế rõ hợp đồng bảng `outbox_events` & `notifications` và tách `IOutboxProcessor` để test deterministic trên CI. | Đã chốt rõ ràng ở `TASK-57`, triển khai `IOutboxProcessor` (`FOR UPDATE SKIP LOCKED`) kèm `BackgroundWorkersOptions` tự tắt ở `Testing`, giúp chạy test trên CI nhanh, ổn định và không flaky. | **Hoàn thành 100%** |
| **AI-S03-02** | Cập nhật tiêu đề Swagger / `/api/health` trong `Program.cs` lên `"Sprint 04"` và khắc phục lỗi hiển thị kép `₫ VND` trên `ContractDetailPage.tsx`. | Đã cập nhật `"Sprint 04"` ngay từ Chặng 2 (`TASK-59`) và loại bỏ hoàn toàn hiển thị kép `₫ VND` ở Chặng 4 (`TASK-68`). | **Hoàn thành 100%** |
| **AI-S03-03** | Xây dựng bài kiểm thử tự động chứng minh nguyên tắc **`APR-07`** (Fault-Injection) cùng vòng đời `CTR-05/06`. | Đã triển khai `Pb13AndPb14_FaultInjectionApr07...` (dùng `FailingDeliveryChannel` chứng minh `Contract = Approved` nguyên vẹn, retry backoff, dead-letter `Failed` và phục hồi qua Admin Retry) cùng bộ test `Pb12_*` cho `CTR-05/06`. | **Hoàn thành 100%** |

---

## 2. Những Điểm Nhóm Đã Thực hiện Tốt (What Went Well)

1. **Rà soát kiểm định toàn diện giữa chặng giúp loại bỏ nợ kỹ thuật sớm trước nửa sau dự án**:
   - Việc rà soát bảo mật, CSDL, giao diện và kiểm thử tích lũy từ Sprint 01–03 ngay trước khi chốt Sprint 04 đã giúp xử lý dứt điểm nhiều rủi ro tiềm ẩn trước khi mở rộng sang Bảng giá và Bảng thanh toán: vá CVE NuGet, thu hồi JWT tức thì khi đổi vai trò/mật khẩu, thêm `document_code_sequences` chống tái sử dụng mã hợp đồng, bảo vệ tệp đính kèm bằng magic bytes và tối ưu CI lên `postgres:17-alpine`.
2. **Chất lượng giao diện ERP ở độ phân giải thực tế `1366×768` nâng lên rõ rệt**:
   - Kiểm thử E2E kết hợp đo đạc trực tiếp từng pixel giúp phát hiện sớm 6 điểm tinh chỉnh nhỏ (tràn ngang bảng nhẹ, khóa `isManualTrigger` chưa dịch, `<select>` prefill khách hàng) và khắc phục ngay trong PR `#144`, đưa 100% 6 màn hình danh sách về **`0.00px` tràn ngang** cùng bảng so sánh Nhật ký tiếng Việt rất trực quan.
3. **Phối hợp làm gối đầu cục bộ không làm nghẽn tiến độ mà vẫn giữ sạch quyền sở hữu commit**:
   - Nhóm duy trì kỷ luật mỗi thành viên tự đẩy nhánh và mở PR đúng phần việc của mình, đồng thời kiểm thử E2E gối đầu ngay trên nhánh `main` sau khi đủ mã nguồn Backend + Frontend, rút ngắn đáng kể thời gian hoàn tất Chặng 5 và Chặng 6.

---

## 3. Những Điểm Cần Cải thiện (What Could Be Improved)

1. **Đo kiểm `1366×768` ngay khi hoàn thiện từng trang Frontend (Chặng 4)**:
   - Ở Sprint 04, 3 trang danh sách vẫn còn dư `8px–59px` cho đến khi kiểm thử E2E Chặng 5 phát hiện và bổ sung PR `#144`. Từ Sprint 05, cần đo trực tiếp `table.scrollWidth <= container.clientWidth` tại `1366×768` ngay trước khi mở PR Frontend.
2. **Rà soát đồng bộ tài liệu đặc tả & test cases khi điều chỉnh mã lỗi/schema giữa Sprint**:
   - Khi có bổ sung schema (như `document_code_sequences`) hoặc điều chỉnh HTTP status (như `400 INVALID_ATTACHMENT`), cần ghi chú đồng bộ ngay trong cùng tuần để tránh lệch giữa tài liệu đặc tả, kịch bản test và mã nguồn.
3. **Chuẩn bị sớm cho độ phức tạp nghiệp vụ của Sprint 05 (`PB-16..PB-20` — 26 SP)**:
   - Sprint 05 chuyển sang 2 phân hệ nghiệp vụ mới là **Bảng giá dịch vụ** (`PRC-01..06`: chống chồng chéo khoảng thời gian hiệu lực, quản lý phiên bản `Superseded`, tự động hết hạn, tái sử dụng `IDocumentApprovalHandler` & `<ApprovalProgressTimeline />`) và **Sản lượng thực tế** (`Draft → Reconciled → Locked`, phân quyền mở khóa đặc biệt `Admin`/`Management` bắt buộc lý do, tiền đề `PAY-02` cho Sprint 06). Cần chốt thiết kế CSDL & ràng buộc chống chồng chéo thời gian hiệu lực bảng giá ngay từ Chặng 1 Sprint 05.

---

## 4. Kế hoạch Hành động Cụ thể cho Sprint 05 (Action Items for Sprint 05)

| Mã hành động | Nội dung cải tiến áp dụng cho Sprint 05 (`PB-16, 17, 18, 19, 20` — 26 SP) | Người phụ trách chính | Thời hạn áp dụng |
| :---: | :--- | :--- | :---: |
| **AI-S04-01** | Thiết kế chặt cơ chế chống chồng chéo thời gian hiệu lực bảng giá (`PRC-03`) ở cả tầng Service (`FOR UPDATE` theo đối tượng/nhóm dịch vụ) lẫn CSDL PostgreSQL và tái sử dụng trọn vẹn `IDocumentApprovalHandler` + `document_code_sequences` (`BG-YYYY-NNN`) + `<ApprovalProgressTimeline />` cho `PRICE_LIST`. | Lê Quang Linh (`linh285`), Nguyễn Khả Như (`KN12345N`), Thạch Ý (`ThachY-23120411`) | Chặng 1–2 Sprint 05 |
| **AI-S04-02** | Áp dụng bắt buộc kiểm tra `table.scrollWidth <= clientWidth` tại viewport `1366×768` và kiểm tra 100% nhãn tiếng Việt (bao gồm mọi trường `AuditLog` mới) ngay trong Chặng 4 trước khi tạo PR Frontend. | Trần Ngọc Long (`LONGTRAN2700`) | Chặng 4 Sprint 05 |
| **AI-S04-03** | Cập nhật tiêu đề phiên bản `"Sprint 05"` trong `Program.cs` ngay ở Chặng 2 và bổ sung bài kiểm thử cạnh tranh đồng thời (`Task.WhenAll`) cho tình huống kích hoạt 2 bảng giá chồng khoảng thời gian (`PRC-03`) & khóa/mở khóa kỳ sản lượng (`PB-19`). | Lê Quang Linh (`linh285`), Đặng Hữu Phú (`PhuHuuDang`) | Chặng 2 & Chặng 4 Sprint 05 |
| **AI-S04-04** | Hoàn thiện màn hình tra cứu tổng hợp Hợp đồng & Bảng giá theo từng Khách hàng (`PB-20`) và thiết kế sẵn cột tham chiếu tương thích cho Bảng thanh toán (`PB-21`, Sprint 06) và Phụ lục (`PB-29`, Sprint 08). | Thạch Ý (`ThachY-23120411`), Trần Ngọc Long (`LONGTRAN2700`) | Chặng 3–4 Sprint 05 |
