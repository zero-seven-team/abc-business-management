# Mô hình hóa Use Case UML & Đặc tả Kịch bản Nghiệp vụ
## Phạm vi: Sprint 02 — Xác thực, Phân quyền, Quản lý Khách hàng, Danh sách/Chỉnh sửa Hợp đồng & Nhật ký Truy vết (`PB-02` .. `PB-07`)

| Thuộc tính | Nội dung chi tiết |
| :--- | :--- |
| **Mã Product Backlog** | `PB-02`, `PB-03`, `PB-04`, `PB-05`, `PB-06`, `PB-07` |
| **Thuộc Sprint** | `Sprint 02` |
| **Mã công việc (Task)** | `TASK-22` - Vẽ sơ đồ Use Case tổng hợp và đặc tả Use Case Sprint 02 |
| **Liên kết GitHub Issues** | Issues `#23..#28` (`PB-02..PB-07`), Issue `#31` (`TASK-22`) |
| **Người thực hiện** | Nguyễn Khả Như (`KN12345N`) — Phân tích nghiệp vụ (BA) |
| **Tài liệu tham chiếu** | `docs/specs/sprint-02-spec.md` (`TASK-21`), `docs/uml/use-case-PB01.md` |

---

## 1. Tác nhân (Actors) và Danh sách Use Case Sprint 02

### 1.1. Danh sách Tác nhân
| STT | Tác nhân | Mã vai trò | Phạm vi tham gia trong Sprint 02 |
| :---: | :--- | :---: | :--- |
| 1 | **Nhân viên (Tổng quát)** | Toàn bộ 6 vai trò | Đăng nhập hệ thống, xem thông tin phiên, tra cứu danh sách & chi tiết hợp đồng, xem danh mục khách hàng. |
| 2 | **Nhân viên Kinh doanh** | `Sales` | Tạo, cập nhật, tạm ngưng/kích hoạt khách hàng; tạo và chỉnh sửa hợp đồng ở trạng thái `Draft`/`RevisionRequested` (kèm quản lý tệp đính kèm). |
| 3 | **Quản trị Hệ thống** | `Admin` | Quản lý tài khoản người dùng (tạo, sửa, gán vai trò phòng ban, khóa/mở khóa); toàn quyền vận hành danh mục và tra cứu nhật ký hệ thống. |
| 4 | **Ban Giám đốc / Quản lý** | `Management` | Tra cứu danh sách/chi tiết hợp đồng và xem nhật ký truy vết thao tác (`audit_logs`). |
| 5 | **Phòng Khai thác / Kế toán / Pháp chế** | `Operations`, `Accounting`, `Legal` | Đăng nhập, xem danh sách & chi tiết hợp đồng, tải tệp đính kèm (bị chặn thao tác ghi trên hợp đồng/khách hàng/người dùng theo RBAC). |

### 1.2. Danh sách Use Case Sprint 02
| Mã UC | Tên Use Case | Liên kết PB | Quan hệ UML |
| :---: | :--- | :---: | :--- |
| **UC-02** | Đăng nhập hệ thống bằng tài khoản & nhận JWT | `PB-02` | Use Case nền tảng |
| **UC-03** | Quản lý người dùng & phân quyền vai trò phòng ban | `PB-03` | `<<include>>` UC-02, UC-10 |
| **UC-04** | Khóa / Mở khóa tài khoản người dùng | `PB-03` | `<<extend>>` UC-03 |
| **UC-05** | Tạo mới & Cập nhật thông tin khách hàng | `PB-04` | `<<include>>` UC-02, UC-10 |
| **UC-06** | Tạm ngưng / Kích hoạt lại khách hàng | `PB-04` | `<<extend>>` UC-05 |
| **UC-07** | Xem danh sách, tìm kiếm & phân trang hợp đồng | `PB-05` | `<<include>>` UC-02 |
| **UC-08** | Xem chi tiết hợp đồng & tải tệp đính kèm | `PB-05` | `<<extend>>` UC-07 |
| **UC-09** | Chỉnh sửa hợp đồng & tệp đính kèm (`CTR-01`) | `PB-06` | `<<extend>>` UC-08, `<<include>>` UC-10 |
| **UC-10** | Ghi nhận nhật ký truy vết thao tác (`AuditLog`) | `PB-07` | Được `<<include>>` bởi các UC ghi dữ liệu |
| **UC-11** | Tra cứu lịch sử thao tác hệ thống | `PB-07` | `<<include>>` UC-02 |

