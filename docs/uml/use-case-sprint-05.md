# Mô hình hóa Use Case UML & Đặc tả Kịch bản Nghiệp vụ
## Phạm vi: Sprint 05 — Bảng giá Dịch vụ, Sản lượng Thực tế, Khách hàng 360° & Cảnh báo Sắp hết hạn (`PB-16`, `PB-17`, `PB-18`, `PB-19`, `PB-20`, `PB-28`)

| Thuộc tính | Nội dung chi tiết |
| :--- | :--- |
| **Mã Product Backlog** | `PB-16` (`#149`), `PB-17` (`#150`), `PB-18` (`#151`), `PB-19` (`#152`), `PB-20` (`#153`), `PB-28` (`#154`) |
| **Thuộc Sprint** | `Sprint 05` (Milestone `#5`) |
| **Mã công việc (Task)** | `TASK-76` — Thiết kế sơ đồ Use Case UML (Mermaid + PlantUML) và đặc tả `UC-25`..`UC-32` Sprint 05 |
| **Liên kết GitHub Issues** | Issues `#149`..`#154`, Issue `#157` (`TASK-76`) |
| **Người thực hiện** | Nguyễn Khả Như (`KN12345N`) — Phân tích Nghiệp vụ (BA) |
| **Tài liệu tham chiếu** | `docs/specs/sprint-05-spec.md` (`TASK-75`), `docs/uml/use-case-sprint-04.md` |

---

## 1. Tác nhân (Actors) và Danh sách Use Case Sprint 05

### 1.1. Danh sách Tác nhân
| STT | Tác nhân | Mã vai trò / Loại | Phạm vi tham gia trong Sprint 05 |
| :---: | :--- | :---: | :--- |
| 1 | **Nhân viên (Tổng quát)** | Toàn bộ 6 vai trò (`Sales`, `Operations`, `Accounting`, `Legal`, `Management`, `Admin`) | Tra cứu danh sách/chi tiết Bảng giá, Sản lượng thực tế và hồ sơ Khách hàng 360° (`/customers/:id`); nhận cảnh báo sắp hết hạn theo phân quyền. |
| 2 | **Nhân viên Kinh doanh** | `Sales` | Tạo, chỉnh sửa (kể cả khi `Rejected` theo `PRC-06`), xóa nháp, gửi duyệt và tạo phiên bản mới (`PRC-04`) cho Bảng giá dịch vụ; nhận cảnh báo hợp đồng/bảng giá sắp hết hạn (`PB-28`). |
| 3 | **Nhân viên Khai thác** | `Operations` | Ghi nhận, chỉnh sửa/xóa bản nháp Sản lượng thực tế theo hợp đồng `Active` và kỳ `YYYY-MM`; thực hiện đối soát và khóa kỳ sản lượng (`PAY-02`); nhận thông báo khi kỳ bị mở khóa. |
| 4 | **Nhân viên Kế toán** | `Accounting` | Thẩm định Bước 1 trong quy trình phê duyệt Bảng giá (`PRICE_LIST`); tham gia đối soát (`Reconcile`) và mở lại nháp (`Reopen Draft`) sản lượng trước khi khóa kỳ. |
| 5 | **Ban Giám đốc** | `Management` | Phê duyệt Bước 2 Bảng giá; khóa kỳ hoặc thực hiện **mở khóa đặc biệt** kỳ sản lượng đã khóa có bắt buộc lý do ≥ 10 ký tự (`PB-19`); nhận cảnh báo hợp đồng/bảng giá sắp hết hạn. |
| 6 | **Quản trị Hệ thống** | `Admin` | Toàn quyền hỗ trợ nghiệp vụ (Bảng giá, Sản lượng, Mở khóa đặc biệt); kích hoạt thủ công tác vụ kiểm tra vòng đời & cảnh báo sắp hết hạn (`POST /api/admin/jobs/document-lifecycle/run`). |
| 7 | **Tác vụ nền Vòng đời & Cảnh báo** | `System Worker` (`ContractLifecycleBackgroundService` → `IDocumentLifecycleService`) | Chạy định kỳ theo lịch Việt Nam (`UTC+7`) để tự động chuyển Bảng giá `Approved → Effective` (kèm `Superseded` bản cũ), `Expired` và quét phát cảnh báo sắp hết hạn `30/15/7` ngày qua Outbox chống trùng lặp. |

