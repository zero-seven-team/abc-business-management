# Tài liệu Đặc tả Thiết kế Giao diện Người dùng (UI/UX Design Specification)
## Phạm vi: Sprint 05 — Bảng giá Dịch vụ, Sản lượng Thực tế, Khách hàng 360° & Đồng bộ Đa chứng từ (`PB-16`, `PB-17`, `PB-18`, `PB-19`, `PB-20`, `PB-28`)

| Thuộc tính | Nội dung chi tiết |
| :--- | :--- |
| **Mã Product Backlog** | `PB-16` (`#149`), `PB-17` (`#150`), `PB-18` (`#151`), `PB-19` (`#152`), `PB-20` (`#153`), `PB-28` (`#154`) |
| **Thuộc Sprint** | `Sprint 05` (Milestone `#5`) |
| **Mã công việc (Task)** | `TASK-80` — Thiết kế giao diện Figma và lập Tài liệu UI/UX Design Spec Sprint 05 |
| **Liên kết GitHub Issues** | Issues `#149`..`#154`, Issue `#161` (`TASK-80`) |
| **Người thực hiện** | Trần Ngọc Long (`LONGTRAN2700`) — UI/UX & Frontend |
| **Tài liệu nền tảng** | `docs/design/sprint-04/UI-UX-Design-Spec-Sprint04.md`, `docs/specs/sprint-05-spec.md` (`TASK-75`) |

---

## 1. Hệ thống Thiết kế, Chuẩn `1366×768` & Quy tắc Trải nghiệm Sprint 05

Sprint 05 kế thừa toàn bộ Design Tokens ERP Logistics (`#0F172A` Sidebar `240px`, `#FFFFFF` Header `56px`, `#F8FAFC` nền trang, Primary `#1D4ED8`, Success `#16A34A`, Warning `#D97706`, Danger `#DC2626`, Info `#0284C7`, E-Sign `#7C3AED`, font `Inter` + `JetBrains Mono` `tabular-nums`, lưới `8px`, tương phản WCAG AA) và áp dụng nghiêm ngặt các nguyên tắc sau trên toàn bộ màn hình mới:

1. **Tối ưu chiều cao Thanh bên (`Sidebar`) xuống `~608px` tại độ phân giải laptop `1366×768`**:
   - Hai phân hệ nghiệp vụ mới **Bảng giá dịch vụ** (`/price-lists`) và **Sản lượng thực tế** (`/actual-volumes`) được thiết kế là **2 mục phẳng 1 dòng** (không mở nhánh con `+ Tạo mới` để tránh lặp nút chính trên trang danh sách và tiết kiệm chiều cao dọc).
   - Nhóm **Quản trị hệ thống** (dành riêng cho `Admin`) mặc định tự mở khi người dùng đứng trong tuyến `/admin/*` và tự thu gọn khi ở các phân hệ nghiệp vụ khác (`useState(() => isAdminSection)`), giúp tổng chiều cao điều hướng tài khoản `Admin` giữ ở mức `~608px` — hiển thị gọn trong vùng nhìn laptop `~680px` mà không xuất hiện thanh cuộn dọc.
2. **Đo kiểm `0.00px` tràn ngang tại `1366×768`**:
   - Mọi bảng danh sách mới (`/price-lists`, `/actual-volumes`, các tab trong `/customers/:id`) tối đa 7–8 cột gọn, sử dụng sub-line người đang duyệt ngay dưới badge trạng thái giống `/contracts`, đảm bảo `table.scrollWidth <= container.clientWidth`.
3. **Bổ sung 4 biến thể `<Badge />` ngữ nghĩa riêng cho Bảng giá & Sản lượng**:
   - Không tái sử dụng biến thể `Locked` màu Đỏ (đang dùng cho *Tài khoản người dùng bị khóa*) cho trạng thái *Đã khóa kỳ sản lượng*. Bổ sung mới:
     - `Effective` (*Đang hiệu lực*): `bg-emerald-50/90 text-emerald-800 ring-emerald-200/80` (chấm `#16A34A`).
     - `Superseded` (*Đã thay thế*): `bg-slate-100 text-slate-600 ring-slate-300/80` (chấm `bg-slate-400`).
     - `Reconciled` (*Đã đối soát*): `bg-sky-50/90 text-sky-800 ring-sky-200/80` (chấm `#0284C7`).
     - `PeriodLocked` (*Đã khóa kỳ*): `bg-indigo-50/90 text-indigo-800 ring-indigo-200/80` (chấm `#4338CA`).
