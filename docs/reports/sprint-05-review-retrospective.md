# Biên bản Họp Sprint Review & Sprint Retrospective — Sprint 05
## Dự án: Hệ thống Quản trị Kinh doanh — Công ty ABC Logistics (`ABC Business Management`)

| Thuộc tính | Nội dung chi tiết |
| :--- | :--- |
| **Giai đoạn nghiệm thu** | **Sprint 05** (`PB-16`, `PB-17`, `PB-18`, `PB-19`, `PB-20`, `PB-28` — Tổng **29 Story Points**) |
| **Mã công việc (Task)** | `TASK-91` — Chuẩn bị kịch bản Live Demo khép kín và lập Biên bản Sprint 05 Review & Retrospective |
| **Liên kết GitHub Issues** | Milestone `#5`, Parent Issues `#149..#154` (`PB-16..20`, `PB-28`), Issue `#172` (`TASK-91`) |
| **Người chủ trì & thư ký** | Nguyễn Khả Như (`KN12345N`) — Phân tích Nghiệp vụ (BA) & Quản lý Dự án (PM) |
| **Thành viên tham dự** | Trần Ngọc Long (`LONGTRAN2700`), Nguyễn Khả Như (`KN12345N`), Lê Quang Linh (`linh285`), Thạch Ý (`ThachY-23120411`), Đặng Hữu Phú (`PhuHuuDang`) |
| **Kết quả nghiệm thu** | **ĐỒNG Ý NGHIỆM THU 100% (`PB-16..20`, `PB-28` — 29/29 SP Đạt toàn bộ Acceptance Criteria & Definition of Done)** |

---

# PHẦN I — BIÊN BẢN HỌP SPRINT 05 REVIEW (NGHIỆM THU SẢN PHẨM)

## 1. Mục tiêu Buổi Sprint 05 Review

1. Trình diễn trực tiếp (Live Demo) luồng nghiệp vụ khép kín của **Bảng giá Dịch vụ & Quản lý Phiên bản (`PB-16`, `PB-17`)**, **Sản lượng Thực tế & Khóa kỳ (`PB-18`, `PB-19`)**, **Hồ sơ Khách hàng 360° (`PB-20`)** và **Cảnh báo Sắp hết hạn Tự động `30/15/7` ngày (`PB-28`)** trên hệ thống thực tế (`React + .NET 10 + PostgreSQL`) ở độ phân giải laptop chuẩn **`1366×768`**.
2. Đối chiếu đầy đủ tiêu chí nghiệm thu của **6 User Stories (29 SP)**, **62 kịch bản kiểm thử (`TC-PB16-01..TC-UI-06`)**, **330 bài kiểm thử tự động trên CI** (`0 Warning, 0 Error`), và chốt kế hoạch hành động chuẩn bị khởi chạy **Sprint 06 (`27 SP` — Phụ lục/Hủy Hợp đồng & Bảng thanh toán)**.

---

## 2. Kịch bản Trình diễn Trực tiếp Khép kín Sprint 05 (Live Demo Walkthrough)