---

## 2. Sơ đồ Use Case Tổng thể Sprint 02

### 2.1. Biểu diễn trực quan (Mermaid Flowchart)

```mermaid
flowchart LR
    Employee(["Nhân viên<br/>(6 phòng ban)"])
    Sales(["Nhân viên Kinh doanh<br/>(Sales)"])
    Manager(["Ban Giám đốc / Quản lý<br/>(Management)"])
    Admin(["Quản trị Hệ thống<br/>(Admin)"])

    Sales -.->|"kế thừa"| Employee
    Manager -.->|"kế thừa"| Employee
    Admin -.->|"kế thừa"| Employee

    subgraph System["Hệ thống Quản trị Kinh doanh ABC — Phạm vi Sprint 02"]
        UC02(["UC-02: Đăng nhập JWT"])
        UC03(["UC-03: Quản lý người dùng & phân quyền"])
        UC04(["UC-04: Khóa / Mở khóa tài khoản"])
        UC05(["UC-05: Tạo & Cập nhật khách hàng"])
        UC06(["UC-06: Tạm ngưng / Kích hoạt khách hàng"])
        UC07(["UC-07: Danh sách & Tìm kiếm hợp đồng"])
        UC08(["UC-08: Xem chi tiết hợp đồng & tải tệp"])
        UC09(["UC-09: Chỉnh sửa hợp đồng (CTR-01)"])
        UC10(["UC-10: Ghi nhận Audit Log (Append-Only)"])
        UC11(["UC-11: Tra cứu nhật ký thao tác"])

        UC04 -. "«extend»" .-> UC03
        UC06 -. "«extend»" .-> UC05
        UC08 -. "«extend»" .-> UC07
        UC09 -. "«extend»" .-> UC08

        UC03 -. "«include»" .-> UC10
        UC05 -. "«include»" .-> UC10
        UC09 -. "«include»" .-> UC10
    end

    Employee --> UC02
    Employee --> UC07
    Sales --> UC05
    Sales --> UC09
    Manager --> UC11
    Admin --> UC03
    Admin --> UC05
    Admin --> UC09
    Admin --> UC11
```

### 2.2. Mã nguồn PlantUML chuẩn

```plantuml
@startuml Sprint02_UseCase_Diagram
left to right direction
skinparam packageStyle rectangle

actor "Nhân viên (6 phòng ban)" as Employee
actor "Nhân viên Kinh doanh" as Sales
actor "Ban Giám đốc / Quản lý" as Manager
actor "Quản trị Hệ thống" as Admin

Sales --|> Employee
Manager --|> Employee
Admin --|> Employee

rectangle "Hệ thống Quản trị Kinh doanh ABC - Sprint 02" {
    usecase "UC-02: Đăng nhập JWT" as UC02
    usecase "UC-03: Quản lý người dùng\n& phân quyền RBAC" as UC03
    usecase "UC-04: Khóa / Mở khóa tài khoản" as UC04
    usecase "UC-05: Tạo & Cập nhật khách hàng" as UC05
    usecase "UC-06: Tạm ngưng / Kích hoạt KH" as UC06
    usecase "UC-07: Xem danh sách &\nTìm kiếm hợp đồng" as UC07
    usecase "UC-08: Xem chi tiết hợp đồng\n& tải tệp đính kèm" as UC08
    usecase "UC-09: Chỉnh sửa hợp đồng\n(Draft / RevisionRequested)" as UC09
    usecase "UC-10: Ghi nhận Audit Log\n(Append-Only)" as UC10
    usecase "UC-11: Tra cứu nhật ký thao tác" as UC11

    Employee -- UC02
    Employee -- UC07
    Sales -- UC05
    Sales -- UC09
    Manager -- UC11
    Admin -- UC03
    Admin -- UC05
    Admin -- UC09
    Admin -- UC11

    UC04 ..> UC03 : <<extend>>
    UC06 ..> UC05 : <<extend>>
    UC08 ..> UC07 : <<extend>>
    UC09 ..> UC08 : <<extend>>

    UC03 ..> UC10 : <<include>>
    UC05 ..> UC10 : <<include>>
    UC09 ..> UC10 : <<include>>
}
@enduml
```

