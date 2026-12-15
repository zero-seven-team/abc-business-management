# Tài liệu Đặc tả Thiết kế Giao diện Người dùng (UI/UX Design Specification)
## Phạm vi: Sprint 03 — Cấu hình Loại hồ sơ & Quy trình Phê duyệt Động 2 Tầng, Gửi duyệt & Phê duyệt Hợp đồng (`PB-08`, `PB-09`, `PB-10`)

| Thuộc tính | Nội dung chi tiết |
| :--- | :--- |
| **Mã Product Backlog** | `PB-08` (`#66`), `PB-09` (`#67`), `PB-10` (`#68`) |
| **Thuộc Sprint** | `Sprint 03` (Milestone `#3`) |
| **Mã công việc (Task)** | `TASK-44` — Thiết kế giao diện Figma (UI & Prototype) và tài liệu UI/UX Design Spec Sprint 03 |
| **Liên kết GitHub Issues** | Issues `#66..#68`, Issue `#76` (`TASK-44`) |
| **Người thực hiện** | Trần Ngọc Long (`LONGTRAN2700`) — UI/UX & Frontend |
| **Tài liệu nền tảng** | `docs/design/sprint-02/UI-UX-Design-Spec-Sprint02.md`, `docs/specs/sprint-03-spec.md` (`TASK-39`) |

---

## 1. Tinh chỉnh Hệ thống Thiết kế ERP (Hợp nhất vào `TASK-50`)

Sprint 03 kế thừa 100% hệ màu và bố cục cốt lõi của Sprint 01–02 (`#0F172A`, `#FFFFFF`, `#F8FAFC`, `#1D4ED8`, lưới `8px`, WCAG AA), đồng thời áp dụng chuẩn tinh chỉnh ERP Logistics trên toàn hệ thống:

- **Nhận diện thương hiệu & Kiểu chữ**:
  - Biểu trưng hình học đơn sắc riêng cho **ABC Logistics** (ba khối container ghép trục vận tải hướng tiến) thay cho biểu tượng hộp chung.
  - Phối cặp font **`Inter`** (giao diện tiếng Việt, ưu tiên trọng số `400`/`500`/`600` với `leading-snug` an toàn dấu tiếng Việt) cùng **`JetBrains Mono`** (`tabular-nums`) cho toàn bộ mã định danh (`HD-2026-xxx`, `KH-ABC-xxx`, `NV-KD-001`, `BGD-001`, MST), số tiền `VND` và mốc thời gian.
- **Tối ưu mật độ hiển thị chuẩn ERP**:
  - Gỡ bỏ các thẻ KPI trang trí trùng lặp trên trang danh mục (`Người dùng`, `Khách hàng`), chuyển bộ đếm thành tab lọc tương tác trực tiếp trên thanh công cụ bảng.
  - Bỏ định dạng đệm số `0` (`01`, `00`) trên số liệu thống kê; sử dụng chấm trạng thái ngữ nghĩa (`●`) kèm viền hairline trên `Badge`.
  - Mọi bảng dữ liệu ở độ phân giải laptop chuẩn (`1366×768`, Zoom `100%`) hiển thị gọn trong khung chứa, không tràn ngang che khuất cột `Thao tác`.

---

## 2. Mở rộng Khung Ứng dụng (App Shell & RBAC Navigation)

### 2.1. Thanh bên (`Sidebar` — 240px, `#0F172A`)
Bổ sung 2 mục điều hướng nghiệp vụ mới theo đúng phân quyền phòng ban:
- **Chờ tôi duyệt** (`/approvals`): Hiển thị cho toàn bộ vai trò có thể tham gia quy trình phê duyệt (`Legal`, `Management`, `Admin`, `Accounting`, `Operations`, `Sales` — hiển thị badge đếm số hồ sơ đang chờ chính người đăng nhập xử lý nếu `> 0`; không hiển thị số duyệt của người khác).
- **Quản trị → Loại hồ sơ & Quy trình duyệt** (`/admin/workflows`): Chỉ hiển thị với vai trò **`Admin`** (cùng nhóm với `Người dùng & Phân quyền`).