### 1.2. Danh sách Use Case Sprint 05 (`UC-25` .. `UC-32`)
| Mã UC | Tên Use Case | Liên kết PB | Quan hệ UML |
| :---: | :--- | :---: | :--- |
| **UC-25** | Tạo, chỉnh sửa và xóa bản nháp Bảng giá dịch vụ (`PRC-01`, `PRC-02`, `PRC-03`, `PRC-05`) | `PB-16`, `PB-17` | `<<include>>` UC-02, UC-10 |
| **UC-26** | Trình duyệt và phê duyệt động Bảng giá, xử lý sửa/gửi lại khi `Rejected` (`PRC-06`) | `PB-17` | `<<include>>` UC-02, UC-10, UC-19, UC-22 |
| **UC-27** | Tạo phiên bản Bảng giá mới & tự động chuyển `Superseded` / `Expired` (`PRC-04`) | `PB-17` | `<<include>>` UC-02, UC-10, UC-25 |
| **UC-28** | Ghi nhận, chỉnh sửa và xóa bản nháp Sản lượng thực tế theo kỳ (`PB-18`) | `PB-18` | `<<include>>` UC-02, UC-10 |
| **UC-29** | Đối soát và khóa kỳ Sản lượng thực tế (`Draft → Reconciled → Locked`, `PAY-02`) | `PB-19` | `<<include>>` UC-02, UC-10 |
| **UC-30** | Mở khóa đặc biệt kỳ Sản lượng đã khóa có bắt buộc lý do (`Management`/`Admin`) | `PB-19` | `<<include>>` UC-02, UC-10, UC-22 |
| **UC-31** | Tra cứu Hồ sơ Khách hàng 360° (Hợp đồng, Bảng giá & Sản lượng phát sinh) | `PB-20` | `<<include>>` UC-02 |
| **UC-32** | Quét và phát cảnh báo tự động Hợp đồng & Bảng giá sắp hết hạn (`30/15/7` ngày) | `PB-28` | `<<include>>` UC-21, UC-22 |

---

## 2. Sơ đồ Use Case Tổng thể Sprint 05

### 2.1. Biểu diễn trực quan (Mermaid Flowchart)

```mermaid
flowchart LR
    Employee(["Nhân viên<br/>(6 phòng ban)"])
    Sales(["Nhân viên Kinh doanh<br/>(Sales)"])
    Ops(["Nhân viên Khai thác<br/>(Operations)"])
    Acc(["Nhân viên Kế toán<br/>(Accounting)"])
    Mgmt(["Ban Giám đốc<br/>(Management)"])
    Admin(["Quản trị Hệ thống<br/>(Admin)"])
    Worker(["Tác vụ nền Vòng đời<br/>(System Worker UTC+7)"])

    subgraph SYS["ABC Business Management — Phạm vi Sprint 05"]
        direction TB
        UC25(("UC-25<br/>Tạo / Sửa / Xóa nháp<br/>Bảng giá PRC-01..03"))
        UC26(("UC-26<br/>Trình duyệt & Duyệt động<br/>Bảng giá PRC-06"))
        UC27(("UC-27<br/>Tạo phiên bản mới &<br/>Superseded / Expired PRC-04"))
        UC28(("UC-28<br/>Ghi nhận & Sửa nháp<br/>Sản lượng thực tế"))
        UC29(("UC-29<br/>Đối soát & Khóa kỳ<br/>Sản lượng PAY-02"))
        UC30(("UC-30<br/>Mở khóa đặc biệt<br/>kỳ Sản lượng"))
        UC31(("UC-31<br/>Tra cứu Hồ sơ<br/>Khách hàng 360°"))
        UC32(("UC-32<br/>Cảnh báo tự động<br/>sắp hết hạn 30/15/7d"))
        UC10(("UC-10<br/>Ghi Audit Log<br/>Append-Only"))
        UC22(("UC-22<br/>Chuyển phát Outbox<br/>& Thông báo"))
    end

    Sales --> UC25
    Sales --> UC26
    Sales --> UC27
    Acc --> UC26
    Acc --> UC29
    Mgmt --> UC26
    Mgmt --> UC29
    Mgmt --> UC30
    Ops --> UC28
    Ops --> UC29
    Admin --> UC25
    Admin --> UC28
    Admin --> UC30
    Admin --> UC32
    Employee --> UC31
    Worker --> UC27
    Worker --> UC32

    UC25 -. "<<include>>" .-> UC10
    UC26 -. "<<include>>" .-> UC22
    UC27 -. "<<include>>" .-> UC10
    UC28 -. "<<include>>" .-> UC10
    UC29 -. "<<include>>" .-> UC10
    UC30 -. "<<include>>" .-> UC10
    UC30 -. "<<include>>" .-> UC22
    UC32 -. "<<include>>" .-> UC22
```

### 2.2. Mã nguồn UML Chuẩn (PlantUML)

