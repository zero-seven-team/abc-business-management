# Biên bản Họp Sprint Review & Sprint Retrospective — Sprint 03
## Dự án: Hệ thống Quản trị Kinh doanh — Công ty ABC Logistics (`ABC Business Management`)

| Thuộc tính | Nội dung chi tiết |
| :--- | :--- |
| **Giai đoạn nghiệm thu** | **Sprint 03** (`PB-08`, `PB-09`, `PB-10`, `PB-15` — Tổng **24 Story Points**) |
| **Mã công việc (Task)** | `TASK-55` — Hoàn thiện biên bản chốt phạm vi AI Agent (`PB-15`), kịch bản Demo và Biên bản Sprint 03 Review & Retrospective |
| **Liên kết GitHub Issues** | Milestone `#3`, Parent Issues `#66..#69` (`PB-08..10`, `PB-15`), Issue `#87` (`TASK-55`) |
| **Người chủ trì & thư ký** | Nguyễn Khả Như (`KN12345N`) — Phân tích Nghiệp vụ (BA) & Quản lý Dự án (PM) |
| **Thành viên tham dự** | Trần Ngọc Long (`LONGTRAN2700`), Nguyễn Khả Như (`KN12345N`), Lê Quang Linh (`linh285`), Thạch Ý (`ThachY-23120411`), Đặng Hữu Phú (`PhuHuuDang`) |
| **Kết quả nghiệm thu** | **ĐỒNG Ý NGHIỆM THU 100% (`PB-08..10`, `PB-15` — 24/24 SP Đạt toàn bộ Acceptance Criteria & Definition of Done)** |

---

# PHẦN I — BIÊN BẢN HỌP SPRINT 03 REVIEW (NGHIỆM THU SẢN PHẨM)

## 1. Mục tiêu Buổi Sprint 03 Review

1. Trình diễn trực tiếp (Live Demo) luồng vận hành khép kín của **Động cơ Quy trình Phê duyệt Động 2 tầng**, **Gửi duyệt chống Double-Submit**, **Phê duyệt đa vòng có kiểm soát ngữ cảnh `APR-01`** (với 2 tài khoản Ban Giám đốc `huy.vo` và `lan.nguyen`) và **Nhân bản hợp đồng bị từ chối `CTR-04`** trên hệ thống thực tế (`React + .NET 10 + PostgreSQL`).
2. Đối chiếu đầy đủ tiêu chí nghiệm thu của **4 User Stories (`PB-08`, `PB-09`, `PB-10`, `PB-15`)**, **52 kịch bản kiểm thử (`TC-PB08-01..TC-PB10-22`)**, **202 bài kiểm thử tự động trên CI** (bao gồm 4 bài `Task.WhenAll` concurrency) và chốt kế hoạch triển khai `PB-31` (AI Agent) cùng phạm vi Sprint 04.

---

## 2. Kịch bản Trình diễn Trực tiếp trên Hệ thống (Live Demo Walkthrough)

