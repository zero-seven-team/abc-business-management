# Tài liệu Đặc tả Thiết kế Giao diện Người dùng (UI/UX Design Specification)
## Phạm vi: Sprint 04 — Theo dõi Tiến độ Phê duyệt Dùng chung, Vòng đời Hợp đồng, Chuông & Hộp Thông báo Cá nhân và Giám sát Outbox (`PB-11`, `PB-12`, `PB-13`, `PB-14`, `PB-27`)

| Thuộc tính | Nội dung chi tiết |
| :--- | :--- |
| **Mã Product Backlog** | `PB-11` (`#104`), `PB-12` (`#105`), `PB-13` (`#106`), `PB-14` (`#107`), `PB-27` (`#108`) |
| **Thuộc Sprint** | `Sprint 04` (Milestone `#4`) |
| **Mã công việc (Task)** | `TASK-62` — Thiết kế giao diện Figma và lập Tài liệu UI/UX Design Spec Sprint 04 |
| **Liên kết GitHub Issues** | Issues `#104..#108`, Issue `#115` (`TASK-62`) |
| **Người thực hiện** | Trần Ngọc Long (`LONGTRAN2700`) — UI/UX & Frontend |
| **Tài liệu nền tảng** | `docs/design/sprint-03/UI-UX-Design-Spec-Sprint03.md`, `docs/specs/sprint-04-spec.md` (`TASK-57`) |

---

## 1. Nguyên tắc Hệ thống Thiết kế & Khắc phục Nợ UI/UX từ Sprint 01–03

Sprint 04 kế thừa 100% Design Tokens ERP Logistics (`#0F172A` Sidebar 240px, `#FFFFFF` Header 56px, `#F8FAFC` nền trang, Primary `#1D4ED8`, Success `#16A34A`, Warning `#D97706`, Danger `#DC2626`, Info `#0284C7`, E-Sign `#7C3AED`, font `Inter` + `JetBrains Mono`, lưới `8px`, WCAG AA) và đồng thời khắc phục triệt để các điểm UX đã rà soát ở Sprint 01–03:

1. **Tương thích tuyệt đối ở Zoom `100%` độ phân giải `1366×768`**:
   - Toàn bộ cột phải `sticky` trên các màn hình 2 cột (`DashboardPage`, `ContractDetailPage`, `CreateContractPage`, `EditContractPage`) đổi từ `lg:top-6` (`24px`) sang **`lg:top-[72px]`** để không bị trượt chui dưới thanh `Header` (`h-14` = `56px`).
   - Toàn bộ các Modal (`UsersAdminPage`, `ApprovalDecisionModal`, `DeleteContractModal`) áp dụng khung linh hoạt `max-h-[90vh] flex flex-col overflow-hidden` với phần thân `flex-1 overflow-y-auto` để nút hành động ở đáy luôn nhìn thấy khi có thông báo lỗi.
   - Bảng `/contracts` giữ nguyên **8 cột** (không thêm cột thứ 9 gây tràn ngang); hiển thị thông tin người đang giữ hồ sơ thành dòng phụ gọn dưới badge trạng thái.
2. **Thống nhất định dạng tiền tệ, ngày Việt Nam (`UTC+7`) và ngôn ngữ nghiệp vụ 100% tiếng Việt**:
   - Bỏ chữ `VND` lặp sau `formatCurrencyVND` (`200.000.000 ₫`) trên `ContractDetailPage` và thống nhất tiêu đề cột `Giá trị` trên toàn bộ các bảng dữ liệu.
   - Parse ngày `YYYY-MM-DD` theo lịch thuần Việt Nam (`DD/MM/YYYY`) và cố định `timeZone: 'Asia/Ho_Chi_Minh'` cho mốc thời gian; bổ sung nhãn vai trò riêng cho tác nhân hệ thống (`System` → *Hệ thống tự động*, mã `HT`) trên `/audit-logs`.
   - Tuyệt đối không hiển thị mã Sprint, mã rule kỹ thuật hay trạng thái tiếng Anh song ngữ trên giao diện.

---

## 2. Mở rộng Khung Ứng dụng (`Header` & `Sidebar`)

### 2.1. Thanh đầu trang (`Header` — `h-14`, 1 dòng duy nhất)
- Gắn thành phần **`NotificationBell`** nằm ngay bên trái khối thông tin người dùng, sử dụng `whitespace-nowrap shrink-0` đảm bảo thanh `Header` luôn thẳng 1 hàng ở `1366×768`.
- Breadcrumb bổ sung 2 tuyến mới:
  - `/notifications` → `Thông báo của tôi`
  - `/admin/outbox` → `Quản trị hệ thống / Giám sát sự kiện`

