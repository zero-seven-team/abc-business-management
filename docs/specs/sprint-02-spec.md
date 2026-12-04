# Tài liệu Đặc tả Nghiệp vụ & Hợp đồng Giao tiếp API (API Contract)
## Phạm vi: Sprint 02 — Xác thực JWT, Phân quyền RBAC, Quản lý Khách hàng, Danh sách/Chi tiết/Chỉnh sửa Hợp đồng & Nhật ký Truy vết (`PB-02` .. `PB-07`)

| Thuộc tính | Nội dung chi tiết |
| :--- | :--- |
| **Mã Product Backlog** | `PB-02`, `PB-03`, `PB-04`, `PB-05`, `PB-06`, `PB-07` (Tổng: **26 Story Points**) |
| **Thuộc Sprint** | `Sprint 02` |
| **Mã công việc (Task)** | `TASK-21` - Phân tích nghiệp vụ và chốt Tài liệu Đặc tả & API Contract Sprint 02 |
| **Liên kết GitHub Issues** | Issues `#23..#28` (`PB-02..PB-07`), Issue `#30` (`TASK-21`) |
| **Người phụ trách phân tích** | Nguyễn Khả Như (`KN12345N`) - Phân tích Nghiệp vụ (BA) |
| **Phiên bản tài liệu** | `v1.0` |
| **Trạng thái** | Đã chốt (Baseline cho Thiết kế CSDL, Backend API, Frontend UI và Kiểm thử Sprint 02) |
| **Tài liệu nền tảng** | `docs/specs/PB-01-create-contract-spec.md` (Sprint 01), `docs/requirements/QTKD_DATH.pdf` |

---

## 1. Tổng quan Phạm vi Nghiệp vụ Sprint 02

Sprint 02 mở rộng nền tảng `PB-01` của Sprint 01 từ mô hình danh tính demo cố định và khách hàng seed sẵn sang hệ thống đa vai trò có xác thực, quản trị người dùng, quản lý danh mục khách hàng đầy đủ, vận hành danh sách/chỉnh sửa hợp đồng và ghi nhận nhật ký truy vết độc lập:

| Mã PB | Nhóm chức năng | Phát biểu User Story | Độ lớn (SP) |
| :---: | :--- | :--- | :---: |
| **PB-02** | Tài khoản | Là nhân viên, tôi muốn đăng nhập để sử dụng hệ thống bằng JWT (thay danh tính demo của Sprint 01). | 5 |
| **PB-03** | Quản trị hệ thống | Là quản trị viên, tôi muốn quản lý người dùng và phân quyền theo 6 vai trò phòng ban. | 5 |
| **PB-04** | Khách hàng | Là nhân viên Kinh doanh, tôi muốn tạo, cập nhật và tạm ngưng/kích hoạt lại khách hàng. | 5 |
| **PB-05** | Hợp đồng | Là nhân viên, tôi muốn xem danh sách, tìm kiếm, phân trang và xem chi tiết hợp đồng. | 3 |
| **PB-06** | Hợp đồng | Là nhân viên Kinh doanh, tôi muốn chỉnh sửa hợp đồng khi còn ở trạng thái được phép (`CTR-01`). | 3 |
| **PB-07** | Nhật ký & truy vết | Là quản lý, tôi muốn hệ thống ghi lại lịch sử thao tác trên hồ sơ vào bảng audit tách biệt, chỉ thêm không sửa. | 5 |

---

## 2. Tiêu chí Chấp nhận Chi tiết (Acceptance Criteria)