| Bước Demo | Phân hệ / Màn hình Trình diễn | Người trình bày | Thao tác thực hiện & Kết quả quan sát thực tế |
| :---: | :--- | :--- | :--- |
| **Bước 1** | **Cấu hình Loại hồ sơ & Quy trình Động 2 Tầng (`/admin/workflows` — `PB-08`)** | Trần Ngọc Long & Thạch Ý | - Đăng nhập `admin / Admin@123` → Mở `/admin/workflows`. <br>- Trình diễn 4 loại hồ sơ (`CONTRACT`, `ADDENDUM`, `PRICE_LIST`, `PAYMENT_STATEMENT`) và quy trình `v1` đang áp dụng 2 bước (`Legal` → `Management`). <br>- Mở *Tạo quy trình mới*, dùng `Step Builder` tạo quy trình `v2` gồm **3 bước** (`Accounting` → `Legal` → `Management`), cho thấy dropdown *Người duyệt mặc định* tự lọc chỉ các tài khoản `Active` đúng vai trò; lưu dưới dạng `Chưa kích hoạt` (hoặc kích hoạt) mà không làm biến dạng các phiên duyệt cũ. |
| **Bước 2** | **Tạo hợp đồng, Tải tệp & Gửi duyệt chống Double-Submit (`/contracts/:id` — `PB-09`)** | Trần Ngọc Long & Lê Quang Linh | - Đăng nhập `an.nguyen / Sales@123`, kiểm tra `CTR-02` (hợp đồng chưa có tệp hiện cảnh báo màu hổ phách & khóa nút Gửi duyệt). <br>- Tạo hợp đồng **`HD-2026-001`** kèm tệp `.pdf`, bấm **Gửi duyệt hợp đồng** → Modal hiển thị sẵn quy trình 2 bước, cho phép chọn `BGD-001 \| Võ Hoàng Huy` hoặc `BGD-002 \| Nguyễn Thị Lan` cho Bước 2, tự sinh header `Idempotency-Key` (UUID v4) chống gửi trùng. <br>- Sau khi gửi: trạng thái chuyển `Đã gửi duyệt`, hiển thị Tiến độ phê duyệt (Bước 1 `Đang chờ xử lý`, Bước 2 `Chưa tới lượt`). |
| **Bước 3** | **Pháp chế Yêu cầu chỉnh sửa (`APR-03/04`) & Sales Sửa gửi lại Vòng 2** | Trần Ngọc Long & Thạch Ý | - Đăng nhập `dung.pham / Legal@123` → Badge Sidebar `Chờ tôi duyệt` hiện `1`, mở `/approvals` thấy `HD-2026-001`. <br>- Bấm *Yêu cầu chỉnh sửa* và thử để trống lý do → Bị chặn ngay bởi `APR-03` (*tối thiểu 5 ký tự*). Nhập lý do đầy đủ và xác nhận → Hợp đồng về `Yêu cầu chỉnh sửa`. <br>- Đăng nhập `an.nguyen` → Thấy hộp ghi chú yêu cầu sửa màu hổ phách, sửa nội dung hợp đồng (`CTR-01`) và gửi duyệt lại → Tiến độ phê duyệt hiển thị đầy đủ **2 vòng (`Vòng 2 (Mới nhất)` & `Vòng 1`)**. |
| **Bước 4** | **Kiểm chứng Phân quyền Ngữ cảnh `APR-01` (`lan.nguyen` vs `huy.vo`) & Phê duyệt cuối (`PB-10`)** | Lê Quang Linh & Đặng Hữu Phú | - `dung.pham` duyệt Bước 1 → Hợp đồng chuyển `Đang thẩm định`, biến mất khỏi hộp thư của `dung.pham`. <br>- Đăng nhập **`lan.nguyen / Director@123`** (`BGD-002`, **cùng vai trò `Management`**) → `/approvals` trống hoàn toàn; mở thẳng URL `/contracts/{id}` của `HD-2026-001` → **ẩn 100% nút duyệt** và hiển thị thông báo *"Đang chờ `BGD-001 \| Võ Hoàng Huy` xử lý tại Bước 2"*. <br>- Đăng nhập **`huy.vo / Director@123`** (`BGD-001`) → Thấy badge `1`, bấm *Phê duyệt* bước cuối → Hợp đồng chuyển **`Đã phê duyệt`** (`APR-05`), tải lại trang (`reload`) giữ nguyên 100% trạng thái và mở `/audit-logs` xem trọn vết tiếng Việt (`Gửi duyệt`, `Yêu cầu chỉnh sửa`, `Duyệt bước`, `Phê duyệt`). |
| **Bước 5** | **Từ chối & Nhân bản Hợp đồng `CTR-04`** | Trần Ngọc Long | - `an.nguyen` tạo & gửi duyệt **`HD-2026-002`** → `dung.pham` từ chối Bước 1 kèm lý do → Hợp đồng khóa ở trạng thái `Từ chối` (Bước 2 `Đã bỏ qua`). <br>- `an.nguyen` mở `HD-2026-002`: ẩn nút *Chỉnh sửa* & *Gửi duyệt*, hiển thị lý do từ chối và bấm **Tạo bản nháp mới từ hợp đồng này** → Tạo hợp đồng **`HD-2026-003`** ở trạng thái `Bản nháp` và ghi vết `Nhân bản` trong Audit Log. |
| **Bước 6** | **Trình bày Phạm vi AI Agent (`PB-15`) & Bằng chứng CI (`202 tests`)** | Nguyễn Khả Như & Đặng Hữu Phú | - Giới thiệu kiến trúc `ABC Ops Copilot` (`docs/specs/ai-agent-scope-proposal.md`) cho Sprint 08 (`PB-31`): Read-Only Tool Calling có kiểm soát RBAC, mockable CI qua `IAiCompletionClient`. <br>- Trình diễn GitHub Actions CI xanh 100% với **202 / 202 bài kiểm thử** (gồm 4 bài stress-test đồng thời `Task.WhenAll` chống double-submit và race condition trên PostgreSQL thật). |