### 2.2. Thanh bên (`Sidebar` — `240px`, `#0F172A`)
- Mục **Thông báo** (`/notifications`): Hiển thị cho cả 6 vai trò phòng ban (hiển thị badge số chưa đọc khi `> 0`).
- Nhóm **Quản trị hệ thống** (chỉ hiển thị với vai trò **`Admin`**): Bổ sung mục **Giám sát sự kiện** (`/admin/outbox`) đặt cùng nhóm với `Người dùng & Phân quyền` và `Loại hồ sơ & Quy trình duyệt`.

---

## 3. Đặc tả Chi tiết Các Thành phần & Màn hình Sprint 04

### Thành phần 01 — Tiến độ Phê duyệt Dùng chung (`<ApprovalProgressTimeline />` — `PB-11`)
- **Phạm vi tái sử dụng**: Dùng trực tiếp trên `/contracts/:id` ở Sprint 04 và tái sử dụng bằng props `(documentTypeCode, documentId)` cho Bảng giá (Sprint 05), Bảng thanh toán (Sprint 06) và Phụ lục (Sprint 08).
- **Nguồn dữ liệu**: `GET /api/approvals/progress?documentTypeCode=...&documentId=...`.
- **Cấu trúc hiển thị**:
  - **Thanh đầu thẻ**: Tiêu đề *Tiến độ phê duyệt* + bộ chọn vòng trình duyệt (`Vòng 2 — Đang xử lý`, `Vòng 1 — Yêu cầu chỉnh sửa`) khi `totalRounds > 1`.
  - **Tóm tắt nhanh ở đầu timeline**:
    - Nếu đang chạy: Thanh nhấn nền hổ phách nhạt (`bg-amber-50 border-amber-200 text-amber-800`) hiển thị rõ **"Đang chờ: {Tên người giữ hồ sơ} — Bước {step}/{total} ({Tên bước})"**.
    - Nếu đã phê duyệt hoàn tất: Thanh nhấn xanh lục (`bg-emerald-50 border-emerald-200 text-emerald-800`).
    - Nếu chưa từng gửi duyệt (`hasWorkflow = false`): Trạng thái trống ngắn gọn *"Hồ sơ đang ở bản nháp, chưa trình duyệt"*.
  - **Trục thời gian dọc phân biệt 3 nhóm bước rõ ràng**:
    1. **Bước đã hoàn thành (`completedSteps`)**: Chấm tròn xanh lục (`#16A34A`, hoặc đỏ/cam nếu `Rejected`/`RevisionRequested`), hiển thị tên bước, người thực hiện, thời điểm (giờ VN) và hộp nhận xét (`comment`).
    2. **Bước đang xử lý (`currentStep`)**: Chấm tròn hổ phách nổi bật có vòng viền mềm (`ring-4 ring-amber-100`), badge `Đang chờ xử lý`, hiển thị rõ người đang giữ hồ sơ và vai trò phòng ban.
    3. **Các bước còn lại (`remainingSteps`)**: Chấm tròn xám nhạt (`slate-300`), hiển thị tên bước và người dự kiến xử lý tiếp theo.

### Nâng cấp 02 — Cột Trạng thái trên `/contracts`, Nút Xóa bản nháp trên `/contracts/:id` & Liên kết từ `/customers` (`PB-11`, `PB-12`)
- **Trang Danh sách Hợp đồng (`/contracts`)**:
  - Giữ nguyên 8 cột ở `1366×768` (`0` tràn ngang).
  - Trong ô cột **`Trạng thái`**, khi hợp đồng ở `Submitted` hoặc `UnderReview` và có `currentAssigneeName`, hiển thị ngay dưới Badge trạng thái một dòng phụ nhỏ gọn (`text-[11px] text-slate-500 mt-1 truncate max-w-[190px]`):
    `Chờ: Phạm Minh Dũng (1/2)` *(rút gọn bỏ mã nhân viên trước dấu `|` để vừa 1 dòng, hover xem tên đầy đủ qua `title`)*.
