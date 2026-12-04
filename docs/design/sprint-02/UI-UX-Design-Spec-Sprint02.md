# Tài liệu Đặc tả Thiết kế Giao diện Người dùng (UI/UX Design Specification)
## Phạm vi: Sprint 02 — Đăng nhập JWT, Quản trị Người dùng, Khách hàng, Danh sách/Chi tiết/Chỉnh sửa Hợp đồng & Nhật ký Hệ thống (`PB-02` .. `PB-07`)

| Thuộc tính | Nội dung chi tiết |
| :--- | :--- |
| **Mã Product Backlog** | `PB-02`, `PB-03`, `PB-04`, `PB-05`, `PB-06`, `PB-07` |
| **Thuộc Sprint** | `Sprint 02` |
| **Mã công việc (Task)** | `TASK-26` - Thiết kế giao diện Figma (UI & Prototype) và tài liệu UI/UX Design Spec Sprint 02 |
| **Liên kết GitHub Issues** | Issues `#23..#28` (`PB-02..PB-07`), Issue `#35` (`TASK-26`) |
| **Người thực hiện** | Trần Ngọc Long (`LONGTRAN2700`) — UI/UX & Frontend |
| **Tài liệu nền tảng** | `docs/design/sprint-01/UI-UX-Design-Spec-PB01.md`, `docs/specs/sprint-02-spec.md` |

---

## 1. Hệ thống Design Tokens & Quy chuẩn Giao diện Thống nhất

Sprint 02 kế thừa 100% hệ thống Design Tokens đã thiết lập ở Sprint 01 để bảo đảm trải nghiệm đồng bộ xuyên suốt toàn hệ thống ABC Business Management:

- **Kiểu chữ & Lưới**: Font `Inter`, hệ lưới `8px`, `Input`/`Button` cao `40px` (`rounded-lg`), `Card`/`Modal` bo góc `12px` (`rounded-xl`).
- **Bảng màu chuẩn (WCAG AA)**:
  - Primary: `#1D4ED8` | Sidebar cố định `240px`: `#0F172A` | Header `64px`/`56px`: `#FFFFFF` | Viền: `#E2E8F0` | Nền trang: `#F8FAFC`.
  - Trạng thái nghiệp vụ:
    - `Draft` (Bản nháp): `bg-slate-100 text-slate-700`
    - `Submitted` (Đã gửi duyệt): `bg-amber-50 text-amber-800`
    - `UnderReview` (Đang rà soát): `bg-sky-50 text-sky-800`
    - `RevisionRequested` (Yêu cầu chỉnh sửa): `bg-rose-50 text-rose-700`
    - `Approved` (Đã phê duyệt): `bg-emerald-50 text-emerald-800`
    - `Active` (Đang hiệu lực / Hoạt động): `bg-green-50 text-green-800`
    - `Rejected` / `Locked` / `Inactive` (Từ chối / Đã khóa / Tạm ngưng): `bg-red-50 text-red-700` hoặc `bg-slate-100 text-slate-600`
    - `Expired` / `Cancelled` (Hết hiệu lực / Đã hủy): `bg-slate-200 text-slate-700`
- **Quy chuẩn trải nghiệm bắt buộc**:
  1. 100% ngôn ngữ nghiệp vụ tiếng Việt tự nhiên (không hiển thị mã quy tắc kỹ thuật hay mã quản lý dự án lên giao diện người dùng cuối).
  2. Tối ưu hiển thị gọn gàng ở Zoom `100%` trên màn hình laptop (`~680px–720px`), không để xảy ra thanh cuộn kép, chống gãy dòng ở Header/Tab/KPI (`whitespace-nowrap`).
  3. Tiêu đề cột bảng dùng chữ thường viết hoa đầu câu; cột tiền tệ căn phải (`text-right tabular-nums`), đơn vị thống nhất `VND`.
  4. Không đặt ô `<input disabled>` chiếm diện tích cho các mã hệ thống tự sinh (`Mã hợp đồng`, `Người tạo`, `Ngày tạo`); hiển thị dạng nhãn/badge gọn ở góc tiêu đề thẻ.
  5. Mọi biểu mẫu tạo/chỉnh sửa có lưu tạm tự động vào `sessionStorage`, cảnh báo `beforeunload` và hộp thoại xác nhận khi nhấn `Hủy` lúc đang có thay đổi chưa lưu.

---

## 2. Điều chỉnh Khung Ứng dụng (App Shell) theo Phân quyền RBAC (`PB-02`, `PB-03`)