---

## 3. Đặc tả Chi tiết các Use Case Trọng tâm

### 3.1. `UC-02`: Đăng nhập Hệ thống (`PB-02`)
- **Tác nhân**: Nhân viên thuộc bất kỳ phòng ban nào.
- **Điều kiện tiên quyết**: Tài khoản đã tồn tại trong bảng `users`.
- **Luồng chính**:
  1. Người dùng truy cập `/login`, nhập tên đăng nhập (hoặc email) và mật khẩu, nhấn **Đăng nhập**.
  2. Hệ thống gọi `POST /api/auth/login`, kiểm tra tài khoản tồn tại, đối chiếu mật khẩu băm PBKDF2 và xác nhận `status == "Active"`.
  3. Backend sinh JWT ký HS256 (chứa `sub`, `username`, `employee_code`, `full_name`, `role`, `department`, thời hạn 60 phút), ghi nhận log đăng nhập và trả về token + hồ sơ người dùng.
  4. Frontend lưu phiên đăng nhập, gắn `Authorization: Bearer <token>` vào mọi request tiếp theo và điều hướng vào Trang chủ (`/`).
- **Luồng ngoại lệ**:
  - **E1 (Sai thông tin)**: Trả `401 INVALID_CREDENTIALS`, hiển thị thông báo *"Tên đăng nhập hoặc mật khẩu không chính xác."*
  - **E2 (Tài khoản bị khóa)**: Trả `403 ACCOUNT_LOCKED`, hiển thị thông báo tài khoản đã bị khóa.
  - **E3 (Token hết hạn khi đang thao tác)**: API trả `401 TOKEN_EXPIRED`, Frontend tự động đăng xuất và đưa về `/login` kèm thông báo yêu cầu đăng nhập lại.

### 3.2. `UC-03` & `UC-04`: Quản lý Người dùng & Phân quyền (`PB-03`)
- **Tác nhân**: Quản trị Hệ thống (`Admin`).
- **Luồng chính**:
  1. Quản trị viên mở mục **Quản trị → Người dùng & Phân quyền** (`/admin/users`).
  2. Xem danh sách tài khoản phân trang, lọc theo phòng ban/vai trò hoặc trạng thái (`Active`/`Locked`).
  3. Tạo mới tài khoản: nhập mã nhân viên, tên đăng nhập, họ tên, email, mật khẩu ban đầu, vai trò phòng ban (`Sales`, `Operations`, `Accounting`, `Legal`, `Management`, `Admin`); hệ thống kiểm tra trùng lặp, băm mật khẩu, lưu vào `users` và ghi `AuditLog`.
  4. Cập nhật vai trò hoặc khóa/mở khóa tài khoản: gọi `PUT /api/users/{id}` hoặc `PATCH /api/users/{id}/status` và ghi `AuditLog`.
- **Luồng ngoại lệ**:
  - **E1 (Không phải Admin)**: Trả `403 FORBIDDEN`.
  - **E2 (Trùng mã NV/username/email)**: Trả `409 USER_CONFLICT`.
  - **E3 (Tự khóa chính mình)**: Trả `422 SELF_LOCK_FORBIDDEN`.

### 3.3. `UC-05` & `UC-06`: Quản lý Khách hàng (`PB-04`)
- **Tác nhân**: Nhân viên Kinh doanh (`Sales`) hoặc Quản trị (`Admin`).
- **Luồng chính**:
  1. Mở **Khách hàng & Đối tác** (`/customers`), tìm kiếm theo mã/tên/MST hoặc lọc trạng thái.
  2. Nhấn **+ Thêm khách hàng**: nhập mã khách hàng, tên công ty, MST, địa chỉ, người đại diện, email, số điện thoại; Backend kiểm tra định dạng và tính duy nhất của `customerCode`, lưu trạng thái `Active` và ghi `AuditLog`.
  3. Cập nhật thông tin hoặc nhấn **Tạm ngưng** (`Inactive`) / **Kích hoạt lại** (`Active`).
