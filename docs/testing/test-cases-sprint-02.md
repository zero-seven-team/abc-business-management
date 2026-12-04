# Bộ Kịch bản Kiểm thử Chi tiết (Test Cases) — Sprint 02
## Phạm vi: `PB-02` (JWT Auth), `PB-03` (Users & RBAC), `PB-04` (Khách hàng), `PB-05` (Danh sách & Chi tiết HĐ), `PB-06` (Chỉnh sửa HĐ `CTR-01`), `PB-07` (Audit Log Append-Only)

| Thuộc tính | Nội dung chi tiết |
| :--- | :--- |
| **Mã Product Backlog** | `PB-02` (`#23`), `PB-03` (`#24`), `PB-04` (`#25`), `PB-05` (`#26`), `PB-06` (`#27`), `PB-07` (`#28`) |
| **Thuộc Sprint** | `Sprint 02` |
| **Mã công việc (Task)** | `TASK-27` - Viết bộ Test Cases chi tiết cho Sprint 02 |
| **Liên kết GitHub Issues** | Issues `#23..#28`, Issue `#36` (`TASK-27`) |
| **Người thực hiện** | Đặng Hữu Phú (`PhuHuuDang`) — QA & Automation Testing |
| **Tài liệu tham chiếu** | `docs/specs/sprint-02-spec.md`, `docs/uml/use-case-sprint-02.md`, `docs/testing/test-cases-PB01.md` |

---

## 1. Tổng hợp Phân bổ 50 Kịch bản Kiểm thử Sprint 02

| Phân hệ / PB | Mã Test Case | Số lượng | Mục tiêu kiểm chứng trọng tâm |
| :--- | :---: | :---: | :--- |
| **PB-02**: Xác thực JWT | `TC-PB02-01` .. `TC-PB02-08` | 8 | Đăng nhập bằng username/email, sai mật khẩu (`401`), tài khoản khóa (`403`), thiếu/hết hạn token (`401`), `GET /api/auth/me`, trích xuất danh tính từ JWT |
| **PB-03**: Quản lý Người dùng & RBAC | `TC-PB03-01` .. `TC-PB03-11` | 11 | CRUD User, 6 vai trò phòng ban, trùng mã/username/email (`409`), chặn tự khóa Admin (`422`), thu hồi quyền ngay khi khóa, Ma trận RBAC `403` cho đủ 6 vai trò |
| **PB-04**: Quản lý Khách hàng | `TC-PB04-01` .. `TC-PB04-09` | 9 | Tạo/Cập nhật đủ `legalRepresentative` + thông tin liên hệ, trùng `customerCode` (`409`), tạm ngưng/kích hoạt lại, chặn KH `Inactive` khi lập/sửa hợp đồng (`422`), RBAC |
| **PB-05**: Danh sách & Chi tiết HĐ | `TC-PB05-01` .. `TC-PB05-08` | 8 | Tìm kiếm mã/tên/khách hàng, lọc trạng thái/khách hàng, phân trang (`page`/`pageSize`/`totalPages`), trạng thái rỗng, xem chi tiết & tải xuống tệp đính kèm |
| **PB-06**: Chỉnh sửa HĐ (`CTR-01`) | `TC-PB06-01` .. `TC-PB06-08` | 8 | Sửa thành công ở `Draft` và `RevisionRequested`, chặn sửa ở `Submitted`/`UnderReview`/`Approved`/`Active`/`Rejected`/`Expired`/`Cancelled` (`422`), chặn thêm/xóa tệp ngoài trạng thái cho phép, kiểm tra validation & `updatedBy` |
| **PB-07**: Nhật ký & Truy vết | `TC-PB07-01` .. `TC-PB07-06` | 6 | Tự động ghi `audit_logs` khi tạo/sửa HĐ, thêm/xóa tệp, tạo/sửa KH/User; snapshot độc lập dữ liệu hiển thị; append-only (không sửa/xóa); phân quyền `GET /api/audit-logs` (`Management`/`Admin` vs vai trò khác `403`) |
| **Tổng cộng** | **`TC-PB02-01` .. `TC-PB07-06`** | **50** | **Phủ 100% Acceptance Criteria & Boundary Cases Sprint 02** |

---

## 2. Kịch bản Kiểm thử `PB-02` — Đăng nhập & Xác thực JWT