### 2.2. Thanh đầu trang (`Header`)
- Breadcrumb nhận diện 2 route mới:
  - `/approvals` → `Phê duyệt / Chờ tôi duyệt`
  - `/admin/workflows` → `Quản trị hệ thống / Loại hồ sơ & Quy trình duyệt`
- Bố cục responsive bảo toàn khoảng cách thoáng giữa Breadcrumb và cụm tài khoản bên phải kể cả ở độ rộng khung hẹp (`640px`).

---

## 3. Đặc tả Chi tiết Các Màn hình & Luồng Tương tác Sprint 03

### Màn hình 01 — Cấu hình Loại hồ sơ & Quy trình Phê duyệt Động (`/admin/workflows` — `PB-08`)
- **Quyền truy cập**: `ProtectedRoute` chỉ cho `Admin`.
- **Bố cục 2 phần rõ ràng (Above the fold ở Zoom `100%`)**:
  - **Thanh tiêu đề**: Tiêu đề `Loại hồ sơ & Quy trình duyệt` kèm bộ đếm loại hồ sơ + nút chính **`+ Tạo quy trình mới`**.
  - **Bố cục lưới 2 cột (`lg:grid-cols-12`)**:
    - **Cột trái (`4/12`, sticky)**: **Danh mục Loại hồ sơ (`DocumentType`)**
      - Hiển thị danh sách thẻ chọn gọn (`CONTRACT — Hợp đồng dịch vụ`, `ADDENDUM — Phụ lục hợp đồng`, `PRICE_LIST — Bảng giá dịch vụ`, `PAYMENT_STATEMENT — Bảng thanh toán`).
      - Mỗi dòng gồm: Mã tiền tố monospace (`HD`, `PL`, `BG`, `BTT`), tên loại hồ sơ, 2 nhãn nhỏ *Phê duyệt* / *Ký điện tử* và nút *Sửa cấu hình loại hồ sơ*.
      - Nút phụ **`+ Thêm loại hồ sơ`** ở cuối danh sách.
    - **Cột phải (`8/12`)**: **Danh sách Phiên bản Quy trình của Loại hồ sơ đang chọn**
      - Mỗi thẻ phiên bản hiển thị: Tên quy trình, mã phiên bản monospace (`v1`, `v2`), trạng thái `Đang áp dụng` (chấm xanh lục `#16A34A`) hoặc `Chưa kích hoạt`, nút **`Kích hoạt`** (với bản chưa chạy) và nút **`Chỉnh sửa`**.
      - **Sơ đồ chuỗi bước duyệt nằm ngang / dọc gọn gàng**:
        - `Bước 1` (`Rà soát pháp chế`) → vai trò `Pháp chế` · mặc định `NV-PC-001 | Phạm Minh Dũng` · *Cho phép đổi người duyệt*
        - `Bước 2` (`Phê duyệt Ban Giám đốc`) → vai trò `Ban Giám đốc` · mặc định `BGD-001 | Võ Hoàng Huy` · *Cho phép đổi người duyệt*
      - Ghi chú ngắn gọn đảm bảo nguyên tắc 2 tầng: thay đổi cấu hình chỉ áp dụng cho hồ sơ gửi duyệt mới, không làm sai lệch hồ sơ đang trong luồng duyệt.
- **Modal Tạo / Chỉnh sửa Quy trình Phê duyệt**:
  - Trường thông tin chung: Loại hồ sơ, Tên quy trình, Mô tả, Tùy chọn *Kích hoạt ngay sau khi lưu*.
  - **Trình thiết kế bước duyệt động (`Step Builder`)**:
    - Danh sách bước có thể **Thêm bước**, **Xóa bước**, **Di chuyển lên/xuống** (tự đánh lại số thứ tự `1..N`).
    - Mỗi dòng bước gồm: `Tên bước`, dropdown `Vai trò phòng ban` (6 vai trò chuẩn), dropdown `Người xử lý mặc định` (tự động lọc danh sách tài khoản `Active` thuộc đúng vai trò đã chọn!), checkbox `Cho phép chọn lại người xử lý khi gửi duyệt`.
    - Lưu tạm bản nháp vào `sessionStorage`, cảnh báo `beforeunload` và hộp thoại xác nhận khi nhấn `Hủy`.