- **Trang Chi tiết Hợp đồng (`/contracts/:id`)**:
  - Thay khối hiển thị quy trình inline bằng `<ApprovalProgressTimeline documentTypeCode="CONTRACT" documentId={contract.id} />`.
  - Sửa giá trị hợp đồng bỏ chữ `VND` lặp (`formatCurrencyVND(contract.contractValue)`).
  - Bổ sung nút **`Xóa bản nháp`** (màu viền đỏ nhẹ `border-rose-200 text-rose-700 hover:bg-rose-50`) **chỉ hiển thị cho `Sales`/`Admin` khi `status === 'Draft'` và chưa từng có lịch sử trình duyệt (`!hasWorkflow`)**.
  - Khi bấm mở **Modal Xác nhận Xóa bản nháp** ghi rõ mã hợp đồng, cảnh báo thao tác không thể hoàn tác và lưu vết nhật ký; hợp đồng ở trạng thái `Active` hay đã trình duyệt tuyệt đối không hiển thị nút xóa.
- **Trang Khách hàng (`/customers`)**:
  - Bổ sung thao tác **`Xem hợp đồng`** trên bảng và trong Modal Chi tiết khách hàng, điều hướng trực tiếp tới `/contracts?customerId={id}` để hoàn thiện luồng tra cứu hợp đồng theo khách hàng.

### Thành phần 03 — Chuông Thông báo trên Header (`<NotificationBell />` — `PB-27`)
- **Trạng thái mặc định**: Nút biểu tượng chuông (`Bell`, `lucide-react`) nền trong suốt hover xám nhạt; khi `unreadCount > 0`, gắn chấm đếm đỏ (`bg-rose-600 text-white text-[10px] font-semibold`) hiển thị số chưa đọc (`1`..`99+`).
- **Tần suất làm mới nhẹ**: Gọi `GET /api/notifications/unread-count` khi khởi tạo phiên đăng nhập, khi chuyển trang quan trọng và mỗi `30s` khi tab đang mở (`visibilityState === 'visible'`), dọn timer gọn khi unmount.
- **Dropdown xem nhanh (chiều rộng `360px`, đổ bóng nhẹ, `z-40`)**:
  - Đầu dropdown: Tiêu đề *Thông báo* + nút nhỏ *Đánh dấu tất cả đã đọc* (ẩn khi `unreadCount === 0`).
  - Thân dropdown: Danh sách tối đa 5 thông báo gần nhất (`GET /api/notifications?page=1&pageSize=5`). Mỗi dòng có thanh màu theo `severity` (`Info` xanh dương, `Success` xanh lục, `Warning` hổ phách, `Danger` đỏ), tiêu đề đậm nếu chưa đọc kèm chấm xanh nhỏ bên phải, nội dung rút gọn 2 dòng (`line-clamp-2`) và mốc thời gian tương đối (*5 phút trước* / `DD/MM/YYYY HH:mm`).
  - Bấm vào 1 mục: gọi `PATCH /api/notifications/{id}/read` (nếu chưa đọc), giảm badge ngay và điều hướng tới `actionUrl`.
  - Đáy dropdown: Liên kết *Xem tất cả thông báo* → `/notifications`.

### Màn hình 04 — Trang Thông báo Cá nhân (`/notifications` — `PB-27`)
- **Quyền truy cập**: Toàn bộ 6 vai trò đã đăng nhập (dữ liệu cá nhân tuyệt đối theo JWT).
- **Bố cục**:
  - Thanh tiêu đề: `Thông báo của tôi` + 2 tab lọc dạng pill (`Tất cả`, `Chưa đọc (N)`) + nút **`Đánh dấu tất cả đã đọc`** (vô hiệu hóa nhẹ khi `unreadCount === 0`).
  - Danh sách dạng thẻ hàng rõ ràng (không lặp tiêu đề thừa): mỗi mục hiển thị biểu tượng ngữ nghĩa theo `severity`, mã hồ sơ monospace (`HD-2026-xxx`), tiêu đề, nội dung chi tiết, thời gian theo giờ Việt Nam, trạng thái *Chưa đọc / Đã đọc* và nút nhỏ *Mở hồ sơ* / *Đánh dấu đã đọc*.
  - Trạng thái rỗng rõ ràng: *"Bạn không có thông báo chưa đọc nào."*
  - Phân trang chuẩn ở cuối danh sách (`pageSize = 20`).