```plantuml
@startuml
left to right direction
skinparam packageStyle rectangle

actor "Nhân viên (6 vai trò)" as Employee
actor "Kinh doanh (Sales)" as Sales
actor "Khai thác (Operations)" as Ops
actor "Kế toán (Accounting)" as Acc
actor "Ban Giám đốc (Management)" as Mgmt
actor "Quản trị (Admin)" as Admin
actor "Tác vụ nền (UTC+7)" as Worker

rectangle "ABC Business Management — Sprint 05" {
  usecase "UC-25: Tạo/Sửa/Xóa nháp Bảng giá (PRC-01..03, 05)" as UC25
  usecase "UC-26: Trình duyệt & Phê duyệt động Bảng giá (PRC-06)" as UC26
  usecase "UC-27: Quản lý phiên bản & Tự động Superseded/Expired (PRC-04)" as UC27
  usecase "UC-28: Ghi nhận & Sửa Sản lượng thực tế (PB-18)" as UC28
  usecase "UC-29: Đối soát & Khóa kỳ Sản lượng (PAY-02)" as UC29
  usecase "UC-30: Mở khóa đặc biệt kỳ Sản lượng (Management/Admin)" as UC30
  usecase "UC-31: Tra cứu Hồ sơ Khách hàng 360° (PB-20)" as UC31
  usecase "UC-32: Quét & Cảnh báo hết hạn 30/15/7 ngày (PB-28)" as UC32
  usecase "UC-10: Ghi Nhật ký Kiểm toán" as UC10
  usecase "UC-22: Outbox & Thông báo bất đồng bộ" as UC22
}

Sales --> UC25
Sales --> UC26
Sales --> UC27
Acc --> UC26
Acc --> UC29
Mgmt --> UC26
Mgmt --> UC29
Mgmt --> UC30
Ops --> UC28
Ops --> UC29
Admin --> UC25
Admin --> UC28
Admin --> UC30
Admin --> UC32
Employee --> UC31
Worker --> UC27
Worker --> UC32

UC25 ..> UC10 : <<include>>
UC26 ..> UC22 : <<include>>
UC27 ..> UC10 : <<include>>
UC28 ..> UC10 : <<include>>
UC29 ..> UC10 : <<include>>
UC30 ..> UC10 : <<include>>
UC30 ..> UC22 : <<include>>
UC32 ..> UC22 : <<include>>
@enduml
```

---

## 3. Đặc tả Chi tiết Các Use Case (`UC-25` .. `UC-32`)

### 3.1. `UC-25` — Tạo, chỉnh sửa và xóa bản nháp Bảng giá dịch vụ
- **Tác nhân chính**: `Sales`, `Admin`.
- **Tiền điều kiện**: Người dùng đã đăng nhập; khách hàng ở trạng thái `Active`; nếu phạm vi `Contract` thì hợp đồng phải thuộc khách hàng đó và ở trạng thái `Approved` hoặc `Active`.
- **Luồng chính**:
  1. Người dùng mở `/price-lists/new`, chọn phạm vi (`Contract` hoặc `Customer`), chọn khách hàng/hợp đồng, chọn nhóm dịch vụ (`CONTAINER_OPS`, `TRANSPORT`, `WAREHOUSING`, `HANDLING`), nhập hiệu lực `validFrom..validTo` và các dòng hạng mục đơn giá (đơn vị `VND`, thuế VAT).
  2. Hệ thống kiểm tra `PRC-01`, `PRC-02`, không trùng `serviceCode`, khóa `pg_advisory_xact_lock` kiểm chống chồng lấn `PRC-03` với bảng giá độc lập khác đang `Effective`/`Approved`.
  3. Hệ thống cấp mã tự động `BG-YYYY-NNN` từ `document_code_sequences`, lưu bản ghi `Draft` (`versionNumber = 1`, `rootPriceListId = id`) và ghi `AuditLog` (`CREATE`).
  4. Khi còn ở trạng thái `Draft`, `RevisionRequested` hoặc `Rejected` (và `isReferencedByBilling == false`), người dùng có thể cập nhật nội dung (`PUT`); riêng bản `Draft` chưa trình duyệt được phép xóa (`DELETE`).
- **Luồng ngoại lệ**:
  - `E1`: Chồng khoảng thời gian hiệu lực với bảng giá độc lập khác → trả `409 PRICE_LIST_OVERLAP_CONFLICT`.
  - `E2`: Bảng giá đã tham chiếu tính phí (`isReferencedByBilling == true`) → trả `422 PRICE_LIST_BILLING_LOCKED`, hướng dẫn tạo phiên bản mới.
  - `E3`: Vai trò khác `Sales`/`Admin` gọi ghi → trả `403 Forbidden`.