### 2.1. `PB-02` — Đăng nhập & Xác thực JWT
- **AC-02-01**: Người dùng nhập đúng tên đăng nhập (`username` hoặc `email`) và mật khẩu của tài khoản đang hoạt động (`Active`) thì nhận được `accessToken` (JWT Bearer), thời điểm hết hạn (`expiresAt`) và thông tin hồ sơ người dùng, đồng thời chuyển vào trang chính.
- **AC-02-02**: Nhập sai tên đăng nhập hoặc mật khẩu trả về `401 Unauthorized` (`INVALID_CREDENTIALS`) kèm thông báo tiếng Việt rõ ràng, không tiết lộ cụ thể trường nào sai.
- **AC-02-03**: Tài khoản đang bị khóa (`Locked`) khi đăng nhập bị từ chối với mã `403 Forbidden` (`ACCOUNT_LOCKED`) và thông báo liên hệ Quản trị hệ thống.
- **AC-02-04**: Mọi API nghiệp vụ yêu cầu header `Authorization: Bearer <token>`. Request thiếu token, token sai chữ ký hoặc token hết hạn đều bị chặn với `401 Unauthorized` chuẩn `ProblemDetails`; giao diện tự xóa phiên cũ và điều hướng về `/login` kèm thông báo phiên hết hạn.
- **AC-02-05**: Danh tính người tạo/người sửa/người tải tệp (`createdBy`, `updatedBy`, `uploadedBy`, `actorName`) được Backend trích xuất hoàn toàn từ JWT Claims của phiên hiện tại theo định dạng `"{EmployeeCode} | {FullName}"`, thay thế hằng số demo của Sprint 01 và tuyệt đối không tin giá trị từ request body.

### 2.2. `PB-03` — Quản lý Người dùng & Phân quyền theo Vai trò Phòng ban (RBAC)
- **AC-03-01**: Hỗ trợ đầy đủ 6 vai trò phòng ban chuẩn: `Sales` (Kinh doanh), `Operations` (Khai thác), `Accounting` (Kế toán), `Legal` (Pháp chế), `Management` (Ban Giám đốc), `Admin` (Quản trị hệ thống).
- **AC-03-02**: Chỉ vai trò `Admin` mới được truy cập nhóm API `/api/users/**` để xem danh sách, tìm kiếm, tạo mới, cập nhật thông tin/vai trò và khóa/mở khóa tài khoản; các vai trò khác nhận `403 Forbidden`.
- **AC-03-03**: Mã nhân viên (`employeeCode`), tên đăng nhập (`username`) và `email` là duy nhất (`UNIQUE`); tạo/sửa trùng trả `409 Conflict`.
- **AC-03-04**: Quản trị viên không được tự khóa tài khoản của chính mình (`422 SELF_LOCK_FORBIDDEN`).
- **AC-03-05**: Tài khoản bị khóa (`Locked`) không thể đăng nhập lại và bị từ chối ngay cả khi vẫn còn token cũ (kiểm tra trạng thái thực tế hoặc chặn tại điểm xác thực).
- **AC-03-06**: Toàn bộ API đều áp dụng kiểm tra phân quyền theo Ma trận RBAC ở Mục 3; gọi sai vai trò trả về `403 Forbidden` chuẩn RFC 7807 `ProblemDetails`.

### 2.3. `PB-04` — Quản lý Khách hàng (Tạo, Cập nhật, Tạm ngưng/Kích hoạt)
- **AC-04-01**: Nhân viên Kinh doanh (`Sales`) và Quản trị (`Admin`) có thể tạo mới, cập nhật thông tin và chuyển trạng thái `Active` ↔ `Inactive` (tạm ngưng / kích hoạt lại) của khách hàng.
- **AC-04-02**: Lưu đầy đủ các trường bắt buộc: `customerCode`, `companyName`, `taxCode`, `address`, `legalRepresentative` (người đại diện pháp luật), `contactPerson` (người liên hệ), `contactEmail`, `contactPhone`, `status`.
- **AC-04-03**: Mã khách hàng (`customerCode`) không được trùng (`UNIQUE`, không phân biệt hoa thường sau khi chuẩn hóa viết hoa); trùng mã trả `409 CUSTOMER_CODE_EXISTS`.
- **AC-04-04**: Khách hàng sau khi tạm ngưng (`Inactive`) ngay lập tức không còn xuất hiện trong danh sách `GET /api/customers?activeOnly=true` và bị chặn với mã `422 CUSTOMER_INACTIVE` khi tạo hoặc cập nhật hợp đồng.