### Màn hình 05 — Giám sát Sự kiện & Tác vụ Tự động (`/admin/outbox` — `PB-12`, `PB-14`)
- **Quyền truy cập**: `ProtectedRoute` chỉ dành cho **`Admin`**.
- **Bố cục gọn trên 1 khung hình `1366×768`**:
  - **Thanh tiêu đề**: Tiêu đề *Giám sát sự kiện hệ thống* kèm 2 nút tác vụ rõ ràng bên phải:
    1. Nút phụ **`Xử lý hàng đợi ngay`** (`POST /api/admin/outbox-events/process-now`) — hiển thị kết quả xử lý (số sự kiện đã xử lý / thất bại).
    2. Nút chính **`Chạy cập nhật hiệu lực hợp đồng`** (`POST /api/admin/jobs/contract-lifecycle/run`) — mở banner kết quả chi tiết: ngày đánh giá (`UTC+7`), số hợp đồng vừa kích hoạt (`Approved → Active`), số hợp đồng vừa hết hạn (`Expired`) cùng danh sách mã hợp đồng.
  - **4 Thẻ tóm tắt trạng thái trên 1 hàng (`grid-cols-4`)**: *Chờ xử lý (`Pending`)*, *Đang xử lý (`Processing`)*, *Đã xử lý (`Processed`)*, *Lỗi (`Failed`)*.
  - **Thanh lọc gọn**: Lọc theo trạng thái (`Tất cả`, `Pending`, `Processing`, `Processed`, `Failed`) và loại sự kiện (`workflow.submitted`, `workflow.step_approved`, `workflow.approved`, `workflow.rejected`, `workflow.revision_requested`, `contract.activated`, `contract.expired`).
  - **Bảng hàng đợi sự kiện (không tràn ngang `1366×768`)**:
    - 6 cột: `Loại sự kiện` · `Đối tượng` · `Trạng thái` · `Số lần thử` (`retryCount / maxRetries`) · `Thời gian tạo / Xử lý` · `Thao tác`.
    - Khi có `lastError`, hiển thị dòng cảnh báo lỗi thu gọn ngay bên dưới tên sự kiện (bấm để xem đầy đủ chi tiết lỗi).
    - Cột `Thao tác`: Hiển thị nút **`Thử gửi lại`** (`POST /api/admin/outbox-events/{id}/retry`) cho các sự kiện ở trạng thái `Failed` hoặc `Pending`; sự kiện `Processed` hiển thị trạng thái hoàn tất.

---

## 4. Danh sách Kiểm tra Tuân thủ 10 Quy chuẩn Vàng UI/UX Sprint 04

| STT | Quy chuẩn | Xác nhận áp dụng trong Sprint 04 |
| :-: | :--- | :--- |
| 1 | 100% ngôn ngữ nghiệp vụ tiếng Việt | Không hiển thị `Sprint 04`, `PB-11`, `CTR-05`, `APR-07`, hay trạng thái tiếng Anh song ngữ lên UI. |
| 2 | Chuẩn `1366×768` Zoom 100% | `lg:top-[72px]` cho cột sticky; giữ 8 cột ở `/contracts`; `max-h-[90vh]` + `overflow-y-auto` cho mọi modal; bảng `/admin/outbox` 6 cột gọn gàng. |
| 3 | Không input `disabled` thừa | Mọi metadata hệ thống (`retryCount`, `processedAt`, ngày đánh giá) hiển thị dạng badge/nhãn gọn. |
| 4 | Không gãy dòng `Header` / `Tab` / `KPI` | `NotificationBell` dùng `shrink-0 whitespace-nowrap`; tab lọc & KPI 1 dòng. |
| 5 | Không lặp nút / tiêu đề trùng chức năng | Nút hành động duy nhất theo ngữ cảnh; ẩn nút *Xóa bản nháp* khi hợp đồng không còn ở `Draft` sạch. |
| 6 | Định dạng bảng & tiền tệ chuẩn | Loại bỏ `₫ VND` kép trên `ContractDetailPage`; thống nhất tiêu đề cột `Giá trị` & `tabular-nums`. |
| 7 | Nhất quán số liệu & RBAC | Badge chuông đồng bộ ngay sau `read`/`read-all`; `/admin/outbox` khóa cứng cho `Admin`; vai trò `System` hiển thị đúng *Hệ thống tự động*. |
| 8 | Độ tương phản WCAG AA & Icon | Phân màu rõ `Info` / `Success` / `Warning` / `Danger`; dùng `Bell`, `Activity`, `RefreshCw`, `PlayCircle`, `Clock`, `CheckCircle2` từ `lucide-react`. |
| 9 | Bố cục cột phụ hẹp | Giữ bố cục dọc 3 tầng cho các thẻ ở cột `4/12`. |
| 10 | Chống mất dữ liệu & Xác nhận thao tác nguy hiểm | Sửa triệt để `isDirty` + lưu `note` trên `EditContractPage`; thêm Modal xác nhận trước khi `Xóa bản nháp`. |