| Bước Demo | Phân hệ / Màn hình Trình diễn | Người trình bày | Thao tác thực hiện & Kết quả quan sát thực tế |
| :---: | :--- | :--- | :--- |
| **Bước 1** | **Khách hàng 360° (`/customers/:id`) & Tạo Hợp đồng sắp hết hạn (`PB-20`)** | Trần Ngọc Long | - Đăng nhập `an.nguyen / Sales@123` → Mở `/customers` (bảng đạt `0.00px` tràn ngang), bấm `KH-ABC-001` vào trang **Hồ sơ Khách hàng 360°** (`/customers/:id`) gồm 4 thẻ KPI thực tế và 3 tab (*Hợp đồng*, *Bảng giá*, *Sản lượng thực tế*). <br>- Bấm **+ Tạo hợp đồng** (tự điền sẵn khách hàng `KH-ABC-001`), tạo `HD-2026-001` (`250.000.000 ₫`, hiệu lực còn 11 ngày tới ngày hết hạn, đính kèm PDF), gửi duyệt qua `dung.pham` & `huy.vo` và kích hoạt sang `Đang hiệu lực`. |
| **Bước 2** | **Tạo Bảng giá, Từ chối & Gửi duyệt lại Vòng 2 (`PB-16`, `PB-17`, `PRC-06`)** | Lê Quang Linh & Trần Ngọc Long | - Tại `/price-lists`, bấm **+ Tạo bảng giá** (nhãn `Mã tự cấp khi lưu · v1`, không có ô `<input disabled>`), lập bảng giá `BG-2026-001` phạm vi *Theo hợp đồng* (`CONTAINER_OPS`, `DV-CONT-20 = 1.200.000 ₫`, `DV-CONT-40 = 2.100.000 ₫`, hiệu lực còn 10 ngày) và gửi duyệt Vòng 1. <br>- Đăng nhập `chi.le / Acc@123` → Trên `/approvals`, xác minh cột Quy mô hiển thị **`2 hạng mục giá`**; bấm **Từ chối** cho thấy thông báo nghiệp vụ `PRC-06` (Kinh doanh được sửa đơn giá và trình duyệt phiên mới) rồi từ chối. <br>- `an.nguyen` bấm **Chỉnh sửa** bản bị Từ chối, điều chỉnh `DV-CONT-20` lên `1.250.000 ₫`, lưu → trạng thái tự về **`Bản nháp`**, gửi duyệt Vòng 2 → `chi.le` & `huy.vo` phê duyệt → bảng giá chuyển thẳng **`Đang hiệu lực`** (badge xanh lá) với Timeline lưu đủ 2 vòng duyệt. |
| **Bước 3** | **Quản lý Phiên bản Bảng giá (`PRC-04`) & Chống chồng lấn `btree_gist` (`PRC-03`)** | Lê Quang Linh & Đặng Hữu Phú | - Trên `BG-2026-001` (`Đang hiệu lực`), bấm **Tạo phiên bản mới** → sinh `BG-2026-002` (`v2`, `Bản nháp`), bảng **Lịch sử phiên bản** hiển thị đầy đủ `v2` & `v1`. <br>- Trình chiếu bằng chứng kiểm thử tự động: khi `v2` có hiệu lực, `v1` tự động chuyển **`Superseded`** và cắt gọn `v1.valid_to = v2.valid_from - 1`; 2 bảng giá độc lập duyệt đồng thời (`Task.WhenAll`) chỉ 1 bản được phép `Effective` (bản còn lại trả `409 PRICE_LIST_OVERLAP_CONFLICT` với bảo vệ tầng DB `btree_gist` `23P01`). |
| **Bước 4** | **Ghi nhận Sản lượng từ Gợi ý Bảng giá (`PB-18`), Đối soát & Khóa kỳ (`PB-19`, `PAY-02`)** | Trần Ngọc Long & Thạch Ý | - Đăng nhập `binh.tran / Ops@123` → Vào `/actual-volumes/new`, chọn `HD-2026-001` kỳ `2026-12` → dải **Gợi ý từ bảng giá hiệu lực** xuất hiện ngay với `+ DV-CONT-20 HĐ` & `+ DV-CONT-40 HĐ` (ưu tiên `Contract > Customer`). <br>- Nhập `40` và `12,5`, lưu `SL-2026-001` → hiển thị gọn **`40 Container`** (không dư `,000`) và **`12,5 Container`**. <br>- Bấm **Xác nhận đối soát** (`Đã đối soát` xanh dương) → bấm **Khóa kỳ sản lượng** (`Đã khóa kỳ` xanh chàm Indigo, không dùng màu đỏ). Xác minh `Operations` không thấy nút Mở khóa. |
| **Bước 5** | **Mở khóa Kỳ Đặc biệt (`Management`) & Thông báo cho Phòng Khai thác** | Thạch Ý & Trần Ngọc Long | - Đăng nhập `huy.vo / Director@123` → Mở `/actual-volumes/:id`, bấm **Mở khóa kỳ sản lượng**: nhập lý do ngắn `< 10` ký tự bị chặn; nhập lý do hợp lệ `>= 10` ký tự → mở khóa thành công, quay về **`Đang nhập liệu`**, hiển thị hộp **Vết mở khóa đặc biệt (1 lần)**. <br>- Đăng nhập lại `binh.tran` → Chuông thông báo hiện badge `1`, `/notifications` hiển thị thông báo mở khóa kèm lý do và liên kết `Xem hồ sơ`. |
| **Bước 6** | **Cảnh báo Sắp hết hạn `PB-28` Chống trùng, KPI 360° Thật, Nhật ký & Sidebar Admin** | Thạch Ý & Nguyễn Khả Như | - Đăng nhập `admin / Admin@123`: kiểm tra Sidebar gọn ở `1366×768` (`453px` thu gọn / `557px` mở rộng, `0.00px` cuộn dọc). <br>- Mở `/customers/:id` của `KH-ABC-001`: 4 thẻ KPI khớp 100% số liệu thật của 3 tab kèm nhãn *Sắp hết hạn (Còn 11 ngày / 10 ngày)*. <br>- Mở `/admin/outbox`: bấm **Kiểm tra vòng đời & cảnh báo hết hạn** lần 1 → phát cảnh báo bảng giá sắp hết hạn; bấm lần 2 → trả `200 OK` với **`0` cảnh báo trùng lặp** (0 lỗi `23505`). <br>- Mở `/audit-logs`: 100% nhãn tiếng Việt với liên kết bấm được; kiểm chứng modal `/admin/users` khôi phục nháp `sessionStorage` sau `F5` nhưng **không lưu mật khẩu**. |
| **Bước 7** | **Bằng chứng Cổng Chất lượng CI (`330 tests`, PostgreSQL 17)** | Đặng Hữu Phú | - Trình chiếu GitHub Actions CI xanh 100%: `dotnet build --configuration Release` đạt **`0 Warning(s), 0 Error(s)`**, **330 / 330 bài kiểm thử tự động** (`307 Backend + 23 Frontend`, vượt ngưỡng DoD `≥ 315`), `62/62` Test Cases PASS, và `0.00px` tràn ngang trên toàn bộ 13 tuyến màn hình tại `1366×768`. |

