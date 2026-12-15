# Mô hình hóa Use Case UML & Đặc tả Kịch bản Nghiệp vụ
## Phạm vi: Sprint 03 — Cấu hình Loại hồ sơ, Quy trình Phê duyệt Động 2 Tầng, Gửi duyệt & Phê duyệt Hợp đồng (`PB-08`, `PB-09`, `PB-10`)

| Thuộc tính | Nội dung chi tiết |
| :--- | :--- |
| **Mã Product Backlog** | `PB-08` (`#66`), `PB-09` (`#67`), `PB-10` (`#68`) |
| **Thuộc Sprint** | `Sprint 03` (Milestone `#3`) |
| **Mã công việc (Task)** | `TASK-40` — Thiết kế sơ đồ Use Case Sprint 03 và lập Đề xuất phạm vi AI Agent (`PB-15`) |
| **Liên kết GitHub Issues** | Issues `#66..#69`, Issue `#72` (`TASK-40`) |
| **Người thực hiện** | Nguyễn Khả Như (`KN12345N`) — Phân tích Nghiệp vụ (BA) |
| **Tài liệu tham chiếu** | `docs/specs/sprint-03-spec.md` (`TASK-39`), `docs/uml/use-case-sprint-02.md` |

---

## 1. Tác nhân (Actors) và Danh sách Use Case Sprint 03

### 1.1. Danh sách Tác nhân
| STT | Tác nhân | Mã vai trò | Phạm vi tham gia trong Sprint 03 |
| :---: | :--- | :---: | :--- |
| 1 | **Quản trị Hệ thống** | `Admin` | Cấu hình danh mục loại hồ sơ (`DocumentType`), tạo/chỉnh sửa/kích hoạt quy trình phê duyệt động (`WorkflowDefinition`), gán vai trò & người xử lý mặc định; hỗ trợ gửi duyệt/nhân bản hợp đồng và xử lý duyệt nếu chính mình là assignee của bước. |
| 2 | **Nhân viên Kinh doanh** | `Sales` | Gửi duyệt hợp đồng (`Draft` / `RevisionRequested`) kèm `Idempotency-Key` và chọn người xử lý cho bước cho phép; xem tiến độ duyệt; nhân bản hợp đồng `Rejected` tạo bản nháp mới (`CTR-04`). |
| 3 | **Người duyệt Bước 1 (Pháp chế)** | `Legal` *(hoặc vai trò được cấu hình)* | Xem danh sách hồ sơ đang chờ mình duyệt (`/approvals`), mở chi tiết hợp đồng và thực hiện **Phê duyệt**, **Từ chối** hoặc **Yêu cầu chỉnh sửa** tại bước được giao đúng tên mình (`APR-01`). |
| 4 | **Người duyệt Bước cuối (Ban Giám đốc)** | `Management` *(gồm `BGD-001` & `BGD-002`)* | Xử lý bước phê duyệt được giao đúng cho mình (`APR-01`); bước cuối được duyệt chuyển hợp đồng sang `Approved` (`APR-05`). Bị chặn `403` nếu cố xử lý hồ sơ giao cho Ban Giám đốc khác. |
| 5 | **Nhân viên (Tổng quát)** | Toàn bộ 6 vai trò | Xem cấu hình quy trình đang áp dụng và theo dõi tiến độ/lịch sử phê duyệt trên chi tiết hợp đồng. |

### 1.2. Danh sách Use Case Sprint 03 (`UC-12` .. `UC-18`)
| Mã UC | Tên Use Case | Liên kết PB | Quan hệ UML |
| :---: | :--- | :---: | :--- |
| **UC-12** | Quản lý danh mục loại hồ sơ (`DocumentType`) | `PB-08` | `<<include>>` UC-02, UC-10 |
| **UC-13** | Cấu hình & kích hoạt quy trình phê duyệt động (`WorkflowDefinition`) | `PB-08` | `<<include>>` UC-02, UC-10 |
| **UC-14** | Gửi duyệt hợp đồng chống double-submit (`CTR-02`, `CTR-03`) | `PB-09` | `<<include>>` UC-02, UC-10 |
| **UC-15** | Nhân bản hợp đồng bị từ chối tạo bản nháp mới (`CTR-04`) | `PB-09`, `PB-10` | `<<extend>>` UC-08, `<<include>>` UC-10 |
| **UC-16** | Xem danh sách hồ sơ chờ tôi duyệt & tiến độ bước duyệt | `PB-10` | `<<include>>` UC-02 |
| **UC-17** | Phê duyệt bước được giao (`APR-01`, `APR-02`, `APR-05`) | `PB-10` | `<<extend>>` UC-16, `<<include>>` UC-10 |
| **UC-18** | Từ chối hoặc Yêu cầu chỉnh sửa hồ sơ (`APR-01..04`) | `PB-10` | `<<extend>>` UC-16, `<<include>>` UC-10 |