### 2.1. Thanh bên (`Sidebar` — 240px, `#0F172A`)
- Hiển thị động phòng ban và mã viết tắt ở chân Sidebar theo người dùng đang đăng nhập (`Phòng Kinh doanh - KD`, `Phòng Khai thác - KT`, `Phòng Kế toán - KE`, `Phòng Pháp chế - PC`, `Ban Giám đốc - BGD`, `Quản trị hệ thống - QT`), sử dụng icon `Building2`.
- **Hiển thị menu theo vai trò**:
  - **Tổng quan công việc** (`/`): Toàn bộ 6 vai trò.
  - **Quản lý hợp đồng → Danh sách hợp đồng** (`/contracts`): Toàn bộ 6 vai trò.
  - **Quản lý hợp đồng → Tạo hợp đồng mới** (`/contracts/new`): Chỉ hiện với `Sales` và `Admin`.
  - **Khách hàng & Đối tác** (`/customers`): Toàn bộ 6 vai trò (nút *+ Thêm khách hàng*, *Chỉnh sửa*, *Tạm ngưng* chỉ hiện với `Sales` và `Admin`).
  - **Nhật ký hệ thống** (`/audit-logs`): Chỉ hiện với `Management` và `Admin`.
  - **Quản trị → Người dùng & Phân quyền** (`/admin/users`): Chỉ hiện với `Admin`.

### 2.2. Thanh đầu trang (`Header`)
- Breadcrumb tự động nhận diện đầy đủ các route mới (`/customers`, `/contracts`, `/contracts/:id`, `/contracts/:id/edit`, `/audit-logs`, `/admin/users`).
- Ô tìm kiếm nhanh ở giữa chuyển hướng sang `/contracts?search=<keyword>` khi nhấn `Enter`.
- Góc phải hiển thị avatar viết tắt tên, Họ tên đầy đủ, Vai trò + Mã nhân viên (lấy từ phiên JWT) kèm menu thả xuống gồm nút **Đăng xuất** (xóa token khỏi storage và điều hướng về `/login`).

---

## 3. Đặc tả Chi tiết 6 Màn hình Trọng tâm Sprint 02

### Màn hình 01 — Đăng nhập Hệ thống (`/login` — `PB-02`)
- **Bố cục**: Bố cục 2 cột đối xứng trên màn hình desktop (`grid-cols-12`):
  - Cột trái (`5/12`, nền `#0F172A`): Nhận diện thương hiệu **ABC LOGISTICS — Hệ thống Quản trị Kinh doanh**, tóm tắt ngắn gọn 3 giá trị vận hành (Quản lý vòng đời hợp đồng, Minh bạch phân quyền phòng ban, Truy vết lịch sử tập trung).
  - Cột phải (`7/12`, nền `#F8FAFC`): Thẻ Đăng nhập ở trung tâm (`max-w-md`, `rounded-xl`, `bg-white`, viền `#E2E8F0`).
- **Thành phần biểu mẫu**:
  - Ô **Tên đăng nhập hoặc Email** (`username`), ô **Mật khẩu** (`password`) có nút ẩn/hiện mật khẩu (`Eye` / `EyeOff`), nút chính **Đăng nhập** (`bg-[#1D4ED8]`, trạng thái loading khi đang gọi API).
- **4 trạng thái giao diện bắt buộc**:
  1. Mặc định (sẵn sàng nhập).
  2. Lỗi validation client (bỏ trống tên đăng nhập/mật khẩu).
  3. Lỗi từ máy chủ: hiển thị Alert đỏ (`401` sai thông tin đăng nhập; `403` tài khoản đang bị khóa).
  4. Cảnh báo hết phiên (`Alert` màu hổ phách `#D97706` khi tự động điều hướng từ lỗi `401 TOKEN_EXPIRED`: *"Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại để tiếp tục."*).

### Màn hình 02 — Quản trị Người dùng & Phân quyền (`/admin/users` — `PB-03`)
- **Quyền truy cập**: `ProtectedRoute` chỉ cho `Admin`; vai trò khác nhận màn hình từ chối truy cập gọn gàng kèm nút về Trang chủ.
- **Bố cục**:
  - Hàng tiêu đề: Tiêu đề trang + 3 thẻ thống kê nhỏ (*Tổng tài khoản*, *Đang hoạt động*, *Đang bị khóa*) + nút **`+ Thêm người dùng`**.
  - Thanh bộ lọc 1 hàng: Ô tìm kiếm (mã NV, tên đăng nhập, họ tên, email), dropdown lọc **Vai trò phòng ban** (6 vai trò), dropdown lọc **Trạng thái** (`Tất cả`, `Đang hoạt động`, `Đã khóa`).
  - Bảng dữ liệu có phân trang: `Mã nhân viên`, `Họ tên & Email`, `Tên đăng nhập`, `Vai trò & Phòng ban`, `Trạng thái`, `Thao tác` (*Chỉnh sửa*, *Khóa / Mở khóa*).
  - **Chặn tự khóa trên UI**: Dòng của chính tài khoản Admin đang đăng nhập gắn nhãn `Bạn` và vô hiệu hóa nút *Khóa* (kèm tooltip giải thích).