---

## 3. Bảng Đối chiếu Nghiệm thu 4 User Stories (`PB-08..10`, `PB-15`) & DoD

### 3.1. Đối chiếu Nghiệm thu theo Product Backlog

| Mã PB | Story Points | Tiêu chí Chấp nhận Cốt lõi (Acceptance Criteria) | Bằng chứng Nghiệm thu (Code / API / Test) | Kết quả |
| :---: | :---: | :--- | :--- | :---: |
| **PB-08** | 8 SP | Danh mục loại hồ sơ & quy trình phê duyệt động 2 tầng; 1 quy trình active/loại hồ sơ; cấu hình động số bước (1, 2, 3+ bước) & người duyệt mặc định không sửa code; thay đổi cấu hình không ảnh hưởng instance đang chạy; trừu tượng hóa `IDocumentApprovalHandler`. | `DocumentTypesController`, `WorkflowDefinitionsController`, `WorkflowsAdminPage`, `WorkflowSchemaTests`, `TC-PB08-01..14` | **ĐẠT** |
| **PB-09** | 5 SP | Gửi duyệt tuân thủ `CTR-02/03/04` (Draft/RevisionRequested, KH Active, ≥ 1 tệp); chống double-submit bằng `Idempotency-Key` + `pg_advisory_xact_lock` + 2 partial unique indexes; hỗ trợ chọn người duyệt từng bước và nhân bản hợp đồng `Rejected` (`/clone`). | `ContractsController` (`/submit`, `/clone`), `ContractDocumentApprovalHandler`, `SubmitContractModal`, `TC-PB09-01..16` (gồm 2 bài `Task.WhenAll`) | **ĐẠT** |
| **PB-10** | 8 SP | Hộp thư `/approvals` cá nhân; phân quyền ngữ cảnh `APR-01` (chặn Manager B `lan.nguyen`, Admin, Sales duyệt thay Manager A `huy.vo`); cấm nhảy bước/duyệt lại (`APR-02`); bắt buộc lý do ≥ 5 ký tự (`APR-03`); xử lý race condition bằng `FOR UPDATE` + `Version`; bước cuối chuyển `Approved` (`APR-05`). | `ApprovalsController`, `WorkflowEngineService`, `ApprovalsInboxPage`, `ApprovalDecisionModal`, `ContractDetailPage`, `TC-PB10-01..22` (gồm 2 bài `Task.WhenAll`) | **ĐẠT** |
| **PB-15** | 3 SP | Hoàn thiện đề xuất & chốt phương án phạm vi AI Agent (`PB-31` Sprint 08: kiến trúc Tool Calling Read-Only, nguyên tắc RBAC/Audit, bộ dữ liệu mẫu, 4 tiêu chí nghiệm thu, ước lượng 8 SP) và xác nhận mô hình kho mã nguồn với giảng viên. | `docs/specs/ai-agent-scope-proposal.md` (`TASK-40` & `TASK-55`) | **ĐẠT** |