### 2.4. `PB-05` — Danh sách, Tìm kiếm, Phân trang & Xem chi tiết Hợp đồng
- **AC-05-01**: Mọi nhân viên đã đăng nhập đều có thể truy vấn `GET /api/contracts` với các bộ lọc: từ khóa `search` (khớp không phân biệt hoa thường theo mã hợp đồng, tên hợp đồng, tên hoặc mã khách hàng), `customerId`, `status`, kèm phân trang (`page`, `pageSize`) và sắp xếp (`sortBy`, `sortDir`).
- **AC-05-02**: Kết quả trả về bao gồm `items`, `page`, `pageSize`, `totalItems`, `totalPages`; khi không có bản ghi khớp, trả về `items: []`, `totalItems: 0`, `totalPages: 0` và giao diện hiển thị trạng thái rỗng rõ ràng.
- **AC-05-03**: Màn hình Chi tiết hợp đồng (`GET /api/contracts/{id}`) hiển thị đầy đủ thông tin hợp đồng, thông tin khách hàng, điều khoản thanh toán/dịch vụ, thông tin kiểm toán (`createdBy`, `createdAt`, `updatedBy`, `updatedAt`) và danh sách tệp đính kèm có thể tải xuống trực tiếp (`GET /api/contracts/{id}/attachments/{attachmentId}/download`).

### 2.5. `PB-06` — Chỉnh sửa Hợp đồng khi còn được phép (`CTR-01`)
- **AC-06-01**: Chỉ vai trò `Sales` và `Admin` được gọi `PUT /api/contracts/{id}` (cũng như thêm/xóa tệp đính kèm của hợp đồng).
- **AC-06-02**: Áp dụng nghiêm ngặt quy tắc **`CTR-01`**: chỉ cho phép chỉnh sửa khi hợp đồng có trạng thái `Draft` hoặc `RevisionRequested`. Nếu hợp đồng ở bất kỳ trạng thái nào khác (`Submitted`, `UnderReview`, `Approved`, `Active`, `Rejected`, `Expired`, `Cancelled`), Backend từ chối với **`422 Unprocessable Entity`** (`CONTRACT_EDIT_FORBIDDEN`) kèm thông báo tiếng Việt rõ ràng; trên UI ẩn/khóa nút chỉnh sửa.
- **AC-06-03**: Dữ liệu cập nhật áp dụng đầy đủ quy tắc kiểm tra như khi tạo mới (tên hợp đồng, khách hàng tồn tại & `Active`, `effectiveFrom <= effectiveTo`, `contractValue > 0` tối đa 2 chữ số thập phân, điều khoản thanh toán & dịch vụ). Không cho phép thay đổi `contractCode`, `status`, `createdBy`, `createdAt`.
- **AC-06-04**: Cập nhật thành công ghi nhận `updatedBy` (từ JWT) và `updatedAt` (UTC), đồng thời ghi 1 bản ghi `AuditLog`.