- **Modal Tạo / Chỉnh sửa Người dùng**:
  - Các trường: Mã nhân viên (`employeeCode`), Tên đăng nhập (`username` — khóa sửa khi ở chế độ Cập nhật), Họ và tên (`fullName`), Email (`email`), Vai trò (`role` — tự gợi ý tên phòng ban tương ứng), Phòng ban (`department`), Mật khẩu (`password` — bắt buộc khi tạo mới, tùy chọn đổi mật khẩu khi chỉnh sửa).
  - Xác nhận khóa/mở khóa tài khoản bằng Modal có ô nhập lý do/ghi chú để lưu vào `AuditLog`.

### Màn hình 03 — Quản lý Khách hàng & Đối tác (`/customers` — `PB-04`)
- **Bố cục**:
  - Hàng tiêu đề + 3 thẻ KPI (*Tổng khách hàng*, *Đang hoạt động*, *Tạm ngưng*) + nút **`+ Thêm khách hàng`** (chỉ hiện cho `Sales` và `Admin`).
  - Thanh bộ lọc: Ô tìm kiếm (mã KH, tên công ty, mã số thuế, người đại diện) + Tab lọc nhanh (`Tất cả`, `Đang hoạt động`, `Tạm ngưng`).
  - Bảng dữ liệu: `Mã khách hàng`, `Tên doanh nghiệp & Địa chỉ`, `Mã số thuế`, `Người đại diện & Liên hệ`, `Trạng thái`, `Thao tác` (*Xem*, *Chỉnh sửa*, *Tạm ngưng / Kích hoạt*).
- **Modal Tạo / Chỉnh sửa Khách hàng**:
  - Chia lưới 2 cột gọn gàng: Mã khách hàng (`KH-ABC-xxx`), Mã số thuế, Tên doanh nghiệp (full width), Người đại diện pháp luật (`legalRepresentative`), Người liên hệ (`contactPerson`), Email liên hệ, Số điện thoại, Địa chỉ trụ sở (full width).
  - Bắt lỗi trùng mã `409 CUSTOMER_CODE_EXISTS` hiển thị ngay dưới trường `Mã khách hàng`.
  - Xác nhận **Tạm ngưng khách hàng** bằng Modal cảnh báo rõ: *"Khách hàng sau khi tạm ngưng sẽ không thể chọn khi lập hoặc chỉnh sửa hợp đồng mới."*

### Màn hình 04 — Danh sách Hợp đồng (`/contracts` — `PB-05`) & Nâng cấp Trang chủ (`/`)
- **Trang Danh sách Hợp đồng (`/contracts`)**:
  - Thanh công cụ 1 dòng: Ô tìm kiếm từ khóa (`search`), bộ lọc Khách hàng (`customerId`), bộ lọc Trạng thái (`status`), nút xóa bộ lọc và nút **`+ Tạo hợp đồng mới`** (chỉ hiện cho `Sales`/`Admin`).
  - Bảng dữ liệu đầy đủ: `Mã hợp đồng` (liên kết xanh dẫn sang chi tiết), `Tên hợp đồng & Khách hàng`, `Hiệu lực`, `Giá trị (VND)` (`text-right tabular-nums`), `Trạng thái`, `Tệp`, `Cập nhật`, `Thao tác` (*Xem chi tiết*, *Chỉnh sửa* — chỉ hiện khi đúng vai trò và trạng thái là `Draft` hoặc `RevisionRequested`).
  - Thanh phân trang cuối bảng: hiển thị *"Hiển thị X–Y trong tổng số Z hợp đồng"*, chọn số dòng/trang (`10 / 20 / 50`), nút `Trước / Sau` và số trang.
  - **Trạng thái rỗng (Empty State)**: Icon minh họa + thông báo *"Không tìm thấy hợp đồng phù hợp với tiêu chí tìm kiếm."* + nút *Xóa bộ lọc* (hoặc *Tạo hợp đồng mới* nếu danh sách trống hoàn toàn).
- **Nâng cấp Trang chủ (`/`)**:
  - Thay thế hoàn toàn dữ liệu mẫu tĩnh của Sprint 01 bằng dữ liệu thật từ `GET /api/contracts` (tổng hợp KPI Bản nháp, Chờ duyệt, Đang hiệu lực, Tổng giá trị và bảng Hồ sơ hợp đồng gần đây có thể bấm trực tiếp sang Chi tiết hợp đồng).