4. **Định dạng số lượng, tiền tệ và biểu mẫu sạch**:
   - Tiền tệ cố định đơn vị `VND` (`formatCurrencyVND`, căn phải `text-right tabular-nums`), không hiển thị lựa chọn ngoại tệ thừa; ô nhập đơn giá có `pr-12` để đơn vị `₫` không đè chữ số.
   - Số lượng sản lượng (`numeric(18,3)`) hiển thị gọn không dư `,000` cho đơn vị nguyên (`40 Container`, `12 Chuyến`) và giữ đúng chữ số thập phân có nghĩa cho khối lượng (`125,5 Tấn hàng`).
   - Không dựng ô `<input disabled>` cho Mã bảng giá / Mã sản lượng tự sinh hoặc Phiên bản `v1`; chỉ hiển thị dưới dạng nhãn badge gọn ở góc tiêu đề thẻ.
   - Toàn bộ biểu mẫu mới (Bảng giá, Sản lượng) và hộp thoại Khách hàng/Người dùng đều tự lưu tạm vào `sessionStorage`, tự khôi phục khi quay lại và có hộp thoại xác nhận khi bấm `Hủy` lúc có thay đổi chưa lưu.
   - 100% ngôn ngữ nghiệp vụ tiếng Việt tự nhiên, không hiển thị mã Sprint, mã rule kỹ thuật hay trạng thái tiếng Anh song ngữ.

---

## 2. Mở rộng Khung Ứng dụng (`Sidebar` & `Header`)

### 2.1. Cấu trúc Menu `Sidebar` (`240px`, `#0F172A`)
| Thứ tự | Mục điều hướng | Tuyến (`Route`) | Icon (`lucide-react`) | Vai trò nhìn thấy |
| :---: | :--- | :--- | :--- | :--- |
| 1 | Tổng quan | `/` | `Home` | 6 vai trò |
| 2 | Khách hàng | `/customers` | `Users` | 6 vai trò |
| 3 | Hợp đồng *(mở nhánh Danh sách / Tạo mới)* | `/contracts`, `/contracts/new` | `FileText` | 6 vai trò *(Tạo mới: `Sales`/`Admin`)* |
| 4 | **Bảng giá dịch vụ** *(mục phẳng 1 dòng)* | `/price-lists` | `ReceiptText` | 6 vai trò |
| 5 | **Sản lượng thực tế** *(mục phẳng 1 dòng)* | `/actual-volumes` | `PackageCheck` | 6 vai trò |
| 6 | Chờ tôi duyệt *(badge đếm hồ sơ)* | `/approvals` | `ClipboardCheck` | 6 vai trò |
| 7 | Thông báo *(badge chưa đọc)* | `/notifications` | `Bell` | 6 vai trò |
| 8 | Nhật ký hệ thống | `/audit-logs` | `History` | `Management`, `Admin` |
| 9 | Quản trị hệ thống *(tự thu gọn ngoài `/admin/*`)* | `/admin/users`, `/admin/workflows`, `/admin/outbox` | `Settings` | Chỉ `Admin` |

### 2.2. Breadcrumb trên `Header` (`h-14`, `whitespace-nowrap`)
- `/price-lists` → `Bảng giá dịch vụ`
- `/price-lists/new` → `Bảng giá dịch vụ / Tạo mới`
- `/price-lists/:id` → `Bảng giá dịch vụ / Chi tiết`
- `/price-lists/:id/edit` → `Bảng giá dịch vụ / Chỉnh sửa`
- `/actual-volumes` → `Sản lượng thực tế`
- `/actual-volumes/new` → `Sản lượng thực tế / Ghi nhận kỳ mới`
- `/actual-volumes/:id` → `Sản lượng thực tế / Chi tiết kỳ`
- `/actual-volumes/:id/edit` → `Sản lượng thực tế / Chỉnh sửa`
- `/customers/:id` → `Khách hàng / Hồ sơ khách hàng`

---

## 3. Đặc tả Chi tiết Các Cụm Màn hình Mới

### 3.1. Phân hệ Bảng giá Dịch vụ (`/price-lists`, `/new`, `/:id`, `/:id/edit`)