### 2.6. `PB-07` — Nhật ký & Truy vết Thao tác (`audit_logs`)
- **AC-07-01**: Bảng `audit_logs` trong PostgreSQL hoàn toàn tách biệt với các bảng hiển thị (`contracts`, `customers`, `users`), hoạt động theo nguyên tắc **append-only** (chỉ thêm mới, tuyệt đối không có API hoặc nghiệp vụ sửa/xóa bản ghi audit).
- **AC-07-02**: Mỗi thao tác tạo hợp đồng, sửa hợp đồng, tải lên/xóa tệp đính kèm hợp đồng (và mở rộng cho tạo/sửa/đổi trạng thái khách hàng, người dùng) đều ghi nhận đầy đủ: người thực hiện (`actorId`, `actorName`, `actorRole`), thời điểm UTC (`occurredAt`), loại thực thể (`entityType`, `entityId`, `entityCode`), hành động (`action`), trạng thái trước/sau (`previousStatus`, `newStatus`), ảnh chụp JSON giá trị trước/sau (`oldValuesJson`, `newValuesJson`), ghi chú (`note`) và `traceId`.
- **AC-07-03**: Bản ghi nhật ký được lưu trong cùng giao dịch CSDL (`transaction`) với thao tác nghiệp vụ tương ứng và độc lập với dữ liệu hiện tại (kể cả khi hợp đồng được sửa nhiều lần sau đó, snapshot cũ trong `audit_logs` vẫn giữ nguyên vẹn).
- **AC-07-04**: Vai trò `Management` (Ban Giám đốc) và `Admin` (Quản trị hệ thống) có thể tra cứu danh sách nhật ký phân trang qua `GET /api/audit-logs` theo `entityType`, `entityId`, `action`, `actor`, khoảng thời gian.

---

## 3. Ma trận Phân quyền theo Vai trò Phòng ban (RBAC Matrix)

| Nhóm API / Tính năng | `Sales` (Kinh doanh) | `Operations` (Khai thác) | `Accounting` (Kế toán) | `Legal` (Pháp chế) | `Management` (Ban Giám đốc) | `Admin` (Quản trị) |
| :--- | :---: | :---: | :---: | :---: | :---: | :---: |
| `POST /api/auth/login` | Công khai | Công khai | Công khai | Công khai | Công khai | Công khai |
| `GET /api/auth/me` | Có | Có | Có | Có | Có | Có |
| `GET/POST/PUT /api/users`, `PATCH /api/users/{id}/status` | Không (`403`) | Không (`403`) | Không (`403`) | Không (`403`) | Không (`403`) | **Có** |
| `GET /api/customers`, `GET /api/customers/{id}` | **Có** | **Có** | **Có** | **Có** | **Có** | **Có** |
| `POST/PUT /api/customers`, `PATCH /api/customers/{id}/status` | **Có** | Không (`403`) | Không (`403`) | Không (`403`) | Không (`403`) | **Có** |
| `GET /api/contracts`, `GET /api/contracts/{id}`, Tải tệp | **Có** | **Có** | **Có** | **Có** | **Có** | **Có** |
| `POST /api/contracts`, `PUT /api/contracts/{id}`, Upload/Xóa tệp | **Có** | Không (`403`) | Không (`403`) | Không (`403`) | Không (`403`) | **Có** |
| `GET /api/audit-logs` | Không (`403`) | Không (`403`) | Không (`403`) | Không (`403`) | **Có** | **Có** |

---

## 4. Đặc tả Cơ sở Dữ liệu Mở rộng (Sprint 02)

### 4.1. Bảng mới `users` (Người dùng hệ thống)

| Cột CSDL | Thuộc tính C# | Kiểu dữ liệu | Bắt buộc | Ràng buộc |
| :--- | :--- | :--- | :---: | :--- |
| `id` | `Id` | `UUID` | Có | Primary Key |
| `employee_code` | `EmployeeCode` | `VARCHAR(30)` | Có | `UNIQUE` (`ux_users_employee_code`) |
| `username` | `Username` | `VARCHAR(50)` | Có | `UNIQUE` (`ux_users_username`), chữ thường |
| `full_name` | `FullName` | `VARCHAR(150)` | Có | 2..150 ký tự |
| `email` | `Email` | `VARCHAR(150)` | Có | `UNIQUE` (`ux_users_email`) |
| `password_hash` | `PasswordHash` | `VARCHAR(500)` | Có | Băm PBKDF2 (`PasswordHasher<User>`) |
| `role` | `Role` | `VARCHAR(30)` | Có | `CHECK (role IN ('Sales','Operations','Accounting','Legal','Management','Admin'))` |
| `department` | `Department` | `VARCHAR(100)` | Có | Tên phòng ban tương ứng vai trò |
| `status` | `Status` | `VARCHAR(20)` | Có | `CHECK (status IN ('Active','Locked'))`, mặc định `'Active'` |
| `created_at` | `CreatedAt` | `TIMESTAMPTZ` | Có | UTC |
| `updated_at` | `UpdatedAt` | `TIMESTAMPTZ` | Không | UTC, nullable |

