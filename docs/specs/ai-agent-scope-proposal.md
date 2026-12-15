# Tài liệu Đề xuất Phạm vi AI Agent & Xác nhận Quản lý Mã nguồn (`PB-15`)
## Dự án: Hệ thống Quản trị Kinh doanh — Công ty ABC Logistics (`ABC Business Management`)

| Thuộc tính | Nội dung chi tiết |
| :--- | :--- |
| **Mã Product Backlog** | `PB-15` (3 SP) — Làm rõ & chốt kiến trúc cho `PB-31` (8 SP, Sprint 08) |
| **Thuộc Sprint** | `Sprint 03` (Milestone `#3`, triển khai sớm theo `AI-S02-03`) |
| **Mã công việc (Task)** | `TASK-40` (Đề xuất ban đầu — Chặng 1) & `TASK-55` (Cập nhật kết quả sau buổi trao đổi giảng viên — Chặng 6) |
| **Liên kết GitHub Issues** | Issue `#69` (`PB-15`), Issue `#72` (`TASK-40`), Issue `#87` (`TASK-55`) |
| **Người lập đề xuất** | Nguyễn Khả Như (`KN12345N` — BA/PM) & Trần Ngọc Long (`LONGTRAN2700` — Tech Lead / Frontend) |
| **Tài liệu tham chiếu** | `docs/requirements/QTKD_DATH.pdf` (Mục 6 — Yêu cầu kỹ thuật cụ thể: AI Agent & GitLab) |
| **Trạng thái hiện tại** | Đề xuất phương án — Chờ xác nhận chính thức của Giảng viên hướng dẫn |

---

## 1. Mục tiêu của `PB-15` trong Sprint 03

Theo **Mục 6** của đề bài `QTKD_DATH.pdf`, ngoài các yêu cầu cốt lõi về `.NET Core Web API`, `PostgreSQL`, `UML` và `Figma`, đồ án có 2 hạng mục cần chốt sớm phạm vi với giảng viên hướng dẫn nhằm tránh rủi ro thay đổi lớn ở giai đoạn cuối (Sprint 08):
1. **Phạm vi & kiến trúc tính năng `AI Agent`** (`PB-31` — dự kiến triển khai hoàn chỉnh ở Sprint 08).
2. **Hình thức lưu trữ và chấm điểm mã nguồn**: xác nhận sử dụng trực tiếp repository GitHub hiện tại (`https://github.com/zero-seven-team/abc-business-management` đã cấp quyền Read cho giảng viên) hay cần cấu hình thêm **mirror tự động sang GitLab**.

---

## 2. Đề xuất Các Phương án Tính năng AI Agent trong Hệ thống

Nhóm phân tích đặc thù nghiệp vụ của Công ty **ABC Logistics** (nhiều hợp đồng dịch vụ, phụ lục, bảng giá, sản lượng và bảng thanh toán qua nhiều phòng ban) và đề xuất 3 phương án theo mức độ phù hợp:

| Phương án | Tên tính năng AI Agent | Giá trị nghiệp vụ trực tiếp | Độ phù hợp & Rủi ro |
| :---: | :--- | :--- | :--- |
| **Phương án 1 *(Khuyến nghị)*** | **Trợ lý AI Rà soát Hồ sơ & Tra cứu Nghiệp vụ có kiểm soát RBAC (`ABC Ops Copilot`)** | 1. **Rà soát nhanh Hợp đồng trước khi trình/duyệt**: tóm tắt điều khoản thanh toán, điều khoản dịch vụ, thời hạn hiệu lực, cảnh báo thiếu hạng mục quan trọng hoặc điều khoản rủi ro cho Kinh doanh, Pháp chế và Ban Giám đốc.<br>2. **Đối chiếu & phát hiện bất thường Bảng thanh toán / Sản lượng** (Sprint 06–08): cảnh báo chênh lệch bất thường giữa sản lượng thực tế và bảng thanh toán.<br>3. **Hỏi đáp tra cứu dữ liệu nội bộ bằng tiếng Việt** qua cơ chế Function/Tool Calling an toàn (chỉ đọc, lọc đúng dữ liệu theo JWT/RBAC của người đang đăng nhập). | **Rất cao** — Gắn trực tiếp bài toán thật của đề bài, kiểm soát rủi ro ảo giác (hallucination) tốt bằng Structured Output + Tool Calling chỉ đọc, không tự ý ghi/duyệt thay con người. |
| **Phương án 2** | **AI Trích xuất Tự động Thông tin Hợp đồng từ Tệp PDF/DOCX** | Khi nhân viên tải tệp dự thảo hợp đồng `.pdf`/`.docx`, AI đọc văn bản và điền sẵn biểu mẫu tạo hợp đồng (`contractName`, `effectiveFrom`, `effectiveTo`, `contractValue`, `paymentTerms`, `serviceTerms`). | **Trung bình** — Hữu ích khi nhập liệu nhưng phụ thuộc chất lượng file scan/PDF tiếng Việt, phạm vi hẹp hơn (chỉ hỗ trợ 1 bước tạo hợp đồng). |
| **Phương án 3** | **AI Phân tích & Báo cáo Doanh thu / Công nợ Định kỳ** | Sinh báo cáo nhận định xu hướng doanh thu, khách hàng trễ hạn thanh toán, hợp đồng sắp hết hạn bằng ngôn ngữ tự nhiên. | **Trung bình** — Chỉ có giá trị cao sau khi có nhiều dữ liệu công nợ/thanh toán ở cuối kỳ. |