| Mã TC | Tên kịch bản | Tiền điều kiện | Bước thực hiện / Dữ liệu đầu vào | Kết quả mong đợi | Mức độ |
| :---: | :--- | :--- | :--- | :--- | :---: |
| **TC-PB02-01** | Đăng nhập thành công bằng `username` hợp lệ | Tài khoản `an.nguyen` (`Sales`, `Active`) đã seed | `POST /api/auth/login` với `{ "username": "an.nguyen", "password": "Sales@123" }` | `200 OK`; trả về `accessToken` JWT, `tokenType: "Bearer"`, `expiresAt` (UTC > hiện tại) và `user` có `role = "Sales"`, `employeeCode = "NV-KD-001"`. | Cao |
| **TC-PB02-02** | Đăng nhập thành công bằng `email` hợp lệ (không phân biệt hoa thường) | Tài khoản `admin@abclogistics.vn` đang `Active` | `POST /api/auth/login` với `{ "username": "ADMIN@abclogistics.vn", "password": "Admin@123" }` | `200 OK`; trả về JWT có `role = "Admin"`. | Trung bình |
| **TC-PB02-03** | Đăng nhập thất bại khi sai mật khẩu | Tài khoản `an.nguyen` tồn tại | `POST /api/auth/login` với `password = "WrongPass@1"` | `401 Unauthorized` (`ProblemDetails`, `errorCode = "INVALID_CREDENTIALS"`); thông báo tiếng Việt chung không tiết lộ trường sai. | Cao |
| **TC-PB02-04** | Đăng nhập thất bại khi tài khoản không tồn tại | Không có username `khong.ton.tai` | `POST /api/auth/login` với `username = "khong.ton.tai"` | `401 Unauthorized` (`errorCode = "INVALID_CREDENTIALS"`), cùng thông báo với `TC-PB02-03`. | Cao |
| **TC-PB02-05** | Chặn đăng nhập tài khoản đang bị khóa (`Locked`) | Admin đã khóa tài khoản `binh.tran` | `POST /api/auth/login` với đúng mật khẩu `Ops@123` | `403 Forbidden` (`errorCode = "ACCOUNT_LOCKED"`); thông báo tài khoản đã bị khóa. | Cao |
| **TC-PB02-06** | Chặn truy cập API bảo vệ khi thiếu hoặc sai JWT | Không gửi header `Authorization` hoặc gửi token giả mạo | `GET /api/auth/me` và `GET /api/contracts` | `401 Unauthorized` chuẩn RFC 7807 `ProblemDetails` (`errorCode = "UNAUTHORIZED"`). | Cao |
| **TC-PB02-07** | Token hết hạn trả `401 TOKEN_EXPIRED` và chuyển về `/login` | Token JWT có `exp` ở quá khứ | Gửi `GET /api/auth/me` với token hết hạn; trên FE thao tác khi token hết hạn | Backend trả `401` (`errorCode = "TOKEN_EXPIRED"`); Frontend xóa phiên, điều hướng `/login` và hiện cảnh báo hết phiên. | Cao |
| **TC-PB02-08** | Backend tự gán danh tính từ JWT (thay danh tính demo Sprint 01) | Đăng nhập tài khoản `admin` (`QT-001`) | Gọi `POST /api/contracts` có cố tình gửi kèm `createdBy = "Fake"` | `201 Created`; trường `createdBy` lưu chính xác `"QT-001 \| Quản trị hệ thống"`, bỏ qua `createdBy` từ body. | Cao |

---

## 3. Kịch bản Kiểm thử `PB-03` — Quản lý Người dùng & Phân quyền RBAC

