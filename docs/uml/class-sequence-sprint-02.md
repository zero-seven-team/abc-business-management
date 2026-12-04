# Thiết kế Kỹ thuật UML: Sơ đồ Lớp (Class Diagram) & Sơ đồ Tuần tự (Sequence Diagram) — Sprint 02

| Thông tin tài liệu | Chi tiết |
| :--- | :--- |
| **Dự án** | Hệ thống Quản trị Kinh doanh — Công ty ABC (`ABC Business Management`) |
| **Sprint** | Sprint 02 |
| **Hạng mục (Product Backlog)** | `PB-02 (#23)`, `PB-03 (#24)`, `PB-04 (#25)`, `PB-05 (#26)`, `PB-06 (#27)`, `PB-07 (#28)` |
| **Mã công việc** | `TASK-28` — Vẽ Class Diagram và Sequence Diagrams cho các luồng Sprint 02 (Issue `#37`) |
| **Người thực hiện** | Thạch Ý (`ThachY-23120411`) |
| **Tài liệu tham chiếu** | [`sprint-02-spec.md`](../specs/sprint-02-spec.md), [`use-case-sprint-02.md`](./use-case-sprint-02.md), [`class-sequence-PB01.md`](./class-sequence-PB01.md) |
| **Phiên bản** | `v1.0` |

---

## 1. Kiến trúc Mở rộng ở Sprint 02

Sprint 02 kế thừa trọn vẹn kiến trúc Clean Architecture 4 tầng từ Sprint 01 và mở rộng thêm 4 năng lực cốt lõi:
1. **Xác thực JWT & Phân quyền RBAC (`PB-02`, `PB-03`)**:
   - Bổ sung thực thể `User` (`users`), dịch vụ `ITokenService` (`JwtTokenService`), `IPasswordHashService` (`PasswordHashService` dùng PBKDF2-HMAC-SHA512), `ICurrentUserService` (`CurrentUserService`) đọc danh tính từ JWT Claims, và cấu hình `JwtBearerEvents` (`OnTokenValidated` kiểm tra trạng thái `Active` tức thì, `OnChallenge` & `OnForbidden` trả RFC 7807 `ProblemDetails`).
2. **Quản trị Người dùng & Danh mục Khách hàng (`PB-03`, `PB-04`)**:
   - Bổ sung `AuthController` / `AuthService`, `UsersController` / `UserService` (`Admin`), mở rộng `CustomersController` / `CustomerService` (CRUD đầy đủ + `legal_representative` + tạm ngưng/kích hoạt cho `Sales`/`Admin`).
3. **Danh sách Phân trang, Chi tiết, Chỉnh sửa Hợp đồng (`PB-05`, `PB-06`)**:
   - Mở rộng `ContractsController` / `ContractService` / `ContractAttachmentService` với tìm kiếm + phân trang (`PagedResult<ContractSummaryResponse>`), chỉnh sửa hợp đồng áp dụng nghiêm ngặt quy tắc `CTR-01` (chỉ `Draft` hoặc `RevisionRequested`), tải xuống và xóa tệp đính kèm.
4. **Nhật ký Truy vết Append-Only (`PB-07`)**:
   - Bổ sung thực thể độc lập `AuditLog` (`audit_logs`), dịch vụ `IAuditLogService` (`AuditLogService` ghi snapshot JSON trong cùng transaction `SaveChangesAsync`, chỉ thêm không sửa/xóa) và `AuditLogsController` (`GET /api/audit-logs` cho `Management`/`Admin`).

---

## 2. Sơ đồ Lớp Mở rộng (UML Class Diagram — Sprint 02)