**Dữ liệu tài khoản khởi tạo mẫu (Seed Data - 6 phòng ban)**:

| Mã NV | Tên đăng nhập | Họ và tên | Vai trò (`role`) | Phòng ban | Mật khẩu mặc định (Dev/Test) |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `QT-001` | `admin` | Quản trị hệ thống | `Admin` | Quản trị hệ thống | `Admin@123` |
| `NV-KD-001` | `an.nguyen` | Nguyễn Văn An | `Sales` | Phòng Kinh doanh | `Sales@123` |
| `NV-KT-001` | `binh.tran` | Trần Quốc Bình | `Operations` | Phòng Khai thác | `Ops@123` |
| `NV-KE-001` | `chi.le` | Lê Thị Mai Chi | `Accounting` | Phòng Kế toán | `Acc@123` |
| `NV-PC-001` | `dung.pham` | Phạm Minh Dũng | `Legal` | Phòng Pháp chế | `Legal@123` |
| `BGD-001` | `huy.vo` | Võ Hoàng Huy | `Management` | Ban Giám đốc | `Director@123` |

### 4.2. Bảng mới `audit_logs` (Nhật ký truy vết Append-Only)

| Cột CSDL | Thuộc tính C# | Kiểu dữ liệu | Bắt buộc | Ràng buộc & Chỉ mục |
| :--- | :--- | :--- | :---: | :--- |
| `id` | `Id` | `UUID` | Có | Primary Key |
| `entity_type` | `EntityType` | `VARCHAR(50)` | Có | `'Contract'`, `'Customer'`, `'User'`, `'Auth'` |
| `entity_id` | `EntityId` | `UUID` | Có | Index kết hợp `(entity_type, entity_id, occurred_at DESC)` |
| `entity_code` | `EntityCode` | `VARCHAR(100)` | Có | Mã nghiệp vụ tại thời điểm ghi (`HD-2026-001`, `KH-ABC-001`, `an.nguyen`) |
| `action` | `Action` | `VARCHAR(50)` | Có | `'CREATE'`, `'UPDATE'`, `'UPLOAD_ATTACHMENT'`, `'DELETE_ATTACHMENT'`, `'STATUS_CHANGE'`, `'LOGIN'` |
| `actor_id` | `ActorId` | `UUID` | Không | ID người thực hiện (`users.id`), đánh index |
| `actor_name` | `ActorName` | `VARCHAR(150)` | Có | Chuỗi snapshot `"{EmployeeCode} | {FullName}"` |
| `actor_role` | `ActorRole` | `VARCHAR(50)` | Có | Vai trò tại thời điểm thao tác |
| `previous_status` | `PreviousStatus` | `VARCHAR(50)` | Không | Trạng thái trước thao tác |
| `new_status` | `NewStatus` | `VARCHAR(50)` | Không | Trạng thái sau thao tác |
| `old_values_json` | `OldValuesJson` | `JSONB` | Không | Snapshot dữ liệu trước thay đổi |
| `new_values_json` | `NewValuesJson` | `JSONB` | Không | Snapshot dữ liệu sau thay đổi |
| `note` | `Note` | `VARCHAR(1000)` | Không | Ghi chú mô tả thao tác |
| `trace_id` | `TraceId` | `VARCHAR(100)` | Không | Mã vết request (`HttpContext.TraceIdentifier`) |
| `occurred_at` | `OccurredAt` | `TIMESTAMPTZ` | Có | UTC, đánh index giảm dần `ix_audit_logs_occurred_at` |