| Mã TC | Tên kịch bản | Tiền điều kiện | Bước thực hiện / Dữ liệu đầu vào | Kết quả mong đợi | Mức độ |
| :---: | :--- | :--- | :--- | :--- | :---: |
| **TC-PB03-01** | Admin xem danh sách, lọc theo vai trò và trạng thái người dùng | Đăng nhập `Admin` | `GET /api/users?role=Sales&status=Active&page=1&pageSize=10` | `200 OK` (`PagedResult`); trả đúng danh sách người dùng `Sales` đang `Active`. | Cao |
| **TC-PB03-02** | Admin tạo mới người dùng hợp lệ với 1 trong 6 vai trò | Đăng nhập `Admin` | `POST /api/users` với `employeeCode = "NV-KD-009"`, `username = "lan.tran"`, `role = "Sales"`, mật khẩu mạnh `"Lan@2026"` | `201 Created`; người dùng lưu trong bảng `users` với `password_hash` PBKDF2 (không lưu plain text), đăng nhập ngay được bằng `lan.tran / Lan@2026`. | Cao |
| **TC-PB03-03** | Chặn tạo người dùng khi trùng `username`, `email` hoặc `employeeCode` | `an.nguyen` đã tồn tại | Gửi `POST /api/users` trùng lần lượt `username`, `email`, `employeeCode` | `409 Conflict` (`errorCode = "USER_CONFLICT"`), không tạo bản ghi trùng. | Cao |
| **TC-PB03-04** | Kiểm tra validation mật khẩu yếu và vai trò ngoài 6 vai trò chuẩn | Đăng nhập `Admin` | `POST /api/users` với `password = "12345"` hoặc `role = "SuperHero"` | `400 Bad Request` (`ValidationProblemDetails`) liệt kê rõ lỗi theo trường. | Cao |
| **TC-PB03-05** | Admin cập nhật thông tin & thay đổi vai trò người dùng | Đăng nhập `Admin`, user `lan.tran` tồn tại | `PUT /api/users/{id}` đổi `role` từ `Sales` sang `Legal`, đổi phòng ban | `200 OK`; lần đăng nhập tiếp theo của `lan.tran` nhận JWT có `role = "Legal"` và bị chặn `POST /api/contracts` (`403`). | Cao |
| **TC-PB03-06** | Admin khóa tài khoản và thu hồi quyền truy cập tức thì | User `lan.tran` vừa lấy token hợp lệ; Admin gọi khóa | Admin gọi `PATCH /api/users/{id}/status` `{ "status": "Locked" }`; sau đó `lan.tran` dùng token cũ gọi `GET /api/contracts` | Khóa trả `200 OK`; request dùng token cũ của `lan.tran` bị chặn ngay với `403 ACCOUNT_LOCKED`. | Cao |
| **TC-PB03-07** | Admin mở khóa tài khoản đã khóa | User `lan.tran` đang `Locked` | `PATCH /api/users/{id}/status` `{ "status": "Active" }` | `200 OK`; `lan.tran` đăng nhập lại thành công bình thường. | Trung bình |
| **TC-PB03-08** | Chặn Admin tự khóa chính tài khoản đang đăng nhập | Đăng nhập `Admin` (`id = adminId`) | `PATCH /api/users/{adminId}/status` `{ "status": "Locked" }` | `422 Unprocessable Entity` (`errorCode = "SELF_LOCK_FORBIDDEN"`), tài khoản Admin vẫn `Active`. | Cao |
| **TC-PB03-09** | Chặn 5 vai trò ngoài `Admin` truy cập `/api/users/**` | Lần lượt đăng nhập `Sales`, `Operations`, `Accounting`, `Legal`, `Management` | Gọi `GET /api/users`, `POST /api/users` | Toàn bộ 5 vai trò đều bị chặn `403 Forbidden` (`ProblemDetails`, `errorCode = "FORBIDDEN"`). | Cao |
| **TC-PB03-10** | Chặn `Operations`, `Accounting`, `Legal`, `Management` tạo/sửa hợp đồng & khách hàng | Đăng nhập từng vai trò trong 4 vai trò trên | Gọi `POST /api/contracts`, `PUT /api/contracts/{id}`, `POST /api/customers` | Toàn bộ trả `403 Forbidden` (`errorCode = "FORBIDDEN"`). | Cao |
| **TC-PB03-11** | Cho phép tất cả 6 vai trò xem danh sách/chi tiết hợp đồng & danh mục khách hàng | Đăng nhập đủ 6 vai trò | Gọi `GET /api/contracts`, `GET /api/customers` | Toàn bộ 6 vai trò đều nhận `200 OK`. | Cao |

---

## 4. Kịch bản Kiểm thử `PB-04` — Quản lý Khách hàng