### Màn hình 02 — Nâng cấp Chi tiết Hợp đồng (`/contracts/:id`) với Luồng Gửi duyệt & Nhân bản (`PB-09`, `PB-10`)
- **Cột chính (`8/12`)**:
  - Giữ nguyên khối *Thông tin thương mại & Khách hàng*, *Điều khoản*, *Tệp đính kèm*.
  - **Bổ sung khối Tiến độ & Lịch sử Phê duyệt** (hiển thị ngay khi hợp đồng đã từng gửi duyệt):
    - Thể hiện rõ từng vòng trình duyệt (nếu hợp đồng từng bị yêu cầu chỉnh sửa và gửi lại, vòng mới nhất hiện mặc định, vòng cũ có thể mở xem).
    - Danh sách các bước `1..N`: số bước monospace, tên bước, người được giao (`assigneeName`), trạng thái từng bước (`Đang chờ xử lý`, `Đã duyệt`, `Từ chối`, `Yêu cầu chỉnh sửa`, `Chưa tới lượt`, `Đã bỏ qua`), thời điểm xử lý và nhận xét/lý do.
- **Cột phụ (`4/12`, sticky) — Khối Thao tác Hồ sơ động theo trạng thái & ngữ cảnh**:
  1. **Khi hợp đồng ở `Draft` hoặc `RevisionRequested` (với `Sales` / `Admin`)**:
     - Nút **`Gửi duyệt hợp đồng`** (Primary `#1D4ED8`) + nút **`Chỉnh sửa hợp đồng`** (Secondary).
     - **Kiểm tra sớm trên UI (`CTR-02`)**: nếu hợp đồng chưa có tệp đính kèm nào, hiển thị cảnh báo màu hổ phách gọn nhắc *"Cần tải lên ít nhất 1 tệp đính kèm trước khi gửi duyệt"* và vô hiệu hóa nút Gửi duyệt (Backend vẫn kiểm tra độc lập `422 CONTRACT_ATTACHMENT_REQUIRED`).
  2. **Khi hợp đồng ở `Submitted` hoặc `UnderReview`**:
     - **Nếu chính người đang đăng nhập là `AssigneeUserId` của bước hiện tại (`canCurrentUserAct === true`)**: hiển thị nổi bật cụm 3 nút hành động phê duyệt:
       - **`Phê duyệt`** (Primary `#16A34A` / `#1D4ED8`)
       - **`Yêu cầu chỉnh sửa`** (Outline màu hổ phách `#D97706`)
       - **`Từ chối`** (Outline màu đỏ `#DC2626`)
     - **Nếu người đăng nhập KHÔNG phải người được giao bước hiện tại (kể cả Ban Giám đốc khác cùng vai trò — `APR-01`)**: **ẩn hoàn toàn** 3 nút xử lý và hiển thị nhãn thông tin rõ ràng: *"Đang chờ `BGD-001 | Võ Hoàng Huy` xử lý tại Bước 2 — Phê duyệt Ban Giám đốc"*.
  3. **Khi hợp đồng ở `Rejected` (với `Sales` / `Admin` — `CTR-04`)**:
     - Ẩn hoàn toàn nút *Chỉnh sửa* và *Gửi duyệt*.
     - Hiển thị hộp thông báo lý do từ chối từ bước bị từ chối kèm nút **`Tạo bản nháp mới từ hợp đồng này`** (gọi `POST /api/contracts/{id}/clone` và chuyển sang màn hình hợp đồng bản nháp mới).
  4. **Khi hợp đồng ở `Approved`**:
     - Hiển thị trạng thái hoàn tất phê duyệt nội bộ cùng thông tin người duyệt bước cuối và thời điểm duyệt.

- **Modal Xác nhận Gửi duyệt Hợp đồng (`PB-09`)**:
  - Tự động tải quy trình đang kích hoạt của `CONTRACT` để hiển thị trước danh sách các bước duyệt (`Bước 1: Rà soát pháp chế`, `Bước 2: Phê duyệt Ban Giám đốc`).
  - Với bước có `allowReassign = true`, cho phép người gửi chọn cụ thể tài khoản `Active` cùng vai trò (VD: chọn `BGD-001 | Võ Hoàng Huy` hoặc `BGD-002 | Nguyễn Thị Lan`).
  - Ô `Ghi chú trình duyệt` (tùy chọn).
  - **Chống double-submit phía client**: tạo sẵn 1 `Idempotency-Key` (UUID v4) cho mỗi lần mở modal, khóa ngay nút gửi (`disabled` + spinner) khi request đang chạy và truyền kèm header `Idempotency-Key`.