---

## 2. Sơ đồ Use Case Tổng thể Sprint 03

### 2.1. Biểu diễn trực quan (Mermaid Flowchart)

```mermaid
flowchart LR
    Employee(["Nhân viên<br/>(6 phòng ban)"])
    Sales(["Nhân viên Kinh doanh<br/>(Sales)"])
    Approver(["Người được giao duyệt<br/>(Legal / Management / Assignee)"])
    Admin(["Quản trị Hệ thống<br/>(Admin)"])

    Sales -.->|"kế thừa"| Employee
    Approver -.->|"kế thừa"| Employee
    Admin -.->|"kế thừa"| Employee

    subgraph System["Hệ thống Quản trị Kinh doanh ABC — Phạm vi Sprint 03"]
        UC12(["UC-12: Quản lý loại hồ sơ (DocumentType)"])
        UC13(["UC-13: Cấu hình & kích hoạt Workflow động"])
        UC14(["UC-14: Gửi duyệt hợp đồng (CTR-02/03)"])
        UC15(["UC-15: Nhân bản hợp đồng Rejected (CTR-04)"])
        UC16(["UC-16: Xem hộp việc Chờ tôi duyệt & tiến độ"])
        UC17(["UC-17: Phê duyệt bước được giao (APR-01/02/05)"])
        UC18(["UC-18: Từ chối / Yêu cầu chỉnh sửa (APR-03/04)"])
        UC10(["UC-10: Ghi nhận Audit Log (Append-Only)"])

        UC17 -. "«extend»" .-> UC16
        UC18 -. "«extend»" .-> UC16

        UC12 -. "«include»" .-> UC10
        UC13 -. "«include»" .-> UC10
        UC14 -. "«include»" .-> UC10
        UC15 -. "«include»" .-> UC10
        UC17 -. "«include»" .-> UC10
        UC18 -. "«include»" .-> UC10
    end

    Admin --> UC12
    Admin --> UC13
    Admin --> UC14
    Admin --> UC15
    Sales --> UC14
    Sales --> UC15
    Employee --> UC16
    Approver --> UC17
    Approver --> UC18
```

### 2.2. Mã nguồn PlantUML chuẩn

```plantuml
@startuml Sprint03_UseCase_Diagram
left to right direction
skinparam packageStyle rectangle

actor "Nhân viên (6 phòng ban)" as Employee
actor "Nhân viên Kinh doanh" as Sales
actor "Người duyệt được giao\n(Legal / Management)" as Approver
actor "Quản trị Hệ thống" as Admin

Sales --|> Employee
Approver --|> Employee
Admin --|> Employee

rectangle "Hệ thống Quản trị Kinh doanh ABC — Sprint 03" {
  usecase "UC-12: Quản lý loại hồ sơ\n(DocumentType)" as UC12
  usecase "UC-13: Cấu hình & kích hoạt\nQuy trình phê duyệt động" as UC13
  usecase "UC-14: Gửi duyệt hợp đồng\n(CTR-02/03, Idempotency)" as UC14
  usecase "UC-15: Nhân bản hợp đồng Rejected\ntạo bản nháp mới (CTR-04)" as UC15
  usecase "UC-16: Xem danh sách Chờ tôi duyệt\nvà tiến độ phê duyệt" as UC16
  usecase "UC-17: Phê duyệt bước được giao\n(APR-01, APR-02, APR-05)" as UC17
  usecase "UC-18: Từ chối / Yêu cầu chỉnh sửa\n(APR-03, APR-04)" as UC18
  usecase "UC-10: Ghi nhận Audit Log\n(Append-Only)" as UC10

  UC17 ..> UC16 : <<extend>>
  UC18 ..> UC16 : <<extend>>

  UC12 ..> UC10 : <<include>>
  UC13 ..> UC10 : <<include>>
  UC14 ..> UC10 : <<include>>
  UC15 ..> UC10 : <<include>>
  UC17 ..> UC10 : <<include>>
  UC18 ..> UC10 : <<include>>
}

Admin --> UC12
Admin --> UC13
Admin --> UC14
Admin --> UC15
Sales --> UC14
Sales --> UC15
Employee --> UC16
Approver --> UC17
Approver --> UC18
@enduml
```

---

## 3. Đặc tả Chi tiết Các Use Case Trọng tâm (`UC-12` .. `UC-18`)