- **Hậu điều kiện**: Khách hàng `Inactive` không còn hiển thị trong hộp chọn khách hàng ở màn Tạo/Sửa hợp đồng và bị API hợp đồng từ chối với `422 CUSTOMER_INACTIVE`.

### 3.4. `UC-07` & `UC-08`: Danh sách, Tìm kiếm & Chi tiết Hợp đồng (`PB-05`)
- **Tác nhân**: Mọi nhân viên đã đăng nhập.
- **Luồng chính**:
  1. Truy cập **Quản lý hợp đồng → Danh sách hợp đồng** (`/contracts`).
  2. Nhập từ khóa tìm kiếm (mã hợp đồng, tên hợp đồng, tên khách hàng), chọn bộ lọc khách hàng hoặc trạng thái, chuyển trang (`page`, `pageSize`).
  3. Nếu không có kết quả khớp, hiển thị thông báo trống rõ ràng kèm nút xóa bộ lọc.
  4. Nhấn vào mã hoặc dòng hợp đồng để mở `/contracts/{id}` xem chi tiết điều khoản, thông tin khách hàng, lịch sử tạo/sửa và tải xuống từng tệp đính kèm.

### 3.5. `UC-09`: Chỉnh sửa Hợp đồng theo Quy tắc `CTR-01` (`PB-06`)
- **Tác nhân**: Nhân viên Kinh doanh (`Sales`) hoặc Quản trị (`Admin`).
- **Điều kiện tiên quyết**: Hợp đồng tồn tại và có trạng thái `Draft` hoặc `RevisionRequested`.
- **Luồng chính**:
  1. Từ màn hình Chi tiết hoặc Danh sách hợp đồng, nhấn **Chỉnh sửa hợp đồng** (`/contracts/{id}/edit`).
  2. Hệ thống tải dữ liệu hiện có lên biểu mẫu; mã hợp đồng và trạng thái hiển thị dạng nhãn chỉ đọc ở tiêu đề thẻ.
  3. Người dùng chỉnh sửa thông tin thương mại/điều khoản, có thể tải thêm hoặc gỡ tệp đính kèm, sau đó nhấn **Lưu thay đổi**.
  4. Backend kiểm tra vai trò, kiểm tra `CTR-01`, kiểm tra dữ liệu đầu vào, lưu thay đổi cùng `updatedBy` (từ JWT) & `updatedAt` (UTC), đồng thời ghi 1 bản ghi `AuditLog` (`action = "UPDATE"`, chứa snapshot trước và sau).
- **Luồng ngoại lệ**:
  - **E1 (Vi phạm `CTR-01`)**: Hợp đồng đang ở trạng thái khác (`Submitted`, `UnderReview`, `Approved`, `Active`, `Rejected`, `Expired`, `Cancelled`) → trả `422 CONTRACT_EDIT_FORBIDDEN`.
  - **E2 (Khách hàng mới chọn đang `Inactive`)**: Trả `422 CUSTOMER_INACTIVE`.

### 3.6. `UC-10` & `UC-11`: Ghi nhận & Tra cứu Nhật ký Truy vết (`PB-07`)
- **Tác nhân**: Hệ thống (ghi tự động `UC-10`), Ban Giám đốc / Quản trị (`UC-11`).
- **Luồng chính**:
  1. Khi có bất kỳ thao tác ghi dữ liệu nào (tạo/sửa hợp đồng, upload/xóa tệp, tạo/sửa/đổi trạng thái khách hàng và người dùng), tầng dịch vụ tạo bản ghi mới trong `audit_logs` cùng transaction với nghiệp vụ chính.
  2. Ban Giám đốc (`Management`) hoặc Quản trị (`Admin`) truy cập **Nhật ký** (`/audit-logs`) để lọc theo đối tượng, mã hồ sơ, hành động, người thực hiện, xem trạng thái trước/sau và chi tiết thay đổi JSON.
- **Ràng buộc bất biến**: Không cho phép sửa hoặc xóa bất kỳ dòng nào trong `audit_logs`.