### Màn hình 03 — Hộp việc Chờ tôi duyệt (`/approvals` — `PB-10`)
- **Mục tiêu**: Gom toàn bộ hồ sơ đang chờ chính người đăng nhập xử lý vào một bảng tác vụ tập trung, sẵn sàng dùng chung cho Hợp đồng, Bảng giá, Bảng thanh toán và Phụ lục ở các Sprint sau.
- **Bố cục**:
  - Tiêu đề `Chờ tôi duyệt` kèm tổng số hồ sơ chờ xử lý monospace (`tabular-nums`).
  - Thanh công cụ 1 dòng: Ô tìm kiếm (mã hồ sơ, tên hợp đồng, khách hàng), bộ lọc `Loại hồ sơ` (`Tất cả`, `Hợp đồng dịch vụ`...).
  - Bảng dữ liệu vừa khung `1366×768`:
    - `Mã hồ sơ` (monospace xanh, click mở chi tiết)
    - `Tên hồ sơ & Khách hàng`
    - `Bước hiện tại` (VD: `Bước 2/2 · Phê duyệt Ban Giám đốc`)
    - `Người gửi & Thời gian`
    - `Giá trị (VND)` (căn phải `tabular-nums`)
    - `Thao tác`: **`Xem & Xử lý`** (mở chi tiết hoặc mở nhanh Modal phê duyệt).
  - **Trạng thái rỗng**: *"Hiện không có hồ sơ nào đang chờ bạn phê duyệt."*

### Màn hình 04 — Modal Phê duyệt / Từ chối / Yêu cầu chỉnh sửa (`PB-10`)
- Dùng chung cho cả `/approvals` và `/contracts/:id`:
  - **Phê duyệt (`Approve`)**: Tiêu đề rõ tên bước & mã hợp đồng, ô `Nhận xét` (tùy chọn), nút xác nhận **`Xác nhận phê duyệt`**.
  - **Yêu cầu chỉnh sửa (`RequestRevision`)**: Cảnh báo màu hổ phách nêu rõ hồ sơ sẽ trả về cho Kinh doanh chỉnh sửa và gửi duyệt lại; ô `Nội dung yêu cầu chỉnh sửa` **bắt buộc** (`>= 5` ký tự, hiện lỗi validation đỏ nếu bỏ trống — `APR-03`).
  - **Từ chối (`Reject`)**: Cảnh báo màu đỏ nêu rõ hồ sơ sẽ kết thúc ở trạng thái *Từ chối* và không thể sửa hay gửi duyệt lại trực tiếp; ô `Lý do từ chối` **bắt buộc** (`>= 5` ký tự — `APR-03`).
  - **Xử lý xung đột (`409` / `403`)**: Nếu nhận `409 APPROVAL_STEP_NOT_ACTIONABLE` hoặc `409 CONCURRENCY_CONFLICT` (do thao tác đồng thời), hiển thị `Alert` rõ ràng và tự tải lại trạng thái mới nhất của hồ sơ.

---

## 4. Nâng cấp Trang chủ (`DashboardPage`) cho Sprint 03

- Dải KPI liền khối 4 chỉ số hiển thị thêm ngữ cảnh phê duyệt:
  - *Tổng số hợp đồng* | *Đang soạn thảo / Cần sửa* | *Chờ tôi duyệt* (liên kết trực tiếp sang `/approvals`) | *Đã duyệt & hiệu lực*.
- Cột phải (`4/12`, sticky): cập nhật tab `Cần xử lý` hiển thị ưu tiên các hồ sơ đang **Chờ tôi duyệt** (với vai trò Pháp chế / Ban Giám đốc) hoặc hồ sơ **Bản nháp / Yêu cầu chỉnh sửa** (với vai trò Kinh doanh).