#### A. Danh sách Bảng giá (`/price-lists`)
- **Đầu trang**: Tiêu đề *Bảng giá dịch vụ*, phụ đề nghiệp vụ ngắn gọn, nút chính `+ Tạo bảng giá` (chỉ `Sales`/`Admin`).
- **Bộ lọc 1 hàng gọn**: Ô tìm kiếm (mã/tên bảng giá/khách hàng), lọc *Nhóm dịch vụ*, lọc *Phạm vi* (*Theo hợp đồng* / *Theo khách hàng*), lọc *Trạng thái*.
- **Bảng dữ liệu 7 cột (`0.00px` tràn ngang ở `1366×768`)**:
  1. `Mã bảng giá` (`font-mono`, kèm badge phiên bản nhỏ `v1`/`v2`)
  2. `Tên bảng giá & Phạm vi` (tên 1 dòng rút gọn + dòng phụ khách hàng / mã hợp đồng áp dụng)
  3. `Nhóm dịch vụ` (nhãn tiếng Việt chuẩn)
  4. `Hiệu lực` (`DD/MM/YYYY – DD/MM/YYYY`, `tabular-nums`)
  5. `Hạng mục` (căn phải, VD: `4 dịch vụ`)
  6. `Trạng thái` (Badge màu ngữ nghĩa + dòng phụ *"Chờ: {Người duyệt} (1/2)"* khi đang duyệt)
  7. `Thao tác` (Xem chi tiết; Sửa nhanh nếu thuộc quyền & trạng thái cho phép)

#### B. Biểu mẫu Tạo & Chỉnh sửa Bảng giá (`/price-lists/new`, `/price-lists/:id/edit`)
- **Bố cục 2 cột `lg:grid-cols-12`** (`8/12` biểu mẫu nhập + `4/12` khung tóm tắt hiệu lực & tổng số hạng mục `lg:sticky lg:top-[72px]`).
- **Thẻ 1 — Thông tin chung & Phạm vi áp dụng**:
  - Góc phải tiêu đề thẻ hiển thị nhãn badge nhỏ `Mã tự cấp khi lưu` (tạo mới) hoặc mã `BG-2026-xxx • Phiên bản v1` (sửa).
  - Chọn Phạm vi (Segmented toggle: *Theo hợp đồng* / *Theo khách hàng*), Khách hàng (`Active`), Hợp đồng (`Approved`/`Active` lọc theo khách hàng khi chọn *Theo hợp đồng*), Nhóm dịch vụ (4 nhóm chuẩn), Hiệu lực từ ngày – đến ngày, Ghi chú.
  - Khi chỉnh sửa bảng giá đang ở trạng thái **Từ chối**, hiển thị thông báo thông tin màu xanh dương nhạt giải thích khi lưu lại bảng giá sẽ chuyển về **Bản nháp** để rà soát trước khi gửi duyệt lại.
- **Thẻ 2 — Danh mục Đơn giá Dịch vụ (Editable Table)**:
  - Nút `+ Thêm hạng mục` và gợi ý chọn nhanh mã dịch vụ chuẩn theo nhóm dịch vụ đang chọn.
  - Mỗi dòng gồm: Mã dịch vụ, Tên hạng mục, Đơn vị tính (5 đơn vị chuẩn), Đơn giá (`VND`, căn phải `tabular-nums`), Thuế VAT (`%`), nút xóa dòng.
- **Thanh hành động cố định đáy (`sticky bottom-0`)**: Nút `Hủy` (có modal xác nhận nếu có thay đổi chưa lưu) và nút chính `Lưu bảng giá`. Không đặt thêm nút `← Quay lại` trùng lặp ở góc trên.

#### C. Trang Chi tiết Bảng giá (`/price-lists/:id`)
- **Bố cục 2 cột (`8/12` nội dung + `4/12` `<ApprovalProgressTimeline documentTypeCode="PRICE_LIST" documentId={id} />` `lg:sticky lg:top-[72px]`)**.
- **Cụm nút hành động theo ngữ cảnh & RBAC**:
  - `Chỉnh sửa` (khi `canEdit == true`, gồm cả `Draft`, `RevisionRequested`, `Rejected` chưa khóa thanh toán).
  - `Gửi duyệt` (mở component dùng chung `SubmitDocumentModal` nhận `documentTypeCode="PRICE_LIST"`).
  - `Tạo phiên bản mới` (khi `canCreateNewVersion == true` cho `Effective`/`Approved`/`Expired`/`Superseded` → mở hộp thoại xác nhận ngày hiệu lực phiên bản kế tiếp).
  - `Xóa bản nháp` (chỉ khi `canDelete == true`, có hộp thoại xác nhận).