| Mã TC | Tên kịch bản | Tiền điều kiện | Bước thực hiện / Dữ liệu đầu vào | Kết quả mong đợi | Mức độ |
| :---: | :--- | :--- | :--- | :--- | :---: |
| **TC-PB04-01** | Nhân viên Kinh doanh tạo khách hàng mới hợp lệ | Đăng nhập `Sales` | `POST /api/customers` đủ `customerCode = "KH-ABC-010"`, `companyName`, `taxCode`, `legalRepresentative`, `contactPerson`, `contactEmail`, `contactPhone`, `address` | `201 Created`; `status = "Active"`, xuất hiện ngay trong `GET /api/customers?activeOnly=true`. | Cao |
| **TC-PB04-02** | Chặn tạo khách hàng trùng `customerCode` (không phân biệt hoa thường) | `KH-ABC-001` đã tồn tại | `POST /api/customers` với `customerCode = "kh-abc-001"` | `409 Conflict` (`errorCode = "CUSTOMER_CODE_EXISTS"`). | Cao |
| **TC-PB04-03** | Kiểm tra validation khi thiếu trường bắt buộc hoặc email/MST sai định dạng | Đăng nhập `Sales` | `POST /api/customers` thiếu `legalRepresentative`, `taxCode = "abc"`, `contactEmail = "sai-email"` | `400 Bad Request` (`ValidationProblemDetails`) chỉ rõ từng trường lỗi. | Cao |
| **TC-PB04-04** | Cập nhật thông tin khách hàng hợp lệ | Khách hàng `KH-ABC-010` tồn tại | `PUT /api/customers/{id}` sửa `companyName`, `legalRepresentative`, `address` | `200 OK`; dữ liệu cập nhật bền vững trong PostgreSQL, `updatedAt` khác null. | Cao |
| **TC-PB04-05** | Chặn cập nhật `customerCode` sang mã đã thuộc khách hàng khác | Có `KH-ABC-001` và `KH-ABC-010` | `PUT /api/customers/{id-010}` đổi `customerCode = "KH-ABC-001"` | `409 Conflict` (`errorCode = "CUSTOMER_CODE_EXISTS"`). | Cao |
| **TC-PB04-06** | Tạm ngưng khách hàng (`Inactive`) | Khách hàng `KH-ABC-010` đang `Active` | `PATCH /api/customers/{id}/status` `{ "status": "Inactive", "note": "Tạm ngưng" }` | `200 OK`; `status = "Inactive"`; khách hàng biến mất khỏi `GET /api/customers?activeOnly=true`. | Cao |
| **TC-PB04-07** | Chặn tạo hoặc sửa hợp đồng dùng khách hàng vừa tạm ngưng | `KH-ABC-010` đang `Inactive` | Gọi `POST /api/contracts` và `PUT /api/contracts/{id}` với `customerId = id-010` | `422 Unprocessable Entity` (`errorCode = "CUSTOMER_INACTIVE"`). | Cao |
| **TC-PB04-08** | Kích hoạt lại khách hàng tạm ngưng (`Active`) | `KH-ABC-010` đang `Inactive` | `PATCH /api/customers/{id}/status` `{ "status": "Active" }` | `200 OK`; khách hàng quay lại danh sách `activeOnly=true` và tạo được hợp đồng mới. | Trung bình |
| **TC-PB04-09** | Tìm kiếm & lọc danh sách khách hàng theo từ khóa và trạng thái | Có nhiều khách hàng Active & Inactive | `GET /api/customers?activeOnly=false&search=Á Châu&status=Active` | `200 OK`; chỉ trả đúng khách hàng khớp từ khóa và trạng thái `Active`. | Trung bình |

---

## 5. Kịch bản Kiểm thử `PB-05` — Danh sách, Tìm kiếm, Phân trang & Chi tiết Hợp đồng