### 3.2. `UC-26` — Trình duyệt và phê duyệt động Bảng giá (`PRC-06`)
- **Tác nhân chính**: `Sales` / `Admin` (gửi duyệt); `Accounting` / `Management` (người duyệt theo cấu hình quy trình `PRICE_LIST`).
- **Luồng chính**:
  1. Người gửi mở chi tiết bảng giá `Draft`, `RevisionRequested` hoặc `Rejected`, bấm **Gửi duyệt**, xem/chọn người duyệt từng bước và gửi kèm header `Idempotency-Key`.
  2. `WorkflowEngineService` gọi `PriceListDocumentApprovalHandler.ValidateForSubmitAsync`, kiểm tra `PRC-01..03`, sinh `WorkflowInstance`, chuyển trạng thái sang `Submitted` và đẩy sự kiện `workflow.submitted` vào Outbox.
  3. Người duyệt Bước 1 (`Accounting`) và Bước 2 (`Management`) mở `/approvals` xử lý theo đúng `APR-01..05`.
  4. Khi duyệt bước cuối: nếu `validFrom <= todayVN <= validTo`, bảng giá chuyển thẳng `Effective` (tự động hạ bản cũ cùng chuỗi sang `Superseded` và cắt gọn `v1.valid_to` nếu cần); nếu `validFrom > todayVN`, chuyển sang `Approved`. Phát duy nhất 1 sự kiện `workflow.approved`.
- **Luồng thay thế (`PRC-06`)**:
  - Nếu bị `Reject`, bảng giá chuyển `Rejected`; Phòng Kinh doanh mở lại bảng giá, bấm **Chỉnh sửa** (`PUT` tự đưa `Rejected → Draft`), điều chỉnh đơn giá và bấm **Gửi duyệt** cho Vòng duyệt mới; `<ApprovalProgressTimeline />` lưu giữ đầy đủ lịch sử cả Vòng 1 và Vòng 2.

### 3.3. `UC-27` — Tạo phiên bản Bảng giá mới & Tự động `Superseded` / `Expired` (`PRC-04`)
- **Tác nhân chính**: `Sales` / `Admin` (tạo phiên bản); `System Worker` (tự động kích hoạt & hết hạn).
- **Luồng chính**:
  1. Trên bảng giá đang `Effective` / `Approved` / `Expired` / `Superseded`, người dùng bấm **Tạo phiên bản mới**.
  2. Hệ thống kiểm tra chuỗi `root_price_list_id` không có phiên bản mở nào khác (`409 PRICE_LIST_OPEN_VERSION_EXISTS`), sao chép sang bản `Draft` `versionNumber + 1` với `isReferencedByBilling = false`, ghi `AuditLog` (`CREATE_VERSION`).
  3. Khi phiên bản mới chuyển sang `Effective` (ngay khi duyệt xong hoặc qua `IDocumentLifecycleService` vào ngày `validFrom`): hệ thống hạ bản cũ cùng chuỗi bằng `ExecuteUpdateAsync` sang `Superseded` (đồng thời cắt gọn `v1.valid_to = v2.valid_from - 1` nếu `v2.valid_from > v1.valid_from`) trước khi kích hoạt `v2`.
  4. Khi quá `validTo < todayVN`, tác vụ nền tự động chuyển bảng giá sang `Expired`, ghi `AuditLog` (`AUTO_EXPIRE`) và phát sự kiện `price_list.expired`.

### 3.4. `UC-28` — Ghi nhận, chỉnh sửa và xóa bản nháp Sản lượng thực tế
- **Tác nhân chính**: `Operations`, `Admin`.
- **Luồng chính**:
  1. Người dùng mở `/actual-volumes/new`, chọn Hợp đồng `Active` và kỳ vận hành `YYYY-MM`; hệ thống tự gợi ý khoảng ngày `[periodFrom, periodTo]` giao với hiệu lực hợp đồng và danh mục dịch vụ từ Bảng giá `Effective` (`Contract > Customer`).
  2. Người dùng nhập các dòng sản lượng thực tế (`quantity > 0`, chứng từ tham chiếu, ngày phát sinh).
  3. Hệ thống kiểm tra duy nhất `(contractId, billingPeriod)`, cấp mã `SL-YYYY-NNN`, lưu bản ghi `Draft` và ghi `AuditLog` (`CREATE`).
  4. Khi còn ở trạng thái `Draft`, người dùng được phép cập nhật hoặc xóa bản ghi.