### 3.1. `UC-12` & `UC-13` — Quản lý Loại hồ sơ & Cấu hình Quy trình Phê duyệt Động (`PB-08`)
- **Tác nhân chính**: Quản trị Hệ thống (`Admin`).
- **Tiền điều kiện**: Đăng nhập hợp lệ với vai trò `Admin`.
- **Luồng chính (`UC-13`)**:
  1. Quản trị viên mở màn hình `/admin/workflows` và chọn một loại hồ sơ (VD: `CONTRACT — Hợp đồng dịch vụ`).
  2. Hệ thống hiển thị danh sách các phiên bản `WorkflowDefinition` hiện có (đánh dấu phiên bản đang kích hoạt `isActive = true`).
  3. Quản trị viên bấm **Tạo quy trình mới** hoặc **Chỉnh sửa**, khai báo tên quy trình và danh sách các bước theo thứ tự `1..N`: tên bước, vai trò yêu cầu (`requiredRole`), người xử lý mặc định (`defaultAssigneeUserId` thuộc đúng vai trò và đang `Active`), cờ cho phép đổi người xử lý lúc gửi duyệt (`allowReassign`).
  4. Hệ thống kiểm tra hợp lệ (`steps.Count >= 1`, `stepOrder` liên tiếp `1..N`, assignee đúng vai trò và `Active`).
  5. Khi kích hoạt quy trình mới, hệ thống tự động hủy kích hoạt phiên bản cũ của cùng `DocumentType` trong cùng transaction, lưu `AuditLog` (`CREATE`/`UPDATE`/`ACTIVATE`) và trả `200`/`201`.
- **Luồng ngoại lệ**:
  - Người dùng không thuộc vai trò `Admin` gọi API → `403 Forbidden`.
  - Chọn người xử lý mặc định bị khóa (`Locked`) hoặc sai vai trò → `422 INVALID_STEP_ASSIGNEE`.
  - Các `WorkflowInstance` đang chạy từ phiên bản cũ **không bị thay đổi** cấu trúc bước.

### 3.2. `UC-14` — Gửi duyệt Hợp đồng Chống Double-Submit (`PB-09`)
- **Tác nhân chính**: Nhân viên Kinh doanh (`Sales`) hoặc Quản trị (`Admin`).
- **Tiền điều kiện**: Hợp đồng tồn tại, trạng thái `Draft` hoặc `RevisionRequested`, khách hàng `Active`, có ít nhất 1 tệp đính kèm (`CTR-02`), tồn tại `WorkflowDefinition` đang kích hoạt cho `CONTRACT`.
- **Luồng chính**:
  1. Nhân viên mở Chi tiết hợp đồng (`/contracts/:id`), xem trước danh sách bước duyệt từ quy trình đang kích hoạt và (nếu bước có `allowReassign = true`) chọn người xử lý cụ thể (VD: chọn `BGD-001 | Võ Hoàng Huy` hoặc `BGD-002 | Nguyễn Thị Lan`).
  2. Giao diện sinh 1 `Idempotency-Key` duy nhất cho lượt gửi và gọi `POST /api/contracts/{id}/submit`.
  3. Backend mở transaction, khóa dòng hợp đồng (`SELECT ... FOR UPDATE`), kiểm tra `Idempotency-Key`: nếu đã tồn tại instance khớp `(CONTRACT, contractId, idempotencyKey)` → trả lại đúng instance đó (`200 OK`, `isIdempotentReplay = true`).
  4. Backend kiểm tra toàn bộ điều kiện `CTR-02`, `CTR-03`, `CTR-04`, xác thực assignee từng bước, tạo 1 `WorkflowInstance` (`status = InProgress`, `currentStepOrder = 1`) và `N` bản ghi `WorkflowStepInstance` (bước 1 `InProgress`, bước `2..N` `Pending`).
  5. Cập nhật `Contract.Status = Submitted`, ghi `AuditLog` (`action = SUBMIT`) và commit transaction.
- **Luồng ngoại lệ**:
  - Hợp đồng ở trạng thái `Rejected` → `422 CONTRACT_REJECTED_IMMUTABLE` (gợi ý dùng `UC-15` nhân bản bản nháp mới).
  - Hợp đồng ở `Submitted` / `UnderReview` / `Approved` / `Active` → `422 CONTRACT_SUBMIT_FORBIDDEN` hoặc `409 WORKFLOW_ALREADY_IN_PROGRESS`.
  - Hợp đồng chưa có tệp đính kèm → `422 CONTRACT_ATTACHMENT_REQUIRED`.
  - Khách hàng đã tạm ngưng (`Inactive`) → `422 CUSTOMER_INACTIVE`.
  - 2 yêu cầu gửi duyệt bắn đồng thời khác `Idempotency-Key` → chỉ 1 thành công, yêu cầu còn lại nhận `409 WORKFLOW_ALREADY_IN_PROGRESS`.