| Mã TC | Tên kịch bản | Tiền điều kiện | Bước thực hiện / Dữ liệu đầu vào | Kết quả mong đợi | Mức độ |
| :---: | :--- | :--- | :--- | :--- | :---: |
| **TC-PB05-01** | Truy vấn danh sách hợp đồng có phân trang chuẩn | Đã tạo >= 12 hợp đồng trong DB | `GET /api/contracts?page=1&pageSize=5` và `page=2&pageSize=5` | `200 OK`; `items.length == 5`, không trùng bản ghi giữa trang 1 và trang 2, `totalItems >= 12`, `totalPages = ceil(totalItems / 5)`. | Cao |
| **TC-PB05-02** | Tìm kiếm chính xác theo mã hợp đồng (`contractCode`) | Có hợp đồng `HD-2026-001` | `GET /api/contracts?search=HD-2026-001` | `200 OK`; chỉ trả về hợp đồng `HD-2026-001`. | Cao |
| **TC-PB05-03** | Tìm kiếm theo tên hợp đồng hoặc tên khách hàng (không phân biệt hoa thường) | Có hợp đồng chứa `"container"` | `GET /api/contracts?search=CONTAINER` | `200 OK`; trả về tất cả hợp đồng có tên hoặc tên khách hàng chứa `"container"`. | Cao |
| **TC-PB05-04** | Lọc kết hợp theo `customerId` và `status` | Có nhiều hợp đồng khác khách hàng & trạng thái | `GET /api/contracts?customerId={kh1}&status=Draft` | `200 OK`; mọi phần tử thỏa đồng thời `customerId == kh1` và `status == "Draft"`. | Cao |
| **TC-PB05-05** | Trạng thái rỗng khi không có bản ghi khớp | Không có hợp đồng khớp từ khóa | `GET /api/contracts?search=KHONG_TON_TAI_XYZ` | `200 OK`; `items = []`, `totalItems = 0`, `totalPages = 0`; UI hiển thị thông báo rỗng và nút Xóa bộ lọc. | Cao |
| **TC-PB05-06** | Boundary tham số phân trang (`page <= 0`, `pageSize > 100`) | Đã đăng nhập | `GET /api/contracts?page=0&pageSize=500` | Backend chuẩn hóa an toàn (`page = 1`, `pageSize <= 100`) hoặc trả `400`, không gây lỗi `500`. | Trung bình |
| **TC-PB05-07** | Xem chi tiết hợp đồng kèm danh sách tệp đính kèm | Hợp đồng đã có 2 tệp đính kèm | `GET /api/contracts/{id}` | `200 OK`; trả đủ thông tin hợp đồng, khách hàng, `createdBy`, `updatedBy`, `attachments` (2 phần tử). | Cao |
| **TC-PB05-08** | Tải xuống tệp đính kèm thật từ màn hình Chi tiết hợp đồng | Hợp đồng đã upload file `.pdf` | `GET /api/contracts/{id}/attachments/{attachmentId}/download` | `200 OK`; `Content-Type: application/pdf`, dung lượng byte khớp tệp gốc đã tải lên. | Cao |

---

## 6. Kịch bản Kiểm thử `PB-06` — Chỉnh sửa Hợp đồng theo Quy tắc `CTR-01`

| Mã TC | Tên kịch bản | Tiền điều kiện | Bước thực hiện / Dữ liệu đầu vào | Kết quả mong đợi | Mức độ |
| :---: | :--- | :--- | :--- | :--- | :---: |
| **TC-PB06-01** | Chỉnh sửa thành công hợp đồng ở trạng thái `Draft` | Đăng nhập `Sales`, có HĐ ở `Draft` | `PUT /api/contracts/{id}` đổi tên, giá trị, điều khoản, thời gian hiệu lực | `200 OK`; thông tin mới lưu trong DB, `contractCode`/`status`/`createdBy` không đổi, `updatedBy = "NV-KD-001 \| Nguyễn Văn An"`, `updatedAt` cập nhật UTC. | Cao |
| **TC-PB06-02** | Chỉnh sửa thành công hợp đồng ở trạng thái `RevisionRequested` | Có HĐ đang ở `RevisionRequested` | `PUT /api/contracts/{id}` với dữ liệu hợp lệ | `200 OK`; cập nhật thành công và giữ trạng thái `RevisionRequested`. | Cao |
| **TC-PB06-03** | Chặn chỉnh sửa hợp đồng ở `Submitted`, `UnderReview`, `Approved`, `Active`, `Expired`, `Cancelled` (`CTR-01`) | Lần lượt thiết lập HĐ ở từng trạng thái trên | `PUT /api/contracts/{id}` | Toàn bộ trả **`422 Unprocessable Entity`** (`errorCode = "CONTRACT_EDIT_FORBIDDEN"`), dữ liệu DB không thay đổi. | Cao |
| **TC-PB06-04** | Chặn chỉnh sửa trực tiếp hợp đồng đã bị `Rejected` (`CTR-01`, `CTR-04`) | Có HĐ ở trạng thái `Rejected` | `PUT /api/contracts/{id}` | Trả **`422 Unprocessable Entity`** (`errorCode = "CONTRACT_EDIT_FORBIDDEN"`). | Cao |
| **TC-PB06-05** | Chặn tải thêm hoặc xóa tệp đính kèm trên hợp đồng không ở `Draft`/`RevisionRequested` | HĐ đang ở trạng thái `Approved` hoặc `Active` | Gọi `POST /api/contracts/{id}/attachments` và `DELETE /api/contracts/{id}/attachments/{attId}` | Cả 2 trả `422 Unprocessable Entity` (`errorCode = "CONTRACT_EDIT_FORBIDDEN"`). | Cao |
| **TC-PB06-06** | Xóa tệp đính kèm hợp lệ trên hợp đồng `Draft` | HĐ `Draft` có tệp đính kèm | `DELETE /api/contracts/{id}/attachments/{attId}` | `204 No Content`; tệp bị xóa khỏi bảng `contract_attachments` và xóa tệp vật lý trên đĩa. | Trung bình |
| **TC-PB06-07** | Kiểm tra validation khi sửa (`effectiveFrom > effectiveTo`, `contractValue <= 0` hoặc > 2 số thập phân) | HĐ ở trạng thái `Draft` | `PUT /api/contracts/{id}` với giá trị `0.001` hoặc ngày sai | `400 Bad Request` (`ValidationProblemDetails`), dữ liệu gốc không bị ghi đè. | Cao |
| **TC-PB06-08** | Lưu tạm form chỉnh sửa trên Frontend & Modal xác nhận khi nhấn Hủy | Mở `/contracts/:id/edit`, sửa tên hợp đồng nhưng chưa bấm Lưu | Chuyển tab rồi quay lại; bấm nút **Hủy** | Dữ liệu gõ dở được khôi phục từ `sessionStorage`; bấm Hủy hiện Modal xác nhận trước khi thoát. | Trung bình |