```mermaid
classDiagram
    direction TB

    class BaseEntity {
        <<abstract>>
        +Guid Id
        +DateTime CreatedAt
        +DateTime? UpdatedAt
    }

    class User {
        +string EmployeeCode
        +string Username
        +string FullName
        +string Email
        +string PasswordHash
        +string Role
        +string Department
        +string Status
        +string ActorDisplay
    }

    class Customer {
        +string CustomerCode
        +string CompanyName
        +string TaxCode
        +string LegalRepresentative
        +string ContactPerson
        +string ContactEmail
        +string ContactPhone
        +string Address
        +string Status
        +ICollection~Contract~ Contracts
    }

    class Contract {
        +string ContractCode
        +string ContractName
        +Guid CustomerId
        +DateOnly EffectiveFrom
        +DateOnly EffectiveTo
        +decimal ContractValue
        +string Currency
        +string PaymentTerms
        +string ServiceTerms
        +string Status
        +string CreatedBy
        +string? UpdatedBy
        +Customer Customer
        +ICollection~ContractAttachment~ Attachments
    }

    class ContractAttachment {
        +Guid Id
        +Guid ContractId
        +string FileName
        +string StoredFileName
        +string FilePath
        +string ContentType
        +long FileSize
        +string UploadedBy
        +DateTime UploadedAt
    }

    class AuditLog {
        +Guid Id
        +string EntityType
        +Guid EntityId
        +string EntityCode
        +string Action
        +Guid? ActorId
        +string ActorName
        +string ActorRole
        +string? PreviousStatus
        +string? NewStatus
        +string? OldValuesJson
        +string? NewValuesJson
        +string? Note
        +string? TraceId
        +DateTime OccurredAt
    }

    class IAuthService {
        <<interface>>
        +LoginAsync(LoginRequest) Task~LoginResponse~
        +GetCurrentUserAsync() Task~UserResponse~
    }

    class IUserService {
        <<interface>>
        +GetUsersAsync(UserQueryRequest) Task~PagedResult~UserResponse~~
        +GetByIdAsync(Guid) Task~UserResponse~
        +CreateAsync(CreateUserRequest) Task~UserResponse~
        +UpdateAsync(Guid, UpdateUserRequest) Task~UserResponse~
        +UpdateStatusAsync(Guid, UpdateUserStatusRequest) Task~UserResponse~
    }

    class ICustomerService {
        <<interface>>
        +GetCustomersAsync(bool, string?, string?) Task~IReadOnlyList~CustomerResponse~~
        +GetByIdAsync(Guid) Task~CustomerResponse~
        +CreateAsync(CreateCustomerRequest) Task~CustomerResponse~
        +UpdateAsync(Guid, UpdateCustomerRequest) Task~CustomerResponse~
        +UpdateStatusAsync(Guid, UpdateCustomerStatusRequest) Task~CustomerResponse~
    }

    class IContractService {
        <<interface>>
        +GetContractsAsync(ContractQueryRequest) Task~PagedResult~ContractSummaryResponse~~
        +CreateDraftAsync(CreateContractRequest) Task~ContractDetailResponse~
        +GetByIdAsync(Guid) Task~ContractDetailResponse~
        +UpdateAsync(Guid, UpdateContractRequest) Task~ContractDetailResponse~
    }

    class IContractAttachmentService {
        <<interface>>
        +UploadAttachmentsAsync(Guid, IReadOnlyList~AttachmentFileUploadItem~) Task~UploadContractAttachmentsResponse~
        +DownloadAttachmentAsync(Guid, Guid) Task~AttachmentDownloadResult~
        +DeleteAttachmentAsync(Guid, Guid) Task
    }

    class IAuditLogService {
        <<interface>>
        +AddEntry(AuditLogEntryInput) void
        +RecordStandaloneAsync(AuditLogEntryInput) Task
        +GetLogsAsync(AuditLogQueryRequest) Task~PagedResult~AuditLogResponse~~
    }

    class ITokenService {
        <<interface>>
        +CreateAccessToken(User) TokenResult
    }

    class ICurrentUserService {
        <<interface>>
        +bool IsAuthenticated
        +Guid? UserId
        +string? Role
        +string ActorDisplay
    }

    BaseEntity <|-- User
    BaseEntity <|-- Customer
    BaseEntity <|-- Contract
    Customer "1" --> "0..*" Contract : owns
    Contract "1" *-- "0..*" ContractAttachment : contains

    IAuthService ..> User
    IAuthService ..> ITokenService
    IAuthService ..> IAuditLogService
    IUserService ..> User
    IUserService ..> IAuditLogService
    ICustomerService ..> Customer
    ICustomerService ..> IAuditLogService
    IContractService ..> Contract
    IContractService ..> ICurrentUserService
    IContractService ..> IAuditLogService
    IContractAttachmentService ..> ContractAttachment
    IContractAttachmentService ..> IAuditLogService
    IAuditLogService ..> AuditLog
```

---

## 3. Các Sơ đồ Tuần tự (UML Sequence Diagrams — Sprint 02)

### 3.1. Luồng Đăng nhập JWT & Xác thực Thu hồi Quyền tức thì (`PB-02`)