### 3.3. `UC-15` — Nhân bản Hợp đồng Bị Từ chối Tạo Bản nháp Mới (`CTR-04`)
- **Tác nhân chính**: Nhân viên Kinh doanh (`Sales`) hoặc Quản trị (`Admin`).
- **Tiền điều kiện**: Hợp đồng nguồn có trạng thái `Rejected`.
- **Luồng chính**:
  1. Tại màn hình Chi tiết hợp đồng `Rejected`, người dùng bấm **Tạo bản nháp mới từ hợp đồng này**.
  2. Backend kiểm tra trạng thái nguồn là `Rejected`, tạo hợp đồng mới với mã duy nhất `HD-YYYY-NNN`, trạng thái `Draft`, sao chép thông tin thương mại và ghi `AuditLog` (`action = CLONE`).
  3. Hệ thống điều hướng sang trang chỉnh sửa/chi tiết hợp đồng mới; bản `Rejected` cũ giữ nguyên không thay đổi.
- **Luồng ngoại lệ**:
  - Gọi nhân bản cho hợp đồng không ở trạng thái `Rejected` → `422 CONTRACT_CLONE_FORBIDDEN`.

### 3.4. `UC-16`, `UC-17`, `UC-18` — Theo dõi Hộp việc Chờ duyệt & Xử lý Phê duyệt / Từ chối / Yêu cầu chỉnh sửa (`PB-10`)
- **Tác nhân chính**: Người được giao ở bước hiện tại (`AssigneeUserId` — VD: Pháp chế ở Bước 1, Ban Giám đốc `BGD-001` hoặc `BGD-002` ở Bước 2).
- **Tiền điều kiện**: Hồ sơ đang có `WorkflowInstance` ở trạng thái `InProgress` và bước hiện tại (`currentStepOrder`) được giao cho đúng `currentUser.UserId`.
- **Luồng chính (`UC-17` — Phê duyệt)**:
  1. Người duyệt mở `/approvals` (`GET /api/approvals/pending`) chỉ thấy đúng các hồ sơ đang giao cho mình.
  2. Mở chi tiết hồ sơ, kiểm tra nội dung + tệp đính kèm, bấm **Phê duyệt** (nhập nhận xét tùy chọn).
  3. Backend mở transaction, khóa dòng `workflow_instances` (`SELECT ... FOR UPDATE`), kiểm tra tuần tự:
     - `instance.Status == InProgress` & `step.Status == InProgress` & `step.StepOrder == instance.CurrentStepOrder` (`APR-02`).
     - `step.AssigneeUserId == currentUser.UserId` (`APR-01`).
     - `expectedVersion` (nếu gửi kèm) khớp `step.Version` (chống xung đột).
  4. Ghi nhận `step.Status = Approved`, `decision = Approve`, `actedBy`, `actedAt`, `comment`, tăng `version`.
  5. Nếu còn bước kế tiếp: mở bước `stepOrder + 1` sang `InProgress`, cập nhật `instance.CurrentStepOrder`, chuyển hợp đồng sang `UnderReview`, ghi `AuditLog` (`APPROVE_STEP`).
  6. Nếu là bước cuối (`APR-05`): chuyển `instance.Status = Approved`, `completedAt = UtcNow`, chuyển hợp đồng sang `Approved`, ghi `AuditLog` (`APPROVE`).
- **Luồng thay thế (`UC-18` — Từ chối / Yêu cầu chỉnh sửa)**:
  - Bắt buộc nhập lý do (`>= 5` ký tự sau trim; thiếu trả `422 COMMENT_REQUIRED` — `APR-03`).
  - **Từ chối (`Reject`)**: bước hiện tại → `Rejected`, các bước sau → `Skipped`, `instance` → `Rejected`, Hợp đồng → `Rejected`, ghi `AuditLog` (`REJECT`).
  - **Yêu cầu chỉnh sửa (`RequestRevision`)**: bước hiện tại → `RevisionRequested`, các bước sau → `Skipped`, `instance` → `RevisionRequested`, Hợp đồng → `RevisionRequested`, ghi `AuditLog` (`REQUEST_REVISION`).
- **Luồng ngoại lệ**:
  - **Sai người được giao (`APR-01`)**: `lan.nguyen` (`BGD-002`, role `Management`) cố duyệt bước giao cho `huy.vo` (`BGD-001`, role `Management`) → `403 APPROVAL_NOT_ASSIGNEE`.
  - **Nhảy bước / duyệt lại (`APR-02`)**: Gửi lệnh duyệt vào bước `Pending` (bước 2 khi bước 1 chưa xong) hoặc bước đã `Approved` → `409 APPROVAL_STEP_NOT_ACTIONABLE`.
  - **Race condition đồng thời (Mục 5.5)**: 2 request bắn cùng thời điểm vào 1 bước → nhờ khóa `FOR UPDATE`, request thứ 1 commit xong, request thứ 2 phát hiện bước không còn `InProgress` và trả `409 APPROVAL_STEP_NOT_ACTIONABLE` / `409 CONCURRENCY_CONFLICT`.