### 4.3. Bổ sung cho bảng `customers` và `contracts`
- **Bảng `customers`**:
  - Thêm cột `legal_representative VARCHAR(150) NOT NULL DEFAULT ''` lưu **Người đại diện pháp luật** tách biệt với `contact_person` (**Người liên hệ**), đáp ứng đầy đủ Mục 4.1 đề bài.
  - Cập nhật giá trị `legal_representative` cho 3 khách hàng seed Sprint 01 (`KH-ABC-001`, `KH-ABC-002`, `KH-ABC-004`) mà vẫn giữ nguyên `id`, `customer_code` và `status` để tương thích 100% kiểm thử hồi quy.
- **Bảng `contracts`**:
  - Thêm cột `updated_by VARCHAR(100) NULL` lưu định danh người cập nhật gần nhất từ JWT.
  - Thêm ràng buộc `ck_contracts_status`: `status IN ('Draft','Submitted','UnderReview','RevisionRequested','Approved','Active','Rejected','Expired','Cancelled')`.

---

## 5. Hợp đồng Giao tiếp API (REST API Contract)

### 5.1. Nhóm Xác thực (`/api/auth`)

#### `POST /api/auth/login` (`AllowAnonymous`)
- **Request**:
```json
{
  "username": "an.nguyen",
  "password": "Sales@123"
}
```
- **Response `200 OK`**:
```json
{
  "accessToken": "eyJhbGciOiJIUzI1NiIs...",
  "tokenType": "Bearer",
  "expiresAt": "2026-11-10T09:30:00Z",
  "user": {
    "id": "22222222-2222-2222-2222-222222222202",
    "employeeCode": "NV-KD-001",
    "username": "an.nguyen",
    "fullName": "Nguyễn Văn An",
    "email": "an.nguyen@abclogistics.vn",
    "role": "Sales",
    "department": "Phòng Kinh doanh",
    "status": "Active"
  }
}
```
- **Lỗi**: `400` (thiếu thông tin), `401 INVALID_CREDENTIALS` (sai thông tin), `403 ACCOUNT_LOCKED` (tài khoản bị khóa).

#### `GET /api/auth/me` (`Authorize`)
- **Response `200 OK`**: Trả về object `user` của phiên đang đăng nhập.
- **Lỗi**: `401 UNAUTHORIZED` / `401 TOKEN_EXPIRED`.

---

### 5.2. Nhóm Quản trị Người dùng (`/api/users` — `[Authorize(Roles = "Admin")]`)

- **`GET /api/users?search=&role=&status=&page=1&pageSize=10`**: Trả `200 OK` dạng `PagedResult<UserResponse>`.
- **`GET /api/users/{id}`**: Trả `200 OK` dạng `UserResponse` hoặc `404 USER_NOT_FOUND`.
- **`POST /api/users`**:
  - Request: `{ employeeCode, username, fullName, email, password, role, department }`
  - Response: `201 Created` (`UserResponse`).
  - Validation: `password` tối thiểu 8 ký tự (có chữ hoa, chữ thường, số); `role` thuộc 6 vai trò hợp lệ; trùng `username`/`email`/`employeeCode` trả `409 USER_CONFLICT`.
- **`PUT /api/users/{id}`**:
  - Request: `{ fullName, email, role, department, newPassword? }` (không cho đổi `username`/`employeeCode`; nếu `newPassword` có giá trị thì kiểm tra độ mạnh và cập nhật hash mới).
  - Response: `200 OK` (`UserResponse`).
- **`PATCH /api/users/{id}/status`**:
  - Request: `{ "status": "Locked" | "Active", "note": "Tạm khóa do nhân sự nghỉ việc" }`
  - Response: `200 OK` (`UserResponse`). Chặn tự khóa bản thân -> `422 SELF_LOCK_FORBIDDEN`.

---

### 5.3. Nhóm Quản lý Khách hàng (`/api/customers`)