> **Đề xuất của nhóm**: Chọn **Phương án 1 (`ABC Ops Copilot` — Trợ lý AI Rà soát Hồ sơ & Tra cứu Nghiệp vụ)** làm trọng tâm cho `PB-31` (Sprint 08), có thể tích hợp bổ sung bước **tóm tắt tệp đính kèm PDF** như một công cụ phụ nếu giảng viên yêu cầu.

---

## 3. Kiến trúc Kỹ thuật Dự kiến cho Phương án 1 (`PB-31`)

### 3.1. Luồng xử lý Tổng quát (Backend-Mediated Tool-Calling Agent)

```mermaid
sequenceDiagram
    actor User as Người dùng (JWT Bearer)
    participant FE as Frontend (React Drawer / Panel)
    participant API as .NET 10 Web API (AiAgentController)
    participant Guard as RBAC & Prompt Guard
    participant Tools as Read-Only Domain Tools (Contract / Workflow / Payment)
    participant LLM as LLM Provider API (Gemini API / OpenAI-compatible)
    participant Audit as AuditLogService

    User->>FE: Bấm "Rà soát hồ sơ bằng AI" hoặc đặt câu hỏi nghiệp vụ
    FE->>API: POST /api/ai-agent/analyze-contract/{id} hoặc /chat (JWT)
    API->>Guard: Xác thực JWT, kiểm tra quyền xem hồ sơ & giới hạn rate-limit
    Guard->>Tools: Truy xuất dữ liệu có cấu trúc từ PostgreSQL (read-only)
    Tools-->>API: JSON hồ sơ hợp đồng / tiến độ duyệt / bảng thanh toán
    API->>LLM: Gửi System Prompt nghiệp vụ + JSON ngữ cảnh (không gửi mật khẩu/token)
    LLM-->>API: Kết quả phân tích có cấu trúc (Summary, RiskFlags, Recommendations)
    API->>Audit: Ghi AuditLog (action = AI_ANALYZE, actor, entityId)
    API-->>FE: 200 OK (hiển thị kèm nhãn "Gợi ý tham khảo — con người quyết định")
```

### 3.2. Nguyên tắc An toàn & Kiểm soát Bắt buộc
1. **Tuyệt đối không cho AI tự ý thay đổi trạng thái phê duyệt**: AI Agent **chỉ có quyền đọc (`Read-Only Tools`)** và đưa ra gợi ý tham khảo; mọi hành động `Submit`, `Approve`, `Reject`, `RequestRevision` vẫn do con người thực hiện theo `APR-01..05`.
2. **Tuân thủ chặt RBAC**: Tool Calling chỉ truy vấn dữ liệu mà vai trò JWT của người gọi được phép xem (VD: `Sales` không thể nhờ AI tra cứu bảng `audit_logs` của `Management`/`Admin`).
3. **Bảo vệ dữ liệu nhạy cảm & Khả năng kiểm thử tự động**:
   - Không bao giờ gửi `password_hash`, JWT token hoặc chuỗi kết nối DB lên LLM API.
   - Thiết kế qua interface `IAiCompletionClient` cho phép dùng **Mock/Stub deterministic** trong bộ Unit/Integration Tests CI (chạy xanh 100% không phụ thuộc khóa API trả phí hay mạng ngoài), và kết nối khóa API thật qua biến môi trường (`AI__ApiKey`) khi demo trực tiếp.
   - Khi nhà cung cấp LLM tạm lỗi/timeout (`503`), trả RFC 7807 `ProblemDetails` rõ ràng (`AI_SERVICE_UNAVAILABLE`) và **không ảnh hưởng** bất kỳ luồng nghiệp vụ cốt lõi nào.

---