### Màn hình 05 — Chi tiết Hợp đồng (`/contracts/:id`) & Chỉnh sửa Hợp đồng (`/contracts/:id/edit` — `PB-05`, `PB-06`)
- **Chi tiết Hợp đồng (`/contracts/:id`)**:
  - Bố cục 2 cột `lg:grid-cols-12` (`8/12` chính + `4/12` phụ `sticky top-6`):
    - **Cột chính (`8/12`)**: Tiêu đề kèm `Mã hợp đồng` + Badge trạng thái; Thẻ Thông tin thương mại (Khách hàng, MST, Người đại diện, Thời hạn hiệu lực, Giá trị VND); Thẻ Điều khoản thanh toán & Điều khoản dịch vụ; Thẻ Danh sách tệp đính kèm có nút **Tải xuống** gọi API download thật.
    - **Cột phụ (`4/12`)**: Nút hành động chính (**Chỉnh sửa hợp đồng** — chỉ bật cho `Sales`/`Admin` khi trạng thái là `Draft` hoặc `RevisionRequested`; nếu ở trạng thái khác hiển thị ghi chú rõ lý do bị khóa chỉnh sửa theo quy tắc nghiệp vụ); Thẻ Thông tin kiểm toán (`Người tạo`, `Thời điểm tạo`, `Người cập nhật gần nhất`, `Thời điểm cập nhật`).
- **Chỉnh sửa Hợp đồng (`/contracts/:id/edit`)**:
  - Kế thừa bố cục form của `CreateContractPage` để giữ tính nhất quán thao tác.
  - Mã hợp đồng và trạng thái hiện tại hiển thị dạng badge gọn trên tiêu đề thẻ (không dùng ô input bị khóa).
  - Nếu truy cập trực tiếp URL sửa của một hợp đồng không ở trạng thái `Draft` hoặc `RevisionRequested`: hiển thị Alert cảnh báo màu hổ phách/đỏ giải thích hợp đồng không thể chỉnh sửa và nút quay lại Chi tiết hợp đồng.
  - Hỗ trợ vừa sửa thông tin thương mại (`PUT /api/contracts/{id}`), vừa quản lý tệp đính kèm hiện có (xóa tệp qua `DELETE /api/contracts/{id}/attachments/{attachmentId}`) và tải thêm tệp mới bằng lại component `AttachmentDropzone`.
  - Hỗ trợ lưu tạm vào `sessionStorage` theo khóa riêng từng hợp đồng (`abc_edit_contract_draft_<id>`) + Modal xác nhận khi nhấn `Hủy`.

### Màn hình 06 — Nhật ký Hệ thống (`/audit-logs` — `PB-07`)
- **Quyền truy cập**: Chỉ `Management` và `Admin`.
- **Bố cục**:
  - Thanh lọc: Loại đối tượng (`Tất cả`, `Hợp đồng`, `Khách hàng`, `Người dùng`, `Đăng nhập`), Hành động (`Tạo mới`, `Cập nhật`, `Tải tệp`, `Xóa tệp`, `Đổi trạng thái`, `Đăng nhập`), Người thực hiện / Mã hồ sơ.
  - Bảng nhật ký chỉ đọc (không có nút sửa/xóa): `Thời điểm`, `Người thực hiện & Vai trò`, `Đối tượng & Mã hồ sơ`, `Hành động`, `Trạng thái (Trước → Sau)`, `Ghi chú`, nút **Xem chi tiết** mở Drawer/Modal so sánh dữ liệu trước và sau thay đổi (từ `oldValuesJson` & `newValuesJson`).

---

## 4. Lưu đồ Chuyển màn hình (Prototype Flow)

```mermaid
flowchart LR
    Login["/login<br/>Đăng nhập JWT"] -->|Thành công| Dashboard["/<br/>Tổng quan công việc"]
    Dashboard -->|Menu / CTA| Contracts["/contracts<br/>Danh sách Hợp đồng"]
    Dashboard -->|"+ Tạo hợp đồng mới"| CreateContract["/contracts/new<br/>Tạo hợp đồng"]
    Contracts -->|Chọn dòng| ContractDetail["/contracts/:id<br/>Chi tiết Hợp đồng"]
    ContractDetail -->|"Chỉnh sửa (Draft / RevisionRequested)"| EditContract["/contracts/:id/edit<br/>Chỉnh sửa Hợp đồng"]
    Dashboard -->|Menu| Customers["/customers<br/>Quản lý Khách hàng"]
    Dashboard -->|"Menu (Admin)"| Users["/admin/users<br/>Quản trị Người dùng"]
    Dashboard -->|"Menu (Management / Admin)"| AuditLogs["/audit-logs<br/>Nhật ký hệ thống"]
    Dashboard -->|401 Hết phiên / Đăng xuất| Login
```