```mermaid
sequenceDiagram
    autonumber
    actor User as Nhân viên (Web UI)
    participant AuthCtrl as AuthController
    participant AuthSvc as AuthService
    participant DB as PostgreSQL (users, audit_logs)
    participant PwdSvc as PasswordHashService
    participant TokenSvc as JwtTokenService
    participant JwtMW as JwtBearerMiddleware

    User->>AuthCtrl: POST /api/auth/login {username, password}
    AuthCtrl->>AuthSvc: LoginAsync(request)
    AuthSvc->>DB: SELECT user WHERE username = lower(input) OR email = lower(input)
    alt Không tìm thấy hoặc sai mật khẩu
        AuthSvc->>PwdSvc: VerifyPassword(user, hash, password) -> false
        AuthSvc-->>User: 401 ProblemDetails (INVALID_CREDENTIALS)
    else Tài khoản bị khóa (Status == Locked)
        AuthSvc-->>User: 403 ProblemDetails (ACCOUNT_LOCKED)
    else Hợp lệ & Active
        AuthSvc->>TokenSvc: CreateAccessToken(user) [HS256, 60m]
        TokenSvc-->>AuthSvc: {accessToken, expiresAt}
        AuthSvc->>DB: INSERT INTO audit_logs (EntityType=Auth, Action=LOGIN)
        AuthSvc-->>User: 200 OK {accessToken, expiresAt, user}
    end

    Note over User,JwtMW: Request tiếp theo có Header Authorization: Bearer <token>
    User->>JwtMW: GET /api/contracts (Bearer token)
    JwtMW->>JwtMW: Xác thực chữ ký HS256, Issuer, Audience, Exp (ClockSkew=0)
    alt Token hết hạn
        JwtMW-->>User: 401 ProblemDetails (TOKEN_EXPIRED)
    else Chữ ký hợp lệ
        JwtMW->>DB: SELECT status FROM users WHERE id = sub
        alt User đã bị Admin khóa (Status == Locked)
            JwtMW-->>User: 403 ProblemDetails (ACCOUNT_LOCKED)
        else User Active & đúng Role
            JwtMW-->>User: Cho phép thực thi Controller
        end
    end
```

### 3.2. Luồng Quản trị Người dùng & Khóa Tài khoản (`PB-03`)

```mermaid
sequenceDiagram
    autonumber
    actor Admin as Quản trị viên (Role=Admin)
    participant UsersCtrl as UsersController
    participant UserSvc as UserService
    participant CurrentUser as CurrentUserService
    participant AuditSvc as AuditLogService
    participant DB as PostgreSQL (users, audit_logs)

    Admin->>UsersCtrl: PATCH /api/users/{id}/status {status: "Locked", note}
    UsersCtrl->>UserSvc: UpdateStatusAsync(id, request)
    UserSvc->>DB: SELECT user WHERE id = {id}
    alt Không tồn tại
        UserSvc-->>Admin: 404 ProblemDetails (USER_NOT_FOUND)
    else Tự khóa tài khoản đang đăng nhập (id == CurrentUser.UserId)
        UserSvc->>CurrentUser: UserId
        UserSvc-->>Admin: 422 ProblemDetails (SELF_LOCK_FORBIDDEN)
    else Hợp lệ
        UserSvc->>AuditSvc: AddEntry(EntityType=User, Action=STATUS_CHANGE, oldStatus, newStatus, note)
        UserSvc->>DB: BEGIN TX -> UPDATE users SET status='Locked' + INSERT audit_logs -> COMMIT
        UserSvc-->>Admin: 200 OK UserResponse
    end
```

### 3.3. Luồng Tạo, Cập nhật & Tạm ngưng Khách hàng (`PB-04`)

```mermaid
sequenceDiagram
    autonumber
    actor Sales as Nhân viên Kinh doanh (Sales / Admin)
    participant CustCtrl as CustomersController
    participant CustSvc as CustomerService
    participant AuditSvc as AuditLogService
    participant DB as PostgreSQL (customers, audit_logs)

    Sales->>CustCtrl: POST /api/customers {customerCode, companyName, taxCode, legalRepresentative, ...}
    CustCtrl->>CustSvc: CreateAsync(request)
    CustSvc->>CustSvc: CustomerValidator.Validate(request)
    CustSvc->>DB: EXISTS customers WHERE upper(customer_code) = code
    alt Mã khách hàng đã tồn tại
        CustSvc-->>Sales: 409 ProblemDetails (CUSTOMER_CODE_EXISTS)
    else Hợp lệ
        CustSvc->>AuditSvc: AddEntry(EntityType=Customer, Action=CREATE, newValues)
        CustSvc->>DB: INSERT customers + INSERT audit_logs (1 transaction)
        CustSvc-->>Sales: 201 Created CustomerResponse
    end

    Note over Sales,DB: Tạm ngưng khách hàng
    Sales->>CustCtrl: PATCH /api/customers/{id}/status {status: "Inactive", note}
    CustCtrl->>CustSvc: UpdateStatusAsync(id, request)
    CustSvc->>AuditSvc: AddEntry(EntityType=Customer, Action=STATUS_CHANGE, Active -> Inactive)
    CustSvc->>DB: UPDATE customers SET status='Inactive' + INSERT audit_logs
    CustSvc-->>Sales: 200 OK CustomerResponse (tự loại khỏi activeOnly=true)
```