---

## 3. Bảng Đối chiếu Nghiệm thu 6 User Stories (`PB-16..20`, `PB-28`) & DoD

### 3.1. Đối chiếu Nghiệm thu theo Product Backlog

| Mã PB | Story Points | Tiêu chí Chấp nhận Cốt lõi (Acceptance Criteria) | Bằng chứng Nghiệm thu (Code / API / Test) | Kết quả |
| :---: | :---: | :--- | :--- | :---: |
| **PB-16** | 8 SP | Bảng giá theo `Contract`/`Customer` & 4 nhóm dịch vụ (`PRC-01`), hiệu lực `validFrom <= validTo` (`PRC-02`), tiền tệ `VND`, chống chồng lấn 2 tầng `pg_advisory_xact_lock` + PostgreSQL `btree_gist` `23P01` (`PRC-03`) & bài `Task.WhenAll`. | `PriceListService`, `PriceListOverlapHelper`, Migration `btree_gist`, `PriceListsController`, `PriceListsPage/FormPage`, `TC-PB16-01..14` | **ĐẠT** |
| **PB-17** | 5 SP | Phê duyệt động `PRICE_LIST`, cho phép sửa/gửi duyệt lại khi `Rejected` (`PRC-06`), phiên bản `v2+` hạ `v1 → Superseded` + cắt gọn `v1.valid_to` (`PRC-04`), khóa sửa bảng giá đã tính phí (`PRC-05`), vòng đời tự động `Approved → Effective → Expired`. | `PriceListDocumentApprovalHandler`, `DocumentLifecycleService`, `PriceListDetailPage`, `ApprovalDecisionModal`, `TC-PB17-01..12` | **ĐẠT** |
| **PB-18** | 5 SP | Ghi nhận sản lượng thực tế theo hợp đồng `Active` & kỳ `YYYY-MM` (`UNIQUE`), khoảng ngày nằm trong giao tháng & hợp đồng, gợi ý dịch vụ ưu tiên `Contract > Customer > Catalog` theo `asOfDate`, hiển thị số lượng gọn không dư `,000`. | `ActualVolumeService`, `ActualVolumesController`, `ActualVolumeFormPage`, `TC-PB18-01..10` | **ĐẠT** |
| **PB-19** | 5 SP | Chu trình `Draft → Reconciled → Locked` (`PAY-02`, `FOR UPDATE` + `RowVersion`, bài `Task.WhenAll`), chốt sổ kỳ cuối khi HĐ vừa hết hạn, mở khóa đặc biệt chỉ `Management`/`Admin` (lý do ≥ 10 ký tự, reset cờ, `AuditLog` + Outbox `actual_volume.unlocked`), badge `PeriodLocked` màu Indigo. | `ActualVolumeService`, `ActualVolumeNotificationOutboxEventHandler`, `ActualVolumeDetailPage`, `TC-PB19-01..10` | **ĐẠT** |
| **PB-20** | 3 SP | API `GET /api/customers/{id}/overview` trả 8 chỉ số KPI thật cho 6 vai trò; trang `/customers/:id` với 4 thẻ KPI thật + 3 tab tra cứu trực tiếp (*Hợp đồng*, *Bảng giá*, *Sản lượng thực tế*) không lặp tiêu đề `<h2>`. | `CustomerService.GetOverviewAsync`, `CustomersController`, `CustomerDetailPage.tsx`, `TC-PB20-01..05` | **ĐẠT** |
| **PB-28** | 3 SP | `IDocumentLifecycleService` quét HĐ `Active` & Bảng giá `Effective` theo 3 mốc `30/15/7` ngày (`Info`/`Warning`/`Danger`), lọc batch `idempotency_key` chống trùng và chống `23505` khi chạy lặp, `DocumentLifecycleNotificationOutboxEventHandler` gửi tới `Sales` + `Management` `Active`. | `DocumentLifecycleService`, `DocumentLifecycleNotificationOutboxEventHandler`, `AdminJobsController`, `OutboxAdminPage`, `TC-PB28-01..05` | **ĐẠT** |