- **`GET /api/customers?activeOnly=true|false&search=&status=`** (`[Authorize]`):
  - Trả về `200 OK` mảng `CustomerResponse[]` (bảo toàn 100% tương thích với Sprint 01 khi truyền `activeOnly=true` hoặc `activeOnly=false`; khi truyền `status=Active|Inactive` hoặc `search=...` lọc chính xác theo mã, tên doanh nghiệp, mã số thuế, người đại diện).
- **`GET /api/customers/{id}`** (`[Authorize]`): Trả `200 OK` (`CustomerResponse`) hoặc `404 CUSTOMER_NOT_FOUND`.
- **`POST /api/customers`** (`[Authorize(Roles = "Sales,Admin")]`):
  - Request: `{ customerCode, companyName, taxCode, legalRepresentative, contactPerson, contactEmail, contactPhone, address }`
  - Response: `201 Created` (`CustomerResponse`, mặc định `status = "Active"`). Trùng mã -> `409 CUSTOMER_CODE_EXISTS`.
- **`PUT /api/customers/{id}`** (`[Authorize(Roles = "Sales,Admin")]`):
  - Request: `{ customerCode, companyName, taxCode, legalRepresentative, contactPerson, contactEmail, contactPhone, address }`
  - Response: `200 OK` (`CustomerResponse`). Trùng mã với khách hàng khác -> `409 CUSTOMER_CODE_EXISTS`.
- **`PATCH /api/customers/{id}/status`** (`[Authorize(Roles = "Sales,Admin")]`):
  - Request: `{ "status": "Active" | "Inactive", "note": "Tạm ngưng giao dịch" }`
  - Response: `200 OK` (`CustomerResponse`).

---

### 5.4. Nhóm Quản lý Hợp đồng (`/api/contracts`)

- **`GET /api/contracts?search=&customerId=&status=&page=1&pageSize=10&sortBy=createdAt&sortDir=desc`** (`[Authorize]`):
  - Response `200 OK`:
```json
{
  "items": [
    {
      "id": "...",
      "contractCode": "HD-2026-001",
      "contractName": "Hợp đồng vận chuyển container",
      "customerId": "...",
      "customerCode": "KH-ABC-001",
      "customerName": "Công ty Cổ phần Chuỗi Cung Ứng Á Châu",
      "effectiveFrom": "2026-11-01",
      "effectiveTo": "2027-10-31",
      "contractValue": 125000000.00,
      "currency": "VND",
      "status": "Draft",
      "attachmentCount": 2,
      "createdBy": "NV-KD-001 | Nguyễn Văn An",
      "createdAt": "2026-11-04T09:00:00Z",
      "updatedBy": null,
      "updatedAt": null
    }
  ],
  "page": 1,
  "pageSize": 10,
  "totalItems": 1,
  "totalPages": 1
}
```
- **`GET /api/contracts/{id}`** (`[Authorize]`): Trả `200 OK` (`ContractDetailResponse`, bổ sung thêm `updatedBy`, thông tin liên hệ khách hàng và danh sách `attachments`).
- **`POST /api/contracts`** (`[Authorize(Roles = "Sales,Admin")]`): Kế thừa 100% quy tắc Sprint 01, thay `createdBy` từ JWT Claims và tự động ghi 1 bản ghi `AuditLog` (`action = "CREATE"`).
- **`PUT /api/contracts/{id}`** (`[Authorize(Roles = "Sales,Admin")]`):
  - Request: `{ contractName, customerId, effectiveFrom, effectiveTo, contractValue, currency, paymentTerms, serviceTerms, note? }`
  - Kiểm tra `CTR-01`: chỉ cho sửa nếu `status` là `Draft` hoặc `RevisionRequested`; ngược lại trả `422 CONTRACT_EDIT_FORBIDDEN`.
  - Kiểm tra khách hàng tồn tại & `Active`, ngày hiệu lực, giá trị, điều khoản.
  - Ghi `updatedBy` (từ JWT), `updatedAt` (UTC) và 1 bản ghi `AuditLog` (`action = "UPDATE"`, đầy đủ `oldValuesJson`, `newValuesJson`).
  - Response: `200 OK` (`ContractDetailResponse`).