- **Nội dung cột trái**: Thông tin phạm vi & hiệu lực (kèm cảnh báo màu xanh/vàng nếu sắp hết hạn ≤ 30 ngày hoặc đang bị khóa sửa do đã tính phí), Bảng đơn giá chi tiết (`tabular-nums`), và Thẻ **Lịch sử phiên bản** (`v2`, `v1`... hiển thị hiệu lực, trạng thái `Đang hiệu lực` / `Đã thay thế` và liên kết xem từng phiên bản).

### 3.2. Phân hệ Sản lượng Thực tế (`/actual-volumes`, `/new`, `/:id`, `/:id/edit`)

#### A. Danh sách Kỳ Sản lượng (`/actual-volumes`)
- Nút chính `+ Ghi nhận sản lượng` (chỉ `Operations`/`Admin`).
- Bộ lọc gọn: Tìm kiếm (mã sản lượng/hợp đồng/khách hàng), lọc *Kỳ vận hành* (`YYYY-MM`), lọc *Trạng thái* (`Đang nhập liệu`, `Đã đối soát`, `Đã khóa kỳ`).
- **Bảng 7 cột (`0.00px` tràn ngang)**: `Mã sản lượng`, `Hợp đồng & Khách hàng`, `Kỳ vận hành`, `Khoảng ngày`, `Số dòng & Tổng lượng`, `Trạng thái` (`Draft` / `Reconciled` / `PeriodLocked`), `Thao tác`.

#### B. Biểu mẫu Ghi nhận & Chỉnh sửa Sản lượng (`/actual-volumes/new`, `/actual-volumes/:id/edit`)
- Chọn Hợp đồng (`Active`) và Kỳ vận hành (`Tháng/Năm`) → tự điền khoảng ngày mặc định nằm trọn trong giao của tháng và thời hạn hợp đồng, đồng thời gọi `suggested-services` để hiển thị nút chọn nhanh dịch vụ từ Bảng giá hiệu lực của hợp đồng/khách hàng.
- Bảng dòng sản lượng: Dịch vụ, Nhóm dịch vụ, Đơn vị tính, Số lượng (`> 0`, căn phải), Ngày thực hiện, Số phiếu/Vận đơn, Ghi chú.
- Lưu tạm tự động vào `sessionStorage` + thanh hành động cố định đáy `sticky bottom-0`.

#### C. Trang Chi tiết Kỳ Sản lượng (`/actual-volumes/:id`)
- **Thanh tiến trình 3 bước ở đầu thẻ chi tiết**: `1. Đang nhập liệu` → `2. Đã đối soát` → `3. Đã khóa kỳ`.
- **Cụm hành động theo trạng thái & RBAC**:
  - `Draft`: `Chỉnh sửa`, `Xóa bản nháp` (`Operations`/`Admin`), `Xác nhận đối soát` (`Operations`/`Accounting`/`Admin`).
  - `Reconciled`: `Mở lại bản nháp` (modal lý do ≥ 5 ký tự — `Operations`/`Accounting`/`Admin`), `Khóa kỳ sản lượng` (`Operations`/`Management`/`Admin`).
  - `Locked`: Hiển thị thẻ trạng thái khóa kỳ (người khóa, thời điểm khóa); nút **`Mở khóa kỳ sản lượng`** chỉ hiển thị cho `Management` / `Admin` (mở modal cảnh báo bắt buộc nhập lý do tối thiểu 10 ký tự, nêu rõ sau khi mở khóa kỳ sẽ quay về *Đang nhập liệu* để rà soát và đối soát lại từ đầu).
- Nếu `unlockCount > 0`, hiển thị hộp thông tin vết mở khóa gần nhất (người mở khóa, thời điểm, số lần mở khóa và lý do).

### 3.3. Trang Hồ sơ Khách hàng 360° (`/customers/:id`)
- Điều hướng trực tiếp khi bấm tên công ty hoặc nút *Xem hồ sơ* từ `/customers`.
- **Phần đầu trang**: Tên công ty, mã khách hàng, MST, trạng thái `Đang hoạt động` / `Tạm ngưng`, người đại diện pháp luật, người liên hệ, địa chỉ + 2 nút tác vụ nhanh cho `Sales`/`Admin` (`+ Tạo hợp đồng`, `+ Tạo bảng giá`).
- **Dải 4 thẻ KPI thật từ `GET /api/customers/{id}/overview`** (`whitespace-nowrap`, `tabular-nums`):
  1. `Hợp đồng hiệu lực` (phụ đề: `X sắp hết hạn` / `Tổng Y hợp đồng`)
  2. `Giá trị đang hiệu lực` (tổng giá trị HĐ hiệu lực, `formatCurrencyVND`)
  3. `Bảng giá hiệu lực` (phụ đề: `Tổng Z bảng giá`)
  4. `Kỳ sản lượng đã khóa` (phụ đề: `Tổng W kỳ ghi nhận`)