### 3.2. Kiểm tra Tiêu chuẩn Hoàn thành Chung (Definition of Done — DoD)
- [x] Đầy đủ tài liệu Đặc tả & API Contract (`TASK-75`), Use Case UML `UC-25..32` (`TASK-76`), UI/UX Design Spec (`TASK-80`), Class & 4 Sequence Diagrams (`TASK-82`), 62 Test Cases (`TASK-81`) và Báo cáo Kiểm thử E2E (`TASK-89`).
- [x] Toàn bộ mã nguồn Backend (`.NET 10`) và Frontend (`React 18.3 + TypeScript`) biên dịch sạch (`0 Warning(s), 0 Error(s)`).
- [x] Cơ sở dữ liệu PostgreSQL áp dụng sạch đủ 5 Migrations (`btree_gist` `ex_price_lists_no_overlapping_effective` & đủ 4 `WorkflowDefinition` mặc định).
- [x] **330 / 330 bài kiểm thử tự động** (`307 Backend + 23 Frontend`, vượt ngưỡng DoD `≥ 315`) và **62 / 62 kịch bản kiểm thử Sprint 05** đạt 100% trên CI (`postgres:17-alpine`).
- [x] Toàn bộ **13 / 13 tuyến màn hình** đạt **`0.00px` tràn ngang** tại `1366×768`, chiều cao Sidebar `Admin` gọn nhẹ (`453px` thu gọn / `557px` mở rộng, `0.00px` cuộn dọc), `0` lỗi Console/HTTP `5xx`, `0` lỗi P0/P1/P2 tồn đọng.
- [x] Hoàn tất 18/18 Task Issues (`#155..#172`), đồng bộ `README.md`, `Sprint_Plan.xlsx` và Báo cáo Tổng kết Sprint 05.

---

# PHẦN II — BIÊN BẢN HỌP SPRINT 05 RETROSPECTIVE (CẢI TIẾN QUY TRÌNH)

## 1. Đánh giá Kết quả Thực thi Action Items từ Sprint 04

| Mã hành động | Nội dung đề ra cuối Sprint 04 | Kết quả thực hiện trong Sprint 05 | Trạng thái |
| :---: | :--- | :--- | :---: |
| **AI-S04-01** | Tái sử dụng `<ApprovalProgressTimeline />`, `IDocumentApprovalHandler` & `OutboxService` cho Bảng giá mà không lặp mã nguồn. | Đã tái sử dụng 100% `<ApprovalProgressTimeline />`, tổng quát hóa `SubmitDocumentModal`, triển khai `PriceListDocumentApprovalHandler` và tách riêng 2 Outbox handlers mới theo Open/Closed. | **Hoàn thành 100%** |
| **AI-S04-02** | Bảo vệ chồng lấn bảng giá bằng cả khóa ứng dụng lẫn ràng buộc `btree_gist` tầng PostgreSQL và chứng minh bằng bài test `Task.WhenAll`. | Đã triển khai đủ 2 lớp (`pg_advisory_xact_lock` + `ex_price_lists_no_overlapping_effective`) và kiểm chứng xanh 100% cả trên `Sprint05SchemaAndSeedTests` lẫn `Task.WhenAll` ở `IntegrationTests`. | **Hoàn thành 100%** |
| **AI-S04-03** | Kiểm soát tràn ngang `1366×768` và bổ sung lưu nháp `sessionStorage` cho modal Khách hàng & Người dùng. | Đã bổ sung lưu nháp `sessionStorage` (không lưu mật khẩu) + hộp thoại xác nhận hủy cho cả 2 modal và tái kiểm chứng đưa toàn bộ 13 tuyến màn hình đạt `0.00px` tràn ngang (PR `#189`). | **Hoàn thành 100%** |