### 3.4. Luồng Danh sách Phân trang, Chỉnh sửa Hợp đồng (`CTR-01`) & Ghi Audit Log (`PB-05`, `PB-06`, `PB-07`)

```mermaid
sequenceDiagram
    autonumber
    actor Sales as Nhân viên Kinh doanh (Sales / Admin)
    participant Ctrl as ContractsController
    participant Svc as ContractService
    participant CurrentUser as CurrentUserService
    participant AuditSvc as AuditLogService
    participant DB as PostgreSQL (contracts, customers, audit_logs)

    Sales->>Ctrl: GET /api/contracts?search=HD-2026&status=Draft&page=1&pageSize=10
    Ctrl->>Svc: GetContractsAsync(query)
    Svc->>DB: SELECT COUNT(*) + SELECT paged rows JOIN customers (ILike)
    Svc-->>Sales: 200 OK PagedResult<ContractSummaryResponse>

    Note over Sales,DB: Chỉnh sửa hợp đồng áp dụng quy tắc CTR-01
    Sales->>Ctrl: PUT /api/contracts/{id} {contractName, customerId, effectiveFrom, effectiveTo, contractValue, ...}
    Ctrl->>Svc: UpdateAsync(id, request)
    Svc->>DB: SELECT contract INCLUDE customer, attachments WHERE id = {id}
    alt Không tìm thấy hợp đồng
        Svc-->>Sales: 404 ProblemDetails (CONTRACT_NOT_FOUND)
    else Status không thuộc {Draft, RevisionRequested} (vi phạm CTR-01)
        Svc-->>Sales: 422 ProblemDetails (CONTRACT_EDIT_FORBIDDEN)
    else Được phép chỉnh sửa
        Svc->>Svc: CreateContractValidator.Validate(request)
        Svc->>DB: SELECT customer WHERE id = customerId
        alt Khách hàng không tồn tại hoặc Inactive
            Svc-->>Sales: 404 CUSTOMER_NOT_FOUND / 422 CUSTOMER_INACTIVE
        else Dữ liệu hợp lệ
            Svc->>Svc: Chụp oldSnapshot trước khi cập nhật
            Svc->>CurrentUser: ActorDisplay (từ JWT Claims)
            Svc->>Svc: Cập nhật trường hợp đồng + updatedBy + updatedAt (UTC)
            Svc->>AuditSvc: AddEntry(EntityType=Contract, Action=UPDATE, oldSnapshot, newSnapshot, note)
            Svc->>DB: UPDATE contracts + INSERT audit_logs (cùng 1 transaction)
            Svc-->>Sales: 200 OK ContractDetailResponse
        end
    end
```

---

## 4. Ràng buộc Tính toàn vẹn Giao dịch & Bảo mật
- **Atomic Audit Trail**: Mọi thao tác ghi (`Create`, `Update`, `StatusChange`, `UploadAttachment`, `DeleteAttachment`) đều đính kèm bản ghi `AuditLog` vào cùng `ApplicationDbContext` và xác nhận bằng một lệnh `SaveChangesAsync()` duy nhất. Nếu thao tác chính thất bại hoặc gặp xung đột mã hợp đồng (`23505`), bản ghi audit tạm cũng được gỡ bỏ (`Detached`), bảo đảm không bao giờ ghi nhật ký giả hoặc thiếu nhật ký.
- **Immutability (`PB-07`)**: Không định nghĩa phương thức cập nhật hay xóa trên `IAuditLogService` và `AuditLogsController`; mọi truy vấn `GET /api/audit-logs` đều chạy `AsNoTracking()` và giới hạn quyền `[Authorize(Roles = "Management,Admin")]`.
- **RBAC nhất quán hai lớp**: Lớp API khóa chặt bằng `[Authorize]` / `[Authorize(Roles = ...)]`, lớp giao diện đồng bộ ẩn/vô hiệu hóa chức năng không thuộc vai trò phòng ban.