## 4. Dữ liệu Mẫu, Tiêu chí Nghiệm thu & Ước lượng Cho `PB-31` (Sprint 08)

### 4.1. Bộ dữ liệu mẫu phục vụ kiểm thử & demo AI Agent
- Tối thiểu **3 hồ sơ hợp đồng** đại diện: (1) Hợp đồng đầy đủ điều khoản & tệp đính kèm chuẩn, (2) Hợp đồng thiếu điều khoản phạt/bảo hiểm hoặc thời hạn ngắn bất thường để AI cảnh báo rủi ro, (3) Hợp đồng có phụ lục / bảng thanh toán chênh lệch để kiểm chứng đối chiếu.

### 4.2. Tiêu chí Chấp nhận Dự kiến cho `PB-31`
- **AC-31-01**: Người dùng đăng nhập có thể kích hoạt nút **Rà soát bằng AI** trên Chi tiết hợp đồng (và mở khung Trợ lý tra cứu) nhận kết quả tiếng Việt có cấu trúc gồm: *Tóm tắt nội dung chính*, *Danh sách điểm cần lưu ý / rủi ro pháp lý – thương mại*, và *Gợi ý kiểm tra trước khi duyệt*.
- **AC-31-02**: AI Agent tuân thủ 100% RBAC (chặn truy cập ngoài quyền hạn, không tiết lộ dữ liệu nhạy cảm) và không thể tự phê duyệt/chỉnh sửa dữ liệu.
- **AC-31-03**: Mọi lượt gọi phân tích hồ sơ được ghi nhận vào `audit_logs`, có xử lý graceful fallback khi dịch vụ LLM không khả dụng (`503 AI_SERVICE_UNAVAILABLE`).
- **AC-31-04**: Có đầy đủ Unit Tests & Integration Tests (sử dụng mock `IAiCompletionClient`) chạy xanh trên CI.

### 4.3. Ước lượng Triển khai `PB-31` (Sprint 08)
- **Độ lớn giữ nguyên**: **8 Story Points** (~28–32 giờ công, chia đều cho Backend `IAiCompletionClient` + Tool Registry, Frontend Panel & Integration Tests).

---

## 5. Nội dung Cần Xác nhận với Giảng viên Hướng dẫn

| STT | Hạng mục cần chốt | Đề xuất của Nhóm 07 | Quyết định của Giảng viên *(điền sau buổi trao đổi)* |
| :---: | :--- | :--- | :--- |
| **1** | **Phạm vi AI Agent (`PB-31`)** | Chọn **Phương án 1**: Trợ lý AI Rà soát Hợp đồng & Tra cứu Nghiệp vụ (Read-Only Tool Calling có RBAC, cảnh báo rủi ro trước khi duyệt). | ☐ Đồng ý Phương án 1 <br> ☐ Yêu cầu bổ sung / điều chỉnh: `..................................` |
| **2** | **Nhà cung cấp mô hình LLM** | Tích hợp **Gemini API** (qua biến môi trường `AI__ApiKey`) + interface `IAiCompletionClient` cho phép giả lập trong CI. | ☐ Đồng ý <br> ☐ Đề xuất khác: `..................................` |
| **3** | **Kho mã nguồn (GitHub vs GitLab — Mục 6)** | Tiếp tục phát triển chính trên GitHub (`zero-seven-team/abc-business-management` đã cấp quyền Read cho giảng viên) và hỏi giảng viên có cần cấu hình thêm **mirror sang GitLab** khi nộp cuối kỳ hay không. | ☐ Chỉ cần GitHub <br> ☐ Cần mirror thêm sang GitLab (URL: `...................`) |
| **4** | **Yêu cầu E-Sign ở Sprint 07 (`PB-24..26`)** | Xây dựng E-Sign Service mô phỏng có webhook bất đồng bộ xác thực HMAC secret + Outbox Pattern theo đúng Mục 4.8 đề bài. | ☐ Đồng ý <br> ☐ Ghi chú thêm: `..................................` |

---

## 6. Nhật ký Xác nhận (Sẽ cập nhật hoàn tất trong `TASK-55` — Chặng 6 Sprint 03)

- **Ngày trao đổi dự kiến**: Tuần 1 Sprint 03 (Tháng 12/2026).
- **Đại diện nhóm trao đổi**: Nguyễn Khả Như (`KN12345N`) & Trần Ngọc Long (`LONGTRAN2700`).
- **Trạng thái biên bản**: Đang chờ lịch xác nhận từ Giảng viên hướng dẫn; kết quả chính thức sẽ được cập nhật trực tiếp vào Mục 5 & Mục 6 trước khi kết thúc Sprint 03 (`TASK-55`).