---

## 2. Những Điểm Nhóm Đã Thực hiện Tốt (What Went Well)

1. **Thiết kế ranh giới tệp 0 xung đột & Đảo trục Đường găng cực kỳ hiệu quả**:
   - Việc ghép `PriceListsController` và `ActualVolumesController` ngay cùng dịch vụ lõi ở Chặng 2 giúp Frontend (`TASK-85`) và kiểm thử lõi (`TASK-87`) chạy song song ngay mà không bị nghẽn chờ Chặng 3B; cả 5 gói công việc Chặng 3 có **0 tệp trùng lặp**, merge trơn tru 100%.
2. **Kiểm thử tích hợp thật trên PostgreSQL phát hiện sớm lỗi EF Core trước khi lên tay người dùng**:
   - Bài test `TASK-87` phát hiện ngay lỗi `DbUpdateConcurrencyException` khi dùng `ExecuteDeleteAsync` cùng `entity.Items.Clear()` trong `UpdateAsync`, giúp vá dứt điểm qua PR `#181` trước khi E2E trình duyệt chạy.
3. **Kiểm thử E2E thực tế 6 vai trò ở `1366×768` giữ chất lượng giao diện ERP đồng nhất cao**:
   - Phát hiện và xử lý triệt để ngay 3 điểm tinh chỉnh nhỏ (16.67px trên `/customers`, `aria-label` modal phiên bản, dấu chấm kép thông báo) qua PR `#189`, đảm bảo toàn bộ ứng dụng không có bất kỳ lỗi P0/P1/P2 nào còn tồn đọng.

---

## 3. Hành động Cải tiến & Kế hoạch Chuẩn bị Sprint 06 (`27 SP`: `PB-29, PB-30, PB-21, PB-22`)

| Mã hành động | Nội dung hành động cho Sprint 06 | Phụ trách | Thời điểm áp dụng |
| :---: | :--- | :--- | :--- |
| **AI-S05-01** | **Ghép cặp Phụ lục Hợp đồng (`PB-29`, `PB-30`) cùng Engine Tính cước & Bảng thanh toán (`PB-21`, `PB-22`)**: Thiết kế `IBillingRateResolver` phân giải đơn giá lịch sử theo từng ngày thực hiện (xử lý chính xác mốc `T_eff` của phụ lục và bảng giá `Superseded` đã cắt `valid_to`), lưu bất biến `unit_price_snapshot`, `vat_rate_snapshot` và cập nhật cờ `is_referenced_by_billing = true` (`PRC-05`) + `is_billed = true` (`PAY-02`). | Lê Quang Linh & Nguyễn Khả Như | Chặng 1–2 Sprint 06 |
| **AI-S05-02** | **Đo tự động `scrollWidth - clientWidth` tại `1366×768` ngay khi thêm nút thao tác trên bảng danh sách**: Tránh phát sinh tràn ngang nhỏ khi bổ sung nút mới vào cột `Thao tác` của bảng (rút kinh nghiệm từ `/customers` ở Sprint 05). | Trần Ngọc Long | Chặng 3–4 Sprint 06 |
| **AI-S05-03** | **Bổ sung bài kiểm thử hồi quy `PRC-05` & `PAY-02` liên phân hệ thực tế**: Khi lập Bảng thanh toán ở Sprint 06, kiểm chứng trực tiếp cờ `is_referenced_by_billing = true` khóa sửa bảng giá và `is_billed = true` khóa mở khóa kỳ sản lượng trên cùng một luồng E2E khép kín. | Đặng Hữu Phú & Thạch Ý | Chặng 4–5 Sprint 06 |