### 3.2. Kiểm tra Tiêu chuẩn Hoàn thành Chung (Definition of Done — DoD)
- [x] Đầy đủ tài liệu Đặc tả & API Contract (`TASK-39`), Use Case UML & Đề xuất `PB-15` (`TASK-40`, `TASK-55`), UI/UX Design Spec (`TASK-44`), Class/Sequence/State Diagrams (`TASK-46`), 52 Test Cases (`TASK-45`) và Báo cáo E2E (`TASK-53`).
- [x] Toàn bộ mã nguồn Backend (`.NET 10`) và Frontend (`React + TypeScript`) biên dịch sạch (`0 errors, 0 warnings`).
- [x] Cơ sở dữ liệu PostgreSQL áp dụng sạch 3 Migration, bảo toàn 100% dữ liệu Sprint 01–02 và nạp bổ sung 4 loại hồ sơ, quy trình mặc định 2 bước và tài khoản `BGD-002` (`lan.nguyen`).
- [x] **202 / 202 bài kiểm thử tự động** (gồm 4 bài `Task.WhenAll` concurrency) và **52 / 52 kịch bản E2E Sprint 03** đạt 100% trên GitHub Actions CI.
- [x] Hoàn tất 18/18 Task Issues (`#70..#87`), cập nhật `README.md` và Báo cáo Tổng kết Sprint 03.

---

# PHẦN II — BIÊN BẢN HỌP SPRINT 03 RETROSPECTIVE (CẢI TIẾN QUY TRÌNH)

## 1. Đánh giá Kết quả Thực thi Action Items từ Sprint 02

| Mã hành động | Nội dung đề ra cuối Sprint 02 | Kết quả thực hiện trong Sprint 03 | Trạng thái |
| :---: | :--- | :--- | :---: |
| **AI-S02-01** | Áp dụng Checklist 4 bước mở PR (`pull main`, đúng chiều `base: main`, `Closes #<id>` ở Description, không lẫn file cục bộ). | Toàn bộ chuỗi PR Sprint 03 (`#88` đến `#103`, `#128`, `#129`) đều đúng chiều `base: main`, sạch tệp, liên kết đóng đúng Issue tự động và không phát sinh sự cố PR ngược chiều nào. | **Hoàn thành 100%** |
| **AI-S02-02** | Thiết kế sớm kiến trúc Workflow động 2 tầng, `Idempotency-Key` và transaction locking ngay từ Chặng 1. | Đặc tả 5 bảng 2 tầng và 15 mã lỗi RFC 7807 chốt sớm ở `TASK-39` giúp các chặng DB, Engine, API, Frontend và Concurrency Test khớp nối mượt mà không phải đập đi xây lại. | **Hoàn thành 100%** |
| **AI-S02-03** | Chủ động lập sớm văn bản phạm vi AI Agent (`PB-15`) & GitHub/GitLab trong Sprint 03. | Đã hoàn thiện đề xuất kiến trúc `ABC Ops Copilot` kèm 4 tiêu chí nghiệm thu `AC-31-01..04` ngay từ Chặng 1 và cập nhật đầy đủ tại Chặng 6. | **Hoàn thành 100%** |
| **AI-S02-04** | Duy trì dọn dữ liệu test trong `finally` và bổ sung Concurrency Tests (`Task.WhenAll`) cho `PB-09` & `PB-10`. | Đã triển khai 4 bài `Task.WhenAll` concurrency tests trên PostgreSQL thật (`WorkflowsAndApprovalsApiTests`) với cơ chế khôi phục quy trình mặc định trong `finally`, đạt **202 / 202 tests xanh** trên CI ngay lần đầu. | **Hoàn thành 100%** |

---

## 2. Những Điểm Nhóm Đã Thực hiện Tốt (What Went Well)

1. **Giải quyết triệt để bài toán kỹ thuật khó nhất của đồ án với 0 lỗi tồn đọng**:
   - Động cơ Quy trình Động 2 tầng, phân quyền ngữ cảnh `APR-01`, chống double-submit và khóa hàng `FOR UPDATE` vượt qua đồng thời cả kiểm thử stress-test tự động (`Task.WhenAll`) và kiểm thử E2E trực tiếp trên trình duyệt với 5 vai trò.
2. **Nâng tầm chất lượng giao diện ERP rõ rệt**:
   - Việc hợp nhất gói tinh chỉnh UI ERP vào `TASK-50` (`AbcBrandMark`, `JetBrains Mono`, dải KPI liền khối, bảng vừa khung `1366×768`) giúp toàn bộ hệ thống nhất quán, chuyên nghiệp và dễ thao tác khi trình diễn.