- **Hệ thống 3 Tab lọc trực tiếp** (`Hợp đồng`, `Bảng giá`, `Sản lượng thực tế` — không dựng tab giả trống rỗng và không lặp lại tiêu đề `<h2>` trùng tên tab đang mở): mỗi tab có ô lọc trạng thái nhỏ và click thẳng tới trang chi tiết hồ sơ tương ứng.

### 3.4. Nâng cấp Đồng bộ Các Màn hình Hiện hữu
1. **`ApprovalsInboxPage.tsx` (`/approvals`)**:
   - Bổ sung bộ lọc loại hồ sơ (`Tất cả`, `Hợp đồng dịch vụ`, `Bảng giá dịch vụ`); đổi placeholder ô tìm kiếm từ *"tên hợp đồng"* sang *"mã hoặc tên hồ sơ"*.
   - Cột `Giá trị / Quy mô`: hiển thị `formatCurrencyVND(contractValue)` với Hợp đồng và `valueSummaryLabel` (VD: `4 hạng mục giá`) với Bảng giá.
2. **`ApprovalDecisionModal.tsx`**:
   - Nhận thêm prop `documentTypeCode`: khi từ chối `PRICE_LIST`, hiển thị hộp cảnh báo đúng nghiệp vụ (*"Bảng giá bị Từ chối sẽ kết thúc phiên duyệt hiện tại; Phòng Kinh doanh được phép chỉnh sửa lại đơn giá và gửi trình duyệt phiên mới"*).
3. **`AuditLogsPage.tsx` & `/admin/outbox`**:
   - Việt hóa 100% nhãn đối tượng/hành động mới (`PriceList` → *Bảng giá dịch vụ*, `ActualVolume` → *Sản lượng thực tế*, `CREATE_VERSION` → *Tạo phiên bản mới*, `SUPERSEDE` → *Thay thế phiên bản*, `RECONCILE` → *Xác nhận đối soát*, `REOPEN_DRAFT` → *Mở lại bản nháp*, `LOCK_PERIOD` → *Khóa kỳ sản lượng*, `UNLOCK_PERIOD` → *Mở khóa kỳ đặc biệt*) và 5 loại sự kiện Outbox mới.
   - Trên `/admin/outbox`: nâng cấp nút kích hoạt tác vụ định kỳ thành **Kiểm tra vòng đời & cảnh báo hết hạn** gọi `POST /api/admin/jobs/document-lifecycle/run`, hiển thị thông báo kết quả rõ số hợp đồng/bảng giá chuyển trạng thái và số cảnh báo sắp hết hạn vừa phát hành.

---

## 4. Danh mục Màn hình Figma & Luồng Prototype Sprint 05

| STT | Mã khung Figma | Tên màn hình / Trạng thái | Tuyến ứng dụng |
| :---: | :---: | :--- | :--- |
| 1 | `S05-F01` | Danh sách Bảng giá dịch vụ (`1366×768`, 7 cột + sub-line người duyệt) | `/price-lists` |
| 2 | `S05-F02` | Tạo / Sửa Bảng giá (2 cột + bảng đơn giá `VND` + cảnh báo trùng hiệu lực `409`) | `/price-lists/new`, `/:id/edit` |
| 3 | `S05-F03` | Chi tiết Bảng giá (Timeline đa vòng + Lịch sử phiên bản `v1/v2` + Modal Gửi duyệt / Tạo phiên bản) | `/price-lists/:id` |
| 4 | `S05-F04` | Danh sách & Biểu mẫu Sản lượng thực tế (gợi ý dịch vụ từ bảng giá hiệu lực) | `/actual-volumes`, `/new` |
| 5 | `S05-F05` | Chi tiết Kỳ Sản lượng (Stepper 3 bước + Modal Mở khóa đặc biệt cho `Management`/`Admin`) | `/actual-volumes/:id` |
| 6 | `S05-F06` | Hồ sơ Khách hàng 360° (4 KPI thật + 3 tab Hợp đồng / Bảng giá / Sản lượng) | `/customers/:id` |
| 7 | `S05-F07` | Hộp duyệt đa chứng từ (`CONTRACT` + `PRICE_LIST`) & Sidebar tối ưu `Admin` (`~608px`) | `/approvals`, Global Shell |