- **`POST /api/contracts/{id}/attachments`** (`[Authorize(Roles = "Sales,Admin")]`): Kiểm tra `CTR-01` (chỉ được tải thêm tệp khi hợp đồng ở `Draft` hoặc `RevisionRequested`), lấy `uploadedBy` từ JWT, ghi `AuditLog` (`action = "UPLOAD_ATTACHMENT"`).
- **`DELETE /api/contracts/{id}/attachments/{attachmentId}`** (`[Authorize(Roles = "Sales,Admin")]`): Kiểm tra `CTR-01`, xóa metadata + tệp vật lý và ghi `AuditLog` (`action = "DELETE_ATTACHMENT"`).
- **`GET /api/contracts/{id}/attachments/{attachmentId}/download`** (`[Authorize]`): Tải tệp đính kèm với `Content-Type` và `Content-Disposition` gốc.

---

### 5.5. Nhóm Nhật ký & Truy vết (`/api/audit-logs` — `[Authorize(Roles = "Management,Admin")]`)

- **`GET /api/audit-logs?entityType=&entityId=&action=&actor=&fromDate=&toDate=&page=1&pageSize=20`**:
  - Trả về `200 OK` dạng `PagedResult<AuditLogResponse>` sắp xếp mặc định mới nhất trước (`occurredAt DESC`).
  - Tuyệt đối không cung cấp bất kỳ endpoint `POST`, `PUT`, `PATCH`, `DELETE` nào trên tài nguyên `audit-logs`.

---

## 6. Bảng Mã Lỗi Chuẩn RFC 7807 (`ProblemDetails`) Bổ sung Sprint 02

| `errorCode` | HTTP Status | Ngữ cảnh phát sinh |
| :--- | :---: | :--- |
| `INVALID_CREDENTIALS` | `401` | Sai tên đăng nhập hoặc mật khẩu khi đăng nhập |
| `UNAUTHORIZED` | `401` | Thiếu JWT hoặc chữ ký không hợp lệ |
| `TOKEN_EXPIRED` | `401` | JWT đã hết hạn sử dụng |
| `ACCOUNT_LOCKED` | `403` | Tài khoản đang ở trạng thái `Locked` |
| `FORBIDDEN` | `403` | Vai trò hiện tại không có quyền thực hiện thao tác |
| `USER_NOT_FOUND` | `404` | Không tìm thấy người dùng theo `id` |
| `ATTACHMENT_NOT_FOUND` | `404` | Không tìm thấy tệp đính kèm của hợp đồng |
| `USER_CONFLICT` | `409` | Trùng `username`, `email` hoặc `employeeCode` |
| `CUSTOMER_CODE_EXISTS` | `409` | Trùng mã khách hàng `customerCode` |
| `SELF_LOCK_FORBIDDEN` | `422` | Quản trị viên cố tự khóa tài khoản đang đăng nhập |
| `CONTRACT_EDIT_FORBIDDEN` | `422` | Vi phạm `CTR-01`: cố sửa hoặc thêm/xóa tệp của hợp đồng không ở trạng thái `Draft`/`RevisionRequested` |
| `CUSTOMER_NOT_FOUND` | `404` | *(Kế thừa Sprint 01)* Không tìm thấy khách hàng |
| `CONTRACT_NOT_FOUND` | `404` | *(Kế thừa Sprint 01)* Không tìm thấy hợp đồng |
| `CUSTOMER_INACTIVE` | `422` | *(Kế thừa Sprint 01)* Khách hàng đã tạm ngưng (`Inactive`) |
| `CONTRACT_CODE_CONFLICT` | `409` | *(Kế thừa Sprint 01)* Xung đột sinh mã hợp đồng sau 3 lần thử lại |
| `INVALID_ATTACHMENT` | `400` | *(Kế thừa Sprint 01)* Tệp đính kèm sai định dạng/rỗng/> 20 MB |