### 3.5. `UC-29` — Đối soát và khóa kỳ Sản lượng thực tế (`PAY-02`)
- **Tác nhân chính**: `Operations`, `Accounting`, `Management`, `Admin`.
- **Luồng chính**:
  1. Phòng Khai thác hoặc Kế toán kiểm tra số liệu sản lượng và bấm **Xác nhận đối soát** (`Draft → Reconciled`, ghi `AuditLog` `RECONCILE`). Nếu phát hiện sai sót trước khi khóa kỳ, có thể bấm **Mở lại bản nháp** kèm lý do (`Reconciled → Draft`).
  2. `Operations`, `Management` hoặc `Admin` bấm **Khóa kỳ sản lượng** (`Reconciled → Locked`, khóa hàng `FOR UPDATE` + kiểm `row_version`, ghi `AuditLog` `LOCK_PERIOD`).
  3. Sau khi khóa kỳ, mọi yêu cầu chỉnh sửa/xóa trực tiếp đều bị chặn (`422 VOLUME_PERIOD_LOCKED`), sẵn sàng làm dữ liệu đầu vào hợp lệ cho lập bảng thanh toán (`PAY-02`).

### 3.6. `UC-30` — Mở khóa đặc biệt kỳ Sản lượng đã khóa
- **Tác nhân chính**: `Management`, `Admin`.
- **Luồng chính**:
  1. Trên chi tiết bản ghi sản lượng ở trạng thái `Locked`, người dùng có vai trò `Management` hoặc `Admin` bấm **Mở khóa kỳ sản lượng**.
  2. Nhập lý do mở khóa bắt buộc tối thiểu 10 ký tự và xác nhận.
  3. Hệ thống kiểm tra `isBilled == false`, chuyển trạng thái `Locked → Draft`, đặt lại `lockedBy/At = null` và `reconciledBy/At = null`, lưu vết `unlockedBy/At/Reason`, tăng `unlockCount`, ghi `AuditLog` (`UNLOCK_PERIOD`) và đẩy sự kiện `actual_volume.unlocked` vào Outbox gửi thông báo cho người tạo ở Phòng Khai thác.
- **Luồng ngoại lệ**: Vai trò `Sales`/`Operations`/`Accounting`/`Legal` bị chặn `403 Forbidden`; lý do `< 10` ký tự trả `422 VOLUME_UNLOCK_REASON_REQUIRED`; kỳ đã lập bảng thanh toán trả `422 VOLUME_ALREADY_BILLED`.

### 3.7. `UC-31` — Tra cứu Hồ sơ Khách hàng 360°
- **Tác nhân chính**: Toàn bộ 6 vai trò phòng ban.
- **Luồng chính**:
  1. Từ danh sách `/customers`, người dùng chọn một khách hàng để mở `/customers/:id`.
  2. Hệ thống tải thông tin chi tiết khách hàng và 4 chỉ số KPI tổng hợp thật từ `GET /api/customers/{id}/overview`.
  3. Người dùng chuyển đổi giữa 3 tab **Hợp đồng**, **Bảng giá** và **Sản lượng thực tế**, lọc theo trạng thái và bấm trực tiếp sang trang chi tiết hồ sơ tương ứng (hoặc tạo mới hợp đồng/bảng giá nếu thuộc vai trò `Sales`/`Admin`).

### 3.8. `UC-32` — Quét và phát cảnh báo tự động Hợp đồng & Bảng giá sắp hết hạn (`30/15/7` ngày)
- **Tác nhân chính**: `System Worker` (`IDocumentLifecycleService`), `Admin` (chạy thủ công trên `/admin/outbox`).
- **Luồng chính**:
  1. Tác vụ lấy khóa `pg_try_advisory_xact_lock`, xác định ngày hiện tại theo múi giờ Việt Nam `UTC+7`.
  2. Sau khi cập nhật trạng thái vòng đời Hợp đồng và Bảng giá, `ExpiryAlertScanner` quét toàn bộ Hợp đồng `Active` và Bảng giá `Effective` có số ngày còn lại trong khoảng `0..30` ngày, ánh xạ đúng 1 mốc (`30d` / `15d` / `7d`).
  3. Gom danh sách khóa `exp-alert:{TYPE}:{id}:{endDate}:{bucket}d`, truy vấn batch lọc bỏ toàn bộ khóa đã tồn tại trong `outbox_events`, chỉ ghi các cảnh báo mới chưa từng phát hành.
  4. `OutboxProcessor` chuyển phát qua `DocumentLifecycleNotificationOutboxEventHandler` tạo thông báo cá nhân (chống trùng `dedup_key`) cho người phụ trách Kinh doanh và các tài khoản `Management` đang hoạt động.