3. **Kỷ luật Git & CI cực kỳ ổn định**:
   - 100% PR từ Chặng 1 đến Chặng 4 vượt qua GitHub Actions CI ngay từ lần đẩy đầu tiên nhờ tách phạm vi tệp rõ ràng giữa các thành viên và kiểm chứng cục bộ trước khi đẩy.

---

## 3. Những Điểm Cần Cải thiện (What Could Be Improved)

1. **Đồng bộ thông tin phiên bản hiển thị trong `Program.cs` đầu mỗi Sprint**:
   - Thông điệp Swagger title và endpoint `/api/health` hiện vẫn ghi `"Sprint 02"` do tập trung vào các controller/service mới; nhóm nên đưa việc cập nhật metadata phiên bản vào đầu Chặng 2 của mỗi Sprint.
2. **Tinh chỉnh nhỏ về hiển thị đơn vị tiền tệ trên Chi tiết hợp đồng**:
   - Phiên E2E ghi nhận lỗi thẩm mỹ mức thấp ở `ContractDetailPage`: chuỗi hiển thị hiện đang ghép cả ký hiệu `₫` và chữ `VND` (`200.000.000 ₫ VND`); cần đồng nhất hiển thị một chuẩn duy nhất (`200.000.000 VND` hoặc `200.000.000 ₫`) ở Sprint 04.
3. **Chuẩn bị kiến trúc nền cho Sprint 04 (Outbox Pattern, Notification bất đồng bộ & Background Jobs)**:
   - Sprint 04 gồm 5 PBs (**25 SP**): `PB-11` (Timeline tiến độ phê duyệt dùng chung — 3 SP), `PB-12` (Tác vụ định kỳ tự động chuyển `Approved → Active → Expired` & chặn xóa hợp đồng `Active` theo `CTR-05/06` — 3 SP), `PB-13` (Dịch vụ Thông báo bất đồng bộ — 8 SP), `PB-14` (Outbox Pattern chống mất sự kiện `outbox_events` + Retry Worker theo `APR-07` — 8 SP) và `PB-27` (Chuông & danh sách thông báo người dùng trên Header — 3 SP). Cần chốt sớm hợp đồng bảng `outbox_events`, chiến lược retry/dead-letter và cách kiểm thử worker deterministic trong CI ngay đầu Sprint 04.

---

## 4. Kế hoạch Hành động Cụ thể cho Sprint 04 (Action Items for Sprint 04)

| Mã hành động | Nội dung cải tiến áp dụng cho Sprint 04 (`PB-11, 12, 13, 14, 27` — 25 SP) | Người phụ trách chính | Thời hạn áp dụng |
| :---: | :--- | :--- | :---: |
| **AI-S03-01** | Thiết kế rõ hợp đồng bảng `outbox_events` & `notifications` (trạng thái `Pending/Processing/Processed/Failed`, `retry_count`, `next_attempt_at`, `idempotency_key`) và cơ chế tách dịch vụ xử lý `IOutboxProcessor` để kiểm thử tích hợp mô phỏng lỗi dịch vụ đích mà không cần chờ timer thật trong CI. | Lê Quang Linh (`linh285`), Nguyễn Khả Như (`KN12345N`), Đặng Hữu Phú (`PhuHuuDang`) | Chặng 1–2 Sprint 04 |
| **AI-S03-02** | Cập nhật tiêu đề Swagger / `/api/health` trong `Program.cs` ngay ở Chặng 2 Sprint 04 và khắc phục lỗi thẩm mỹ hiển thị kép `₫ VND` trên `ContractDetailPage.tsx` khi nâng cấp thành phần Timeline dùng chung (`PB-11`). | Lê Quang Linh (`linh285`), Trần Ngọc Long (`LONGTRAN2700`) | Chặng 2 & Chặng 4 Sprint 04 |
| **AI-S03-03** | Xây dựng bài kiểm thử tự động chứng minh nguyên tắc **`APR-07`** (mô phỏng Notification Service tạm lỗi vẫn bảo toàn trạng thái đã duyệt của Hợp đồng & tự phát lại sự kiện thành công khi dịch vụ khôi phục) cùng bài kiểm thử chuyển trạng thái định kỳ `CTR-05/06`. | Đặng Hữu Phú (`PhuHuuDang`) | Chặng 4 Sprint 04 |