---

## 7. Kịch bản Kiểm thử `PB-07` — Nhật ký & Truy vết Thao tác (`audit_logs`)

| Mã TC | Tên kịch bản | Tiền điều kiện | Bước thực hiện / Dữ liệu đầu vào | Kết quả mong đợi | Mức độ |
| :---: | :--- | :--- | :--- | :--- | :---: |
| **TC-PB07-01** | Tự động ghi `AuditLog` khi tạo hợp đồng mới | Đăng nhập `Sales` | Gọi `POST /api/contracts` tạo hợp đồng mới | Bảng `audit_logs` sinh đúng 1 dòng `entityType = "Contract"`, `action = "CREATE"`, `previousStatus = null`, `newStatus = "Draft"`, `actorName = "NV-KD-001 \| Nguyễn Văn An"`, `newValuesJson != null`. | Cao |
| **TC-PB07-02** | Tự động ghi `AuditLog` đầy đủ trước/sau khi chỉnh sửa hợp đồng | Hợp đồng `Draft` có giá trị `100,000,000` | Gọi `PUT /api/contracts/{id}` đổi giá trị thành `150,000,000` | `audit_logs` thêm 1 dòng `action = "UPDATE"`, `oldValuesJson` chứa `100000000`, `newValuesJson` chứa `150000000`, bản ghi `CREATE` cũ không bị thay đổi. | Cao |
| **TC-PB07-03** | Snapshot `audit_logs` độc lập với dữ liệu hiển thị hiện tại | Sửa hợp đồng 2 lần liên tiếp (Lần 1: Tên A -> Tên B; Lần 2: Tên B -> Tên C) | Truy vấn 3 bản ghi `audit_logs` của hợp đồng đó | Lịch sử giữ nguyên đủ 3 mốc: `CREATE (Tên A)`, `UPDATE (A -> B)`, `UPDATE (B -> C)` dù bảng `contracts` hiện chỉ còn `Tên C`. | Cao |
| **TC-PB07-04** | Tự động ghi `AuditLog` khi thêm/xóa tệp, tạo/sửa/tạm ngưng khách hàng & quản lý người dùng | Thực hiện các thao tác tương ứng | Kiểm tra `GET /api/audit-logs` | Mỗi thao tác sinh đủ bản ghi `UPLOAD_ATTACHMENT`, `DELETE_ATTACHMENT`, `CREATE`/`UPDATE`/`STATUS_CHANGE` tương ứng với `entityType` chính xác. | Cao |
| **TC-PB07-05** | Kiểm chứng phân quyền tra cứu `GET /api/audit-logs` | Lần lượt đăng nhập `Management`, `Admin` và 4 vai trò còn lại (`Sales`, `Operations`, `Accounting`, `Legal`) | Gọi `GET /api/audit-logs?entityType=Contract` | `Management` và `Admin` nhận `200 OK` (`PagedResult` giảm dần theo `occurredAt`); 4 vai trò còn lại nhận `403 Forbidden`. | Cao |
| **TC-PB07-06** | Đảm bảo tính chất Append-Only (không tồn tại API sửa hoặc xóa nhật ký) | Đăng nhập `Admin` | Thử gửi `PUT /api/audit-logs/{id}` hoặc `DELETE /api/audit-logs/{id}` | Bị từ chối (`404 Not Found` hoặc `405 Method Not Allowed`), dữ liệu trong `audit_logs` tuyệt đối bất biến. | Cao |
