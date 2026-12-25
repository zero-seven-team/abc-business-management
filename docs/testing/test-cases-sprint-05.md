# Bộ Kịch bản Kiểm thử Chi tiết (Test Cases) — Sprint 05
## Phạm vi: `PB-16` & `PB-17` (Bảng giá, Chống chồng lấn `PRC-01..06`, Phiên bản & Vòng đời), `PB-18` & `PB-19` (Sản lượng thực tế, Đối soát, Khóa & Mở khóa kỳ `PAY-02`), `PB-20` (Khách hàng 360°), `PB-28` (Cảnh báo sắp hết hạn `30/15/7` ngày) và UI `1366×768`

| Thuộc tính | Nội dung chi tiết |
| :--- | :--- |
| **Mã Product Backlog** | `PB-16` (`#149`), `PB-17` (`#150`), `PB-18` (`#151`), `PB-19` (`#152`), `PB-20` (`#153`), `PB-28` (`#154`) |
| **Thuộc Sprint** | `Sprint 05` (Milestone `#5`) |
| **Mã công việc (Task)** | `TASK-81` — Viết bộ Test Cases chi tiết Sprint 05 |
| **Liên kết GitHub Issues** | Issues `#149`..`#154`, Issue `#162` (`TASK-81`) |
| **Người thực hiện** | Đặng Hữu Phú (`PhuHuuDang`) — Kiểm thử & Đảm bảo Chất lượng (QA) |
| **Tài liệu tham chiếu** | `docs/specs/sprint-05-spec.md` (`TASK-75`), `docs/uml/use-case-sprint-05.md` (`TASK-76`), `docs/design/sprint-05/UI-UX-Design-Spec-Sprint05.md` (`TASK-80`) |

---

## 1. Tổng hợp Phân bổ 62 Kịch bản Kiểm thử Sprint 05

| Phân hệ / Nhóm yêu cầu | Dải mã TC | Số lượng | Trọng tâm kiểm chứng |
| :--- | :---: | :---: | :--- |
| **PB-16**: Tạo, sửa, xóa Bảng giá & Chống chồng lấn (`PRC-01..03`, `btree_gist`) | `TC-PB16-01` .. `TC-PB16-12` | 12 | Phạm vi `Contract`/`Customer`, `validFrom <= validTo`, khóa `'VND'`, trùng `serviceCode`, ràng buộc PostgreSQL `ex_price_lists_no_overlapping_effective` (`23P01`), **`Task.WhenAll` concurrency `PRC-03`**, RBAC |
| **PB-17**: Duyệt động Bảng giá, Phiên bản `Superseded`, `PRC-04..06` & Vòng đời | `TC-PB17-01` .. `TC-PB17-12` | 12 | Seed 4 Workflow mặc định, trình duyệt `Idempotency-Key`, sửa/gửi lại `Rejected` (`PRC-06`), tạo `v2` & cắt gọn `v1.valid_to` (`PRC-04`), test sớm khóa thanh toán `PRC-05` (`422`), tự động kích hoạt/hết hạn `UTC+7`, chống spam kép thông báo |
| **PB-18**: Ghi nhận, sửa, xóa Sản lượng thực tế & Gợi ý dịch vụ | `TC-PB18-01` .. `TC-PB18-10` | 10 | Tạo kỳ `YYYY-MM` cho HĐ `Active`, mã `SL-YYYY-NNN`, chặn HĐ không `Active`, chặn trùng kỳ (`409`), ràng buộc ngày trong giao tháng/HĐ, ưu tiên gợi ý `Contract > Customer`, RBAC `Operations`/`Admin` |
| **PB-19**: Đối soát, Khóa kỳ & Mở khóa đặc biệt (`PAY-02`) | `TC-PB19-01` .. `TC-PB19-10` | 10 | `Draft → Reconciled → Locked`, `reopen-draft`, chặn sửa/xóa sau khóa (`422`), chốt sổ đầu tháng sau khi HĐ vừa `Expired`, **`Task.WhenAll` cập nhật song song khóa kỳ**, `Unlock` chỉ `Management`/`Admin` (chặn `403`, lý do `< 10` ký tự `422`, `isBilled` `422`, reset cờ & Outbox `actual_volume.unlocked`) |
| **PB-20**: Hồ sơ Khách hàng 360° (`/api/customers/{id}/overview`, `/customers/:id`) | `TC-PB20-01` .. `TC-PB20-06` | 6 | Độ chính xác 8 chỉ số KPI từ PostgreSQL, lọc 3 tab độc lập, điều hướng chi tiết, `404 CUSTOMER_NOT_FOUND`, RBAC 6 vai trò |
| **PB-28**: Cảnh báo sắp hết hạn `30/15/7` ngày & Vòng đời đa chứng từ | `TC-PB28-01` .. `TC-PB28-08` | 8 | Quét HĐ `Active` & Bảng giá `Effective` đúng 3 mốc `30d`/`15d`/`7d` (`Info`/`Warning`/`Danger`), **chạy lặp 2 lần không trùng & không nổ `23505`**, đổi `endDate` cảnh báo lại, đúng người nhận (`Sales` + `Management`), giữ tương thích `contract-lifecycle/run` |
| **UI/UX & E2E `1366×768`**: 10 Quy chuẩn Vàng & Không tràn ngang | `TC-UX-01` .. `TC-UX-04` | 4 | `0.00px` tràn ngang toàn bộ bảng mới, chiều cao Sidebar `Admin` ≤ `660px`, `ApprovalDecisionModal` đúng `PRC-06` & `Badge` `PeriodLocked`, `sessionStorage` draft persistence & tiếng Việt 100% |
| **Tổng cộng** | **62 Test Cases** | **62** | **Bao phủ 100% AC Sprint 05, Concurrency, Schema PostgreSQL & E2E `1366×768`** |

---

## 2. Kịch bản Kiểm thử `PB-16` — Tạo, Sửa Bảng giá & Chống Chồng lấn (`PRC-01..03`)

| Mã TC | Tên kịch bản | Tiền điều kiện | Bước thực hiện / Dữ liệu đầu vào | Kết quả mong đợi | Mức độ |
| :---: | :--- | :--- | :--- | :--- | :---: |
| **TC-PB16-01** | Tạo bảng giá theo Hợp đồng (`ScopeType = Contract`) hợp lệ | Đăng nhập `an.nguyen` (`Sales`); tồn tại HĐ H1 `Active` thuộc `KH-ABC-001` | `POST /api/price-lists` với `scopeType="Contract"`, `customerId`, `contractId=H1`, `serviceCategory="CONTAINER_OPS"`, 2 hạng mục `VND` | `201 Created`; sinh mã `BG-YYYY-NNN` từ `document_code_sequences`, `status="Draft"`, `versionNumber=1`, `rootPriceListId == id`, `currency="VND"`, ghi `AuditLog` (`CREATE`). | Cao |
| **TC-PB16-02** | Tạo bảng giá chung theo Khách hàng (`ScopeType = Customer`) hợp lệ | Đăng nhập `an.nguyen`; `KH-ABC-001` đang `Active` | `POST /api/price-lists` với `scopeType="Customer"`, `contractId=null`, `serviceCategory="TRANSPORT"` | `201 Created`; lưu thành công với `contractId = null`. | Cao |
| **TC-PB16-03** | Chặn tạo bảng giá cho khách hàng `Inactive` (`PRC-01`) | `KH-ABC-004` đang `Inactive` | `POST /api/price-lists` với `customerId = KH-ABC-004` | `422 Unprocessable Entity`, `errorCode = "CUSTOMER_INACTIVE"`. | Cao |
| **TC-PB16-04** | Chặn `ScopeType = Contract` thiếu `contractId` hoặc HĐ không thuộc KH / còn `Draft` (`PRC-01`) | HĐ H_draft đang `Draft`, hoặc HĐ thuộc KH khác | `POST /api/price-lists` với `scopeType="Contract"` sai điều kiện | `422 Unprocessable Entity`, `errorCode = "PRICE_LIST_SCOPE_INVALID"`. | Cao |
| **TC-PB16-05** | Chặn `validFrom > validTo` (`PRC-02`) | Đăng nhập `Sales` | `POST /api/price-lists` với `validFrom = 2026-12-31`, `validTo = 2026-01-01` | `400 Bad Request` (`ValidationProblemDetails`); CSDL có `ck_price_lists_valid_dates` bảo vệ lớp 2. | Cao |
| **TC-PB16-06** | Chặn trùng `serviceCode` trong cùng 1 bảng giá | Đăng nhập `Sales` | `POST /api/price-lists` chứa 2 dòng cùng `serviceCode = "DV-CONT-20"` | `409 Conflict`, `errorCode = "PRICE_LIST_DUPLICATE_SERVICE_CODE"` (hoặc `400` validation). | Trung bình |
| **TC-PB16-07** | Chặn đơn vị tiền tệ khác `'VND'` ở Schema PostgreSQL | Kết nối trực tiếp PostgreSQL trong Schema Test | Chèn/sửa bản ghi `price_lists` có `currency = 'USD'` | PostgreSQL ném lỗi `23514` vi phạm `ck_price_lists_currency`. | Cao |
| **TC-PB16-08** | Chặn tạo bảng giá độc lập chồng thời gian hiệu lực với bản `Effective` cùng phạm vi & nhóm dịch vụ (`PRC-03`) | Tồn tại BG1 (`Effective`, `KH-ABC-001`, H1, `CONTAINER_OPS`, `01/01–30/06`) | `POST /api/price-lists` tạo BG2 độc lập cùng `(KH-ABC-001, H1, CONTAINER_OPS)` từ `15/06–31/12` | `409 Conflict`, `errorCode = "PRICE_LIST_OVERLAP_CONFLICT"`. | Cao |
| **TC-PB16-09** | Cho phép 2 bảng giá `Effective` cùng ngày nếu **khác nhóm dịch vụ** hoặc **khác phạm vi** (`Contract` vs `Customer`) | BG1 (`Effective`, H1, `CONTAINER_OPS`, `01/01–31/12`) | Tạo & duyệt BG2 (`H1`, `TRANSPORT`, `01/01–31/12`) và BG3 (`Customer`, `CONTAINER_OPS`, `01/01–31/12`) | Cả BG2 và BG3 đều tạo và đạt `Effective` thành công (không xung đột `PRC-03`). | Cao |
| **TC-PB16-10** | Xác minh ràng buộc cứng PostgreSQL `ex_price_lists_no_overlapping_effective` (`btree_gist` — SQLSTATE `23P01`) | Kết nối PostgreSQL 17 trong Schema Test | Dùng SQL chèn 2 dòng `price_lists` trạng thái `'Effective'` cùng `(customer_id, contract_id, service_category)` có `[valid_from, valid_to]` giao nhau (gồm cả ca `contract_id IS NULL`) | PostgreSQL ném lỗi **`23P01` (`exclusion_violation`)** trên ràng buộc `ex_price_lists_no_overlapping_effective`. | Cao |
| **TC-PB16-11** | **Concurrency `Task.WhenAll` (`PRC-03`)**: 2 bảng giá độc lập chồng hiệu lực cùng duyệt bước cuối đồng thời | BG_A và BG_B độc lập cùng phạm vi/nhóm, cùng ở bước duyệt cuối giao cho 2 quản lý | Gửi đồng thời 2 lệnh `POST .../approve` bằng `Task.WhenAll` | Chính xác **1 yêu cầu thành công (`200 OK` → `Effective`)**, yêu cầu còn lại trả **`409 PRICE_LIST_OVERLAP_CONFLICT`**; trong DB chỉ tồn tại duy nhất 1 bảng giá `Effective`. | Cao |
| **TC-PB16-12** | Kiểm tra RBAC & Xóa bản nháp Bảng giá | Đăng nhập `Operations`, `Accounting`, `Legal`, `Management` vs `Sales`/`Admin` | Các vai trò không có quyền gọi `POST`/`PUT`/`DELETE /api/price-lists`; `Sales` xóa bản `Draft` chưa gửi duyệt | Vai trò ngoài `Sales`/`Admin` trả `403 Forbidden`; `Sales` xóa `Draft` trả `204 No Content` kèm `AuditLog` `DELETE`; mã `BG-YYYY-NNN` tiếp theo không tái sử dụng mã đã xóa. | Cao |

---

## 3. Kịch bản Kiểm thử `PB-17` — Duyệt động, Phiên bản (`PRC-04..06`) & Vòng đời

| Mã TC | Tên kịch bản | Tiền điều kiện | Bước thực hiện / Dữ liệu đầu vào | Kết quả mong đợi | Mức độ |
| :---: | :--- | :--- | :--- | :--- | :---: |
| **TC-PB17-01** | Kiểm tra Seed 4 quy trình phê duyệt mặc định sau Migration | Database vừa chạy `dotnet ef database update` | Truy vấn `workflow_definitions` & `workflow_step_definitions` | Có đủ 4 quy trình `IsActive = true`: `CONTRACT`, `PRICE_LIST` (`Accounting → Management`), `PAYMENT_STATEMENT` (`Operations → Management`), `ADDENDUM` (`Legal → Management`). | Cao |
| **TC-PB17-02** | Gửi duyệt bảng giá `Draft` kèm `Idempotency-Key` & chống double submit | BG1 ở `Draft` có 2 dòng dịch vụ | Gửi 2 lần `POST /api/price-lists/{id}/submit` cùng header `Idempotency-Key` | Lần 1 `201 Created`, lần 2 `200 OK` (`isIdempotentReplay = true`), chỉ có đúng 1 `WorkflowInstance` `InProgress` và 1 Outbox `workflow.submitted`. | Cao |
| **TC-PB17-03** | Duyệt đủ 2 bước (`chi.le` → `huy.vo`) khi `validFrom <= todayVN <= validTo` chuyển thẳng `Effective` và không spam kép thông báo | BG1 đang `Submitted`, hiệu lực phủ `todayVN` | `chi.le` duyệt Bước 1 (`UnderReview`), `huy.vo` duyệt Bước 2 | BG1 chuyển thẳng **`Effective`** (`approvedAt != null`, `effectiveAt != null`); trong `outbox_events` chỉ có **1 sự kiện `workflow.approved`** (không phát thừa `price_list.activated`). | Cao |
| **TC-PB17-04** | Duyệt đủ 2 bước khi `validFrom > todayVN` dừng ở trạng thái `Approved` | BG_future có `validFrom = todayVN + 10 ngày` | Duyệt đủ 2 bước | BG_future chuyển **`Approved`** (`effectiveAt == null`), chờ Lifecycle Job kích hoạt đúng ngày. | Cao |
| **TC-PB17-05** | **`PRC-06`**: Bảng giá bị `Reject` được phép chỉnh sửa (`Rejected → Draft`) và gửi duyệt lại Vòng 2 | BG1 bị `chi.le` từ chối ở Vòng 1 (`Status = Rejected`) | `Sales` gọi `PUT /api/price-lists/{id}` sửa đơn giá → gọi `POST /api/price-lists/{id}/submit` → duyệt Vòng 2 | `PUT` trả `200 OK` chuyển `Rejected → Draft` (ghi `AuditLog`); Vòng 2 tạo `WorkflowInstance` mới; `GET /api/approvals/progress?documentTypeCode=PRICE_LIST` trả đủ `totalRounds = 2` (Vòng 1 `Rejected`, Vòng 2 `Approved`). | Cao |
| **TC-PB17-06** | **`PRC-04`**: Tạo phiên bản mới (`v2`) từ bảng giá `Effective` (`v1`) & kiểm `UNIQUE(root, version)` | BG1 (`v1`, `Effective`, `01/01–31/12`) | `POST /api/price-lists/{v1Id}/new-version` với `validFrom = 01/07`, `validTo = 31/12` | `201 Created`: tạo `BG2` (`versionNumber = 2`, `rootPriceListId = v1.Id`, `parentPriceListId = v1.Id`, `status = Draft`, `isReferencedByBilling = false`, sao chép đủ `items`); `v1` vẫn giữ `Effective`. | Cao |
| **TC-PB17-07** | Chặn tạo phiên bản mới song song khi chuỗi đã có bản mở | Chuỗi `v1` đang có `v2` ở trạng thái `Draft`/`Submitted`/`Approved` | Gọi lại `POST /api/price-lists/{v1Id}/new-version` | `409 Conflict`, `errorCode = "PRICE_LIST_OPEN_VERSION_EXISTS"`. | Cao |
| **TC-PB17-08** | **`PRC-04` Bảo toàn giá lịch sử & Thứ tự SQL**: Khi `v2` (`01/07–31/12`) kích hoạt `Effective`, tự động cắt `v1.valid_to = 30/06` và hạ `v1 → Superseded` không nổ `23P01` | `v1` (`01/01–31/12`, `Effective`) và `v2` (`01/07–31/12`, `v2.Id < v1.Id` hoặc ngẫu nhiên) | Duyệt bước cuối `v2` (hoặc chạy Lifecycle Job tại `01/07`) | `200 OK` (không nổ `23P01`); `v1.Status == "Superseded"`, **`v1.ValidTo == 2026-06-30`**, `v1.SupersededAt != null`, ghi `AuditLog` (`SUPERSEDE`); `v2.Status == "Effective"`. | Cao |
| **TC-PB17-09** | **`PRC-05` (Kiểm chứng sớm)**: Chặn sửa & xóa bảng giá có `is_referenced_by_billing = true`, vẫn cho tạo `v2` mới | Cập nhật `is_referenced_by_billing = true` trên bảng giá trong DB test | Gọi `PUT`, `DELETE` và sau đó gọi `POST .../new-version` | `PUT` & `DELETE` trả **`422 PRICE_LIST_BILLING_LOCKED`**; `POST /new-version` trả `201 Created` với `v2.isReferencedByBilling == false`. | Cao |
| **TC-PB17-10** | Chặn sửa trực tiếp bảng giá đang `Effective`/`Approved`/`Superseded`/`Expired` | Bảng giá ở các trạng thái khóa | `PUT /api/price-lists/{id}` | `422 Unprocessable Entity`, `errorCode = "PRICE_LIST_EDIT_FORBIDDEN"`. | Trung bình |
| **TC-PB17-11** | Lifecycle Job tự động kích hoạt `Approved → Effective` (kèm `Superseded` `v1`) và `Effective → Expired` theo lịch `UTC+7` | `BG_future` (`Approved`, `validFrom = D`), `BG_old` (`Effective`, `validTo = D - 1`) | Chạy `DocumentLifecycleService.RunAsync(asOfDate = D)` | `BG_future` → `Effective` (Outbox `price_list.activated`), `BG_old` → `Expired` (Outbox `price_list.expired`), ghi `AuditLog` tác nhân `SYSTEM \| Tác vụ tự động`. | Cao |
| **TC-PB17-12** | `GET /api/approvals/pending` trả `valueSummaryLabel` cho Bảng giá & lọc theo `documentTypeCode=PRICE_LIST` | `chi.le` đang có 1 Bảng giá 4 hạng mục chờ duyệt | `GET /api/approvals/pending?documentTypeCode=PRICE_LIST` | `200 OK`; phần tử có `documentTypeCode = "PRICE_LIST"`, `contractValue = null`, `valueSummaryLabel = "4 hạng mục giá"`. | Trung bình |

---

## 4. Kịch bản Kiểm thử `PB-18` — Ghi nhận Sản lượng Thực tế & Gợi ý Dịch vụ

| Mã TC | Tên kịch bản | Tiền điều kiện | Bước thực hiện / Dữ liệu đầu vào | Kết quả mong đợi | Mức độ |
| :---: | :--- | :--- | :--- | :--- | :---: |
| **TC-PB18-01** | Phòng Khai thác tạo bản ghi sản lượng mới cho hợp đồng `Active` | Đăng nhập `binh.tran` (`Operations`); HĐ H1 `Active` (`01/01–31/12/2026`) | `POST /api/actual-volumes` kỳ `2026-12`, `periodFrom=2026-12-01`, `periodTo=2026-12-31`, gồm 4 dòng (Container, Tấn, Chuyến, Ngày lưu kho) | `201 Created`; cấp mã `SL-2026-NNN`, `status = "Draft"`, `customerId == H1.CustomerId`, ghi `AuditLog` (`CREATE`). | Cao |
| **TC-PB18-02** | Chặn tạo bản ghi sản lượng cho hợp đồng chưa `Active` (`Draft`/`Approved`/`Expired`) | HĐ H_draft đang `Draft` hoặc `Expired` | `POST /api/actual-volumes` với `contractId = H_draft` | `422 Unprocessable Entity`, `errorCode = "CONTRACT_NOT_ACTIVE_FOR_VOLUME"`. | Cao |
| **TC-PB18-03** | Chặn tạo trùng kỳ `billingPeriod` trên cùng một hợp đồng | Đã có `SL-2026-001` cho `(H1, 2026-12)` | `POST /api/actual-volumes` lần 2 cho `(H1, 2026-12)` | `409 Conflict`, `errorCode = "ACTUAL_VOLUME_PERIOD_EXISTS"`. | Cao |
| **TC-PB18-04** | Chặn khoảng ngày `[periodFrom, periodTo]` vượt ngoài tháng `billingPeriod` hoặc ngoài hiệu lực hợp đồng | HĐ H1 hiệu lực `15/12/2026–31/12/2026` | `POST /api/actual-volumes` kỳ `2026-12` với `periodFrom = 2026-12-01` | `422 Unprocessable Entity`, `errorCode = "VOLUME_STATUS_TRANSITION_INVALID"` (hoặc `400` validation). | Cao |
| **TC-PB18-05** | Chặn `quantity <= 0` hoặc `operationDate` nằm ngoài `[periodFrom, periodTo]` | Đăng nhập `Operations` | `POST /api/actual-volumes` có dòng `quantity = 0` hoặc `operationDate = 2026-11-30` | `400 Bad Request` (`ValidationProblemDetails`). | Trung bình |
| **TC-PB18-06** | Chỉnh sửa và xóa bản ghi sản lượng khi đang `Draft` | SL1 đang `Draft` | `PUT /api/actual-volumes/{id}` cập nhật số lượng; tạo SL2 rồi `DELETE /api/actual-volumes/{sl2Id}` | `PUT` trả `200 OK` tăng `rowVersion`, `DELETE` trả `204 No Content`, ghi đủ `AuditLog`. | Cao |
| **TC-PB18-07** | Gợi ý dịch vụ ưu tiên **Bảng giá Hợp đồng (`Contract`) > Bảng giá Khách hàng (`Customer`)** | H1 có BG cấp `Contract` cho `DV-CONT-20` (`500.000 ₫`) và KH có BG cấp `Customer` cho `DV-CONT-20` (`600.000 ₫`) + `DV-VC-NOIDIA` (`2.000.000 ₫`) | `GET /api/actual-volumes/contracts/{H1}/suggested-services` | `200 OK`; trả về `DV-CONT-20` theo nguồn `Contract` (`500.000 ₫`) và `DV-VC-NOIDIA` theo nguồn `Customer` (`2.000.000 ₫`). | Cao |
| **TC-PB18-08** | Gợi ý dịch vụ fallback về danh mục chuẩn khi hợp đồng chưa có bảng giá `Effective` | H2 `Active` chưa có bảng giá hiệu lực nào | `GET /api/actual-volumes/contracts/{H2}/suggested-services` | `200 OK`; trả danh sách dịch vụ chuẩn ABC Logistics với `source = "Catalog"`. | Trung bình |
| **TC-PB18-09** | Lọc & phân trang `GET /api/actual-volumes` theo `contractId`, `customerId`, `billingPeriod`, `status` | Có nhiều bản ghi ở các kỳ và trạng thái khác nhau | Gọi `GET /api/actual-volumes` với từng tham số lọc | `200 OK`; trả đúng bản ghi khớp và metadata phân trang chính xác. | Trung bình |
| **TC-PB18-10** | Kiểm tra RBAC Sản lượng (`Sales`/`Accounting`/`Legal`/`Management` bị chặn `POST`/`PUT`/`DELETE`) | Đăng nhập lần lượt `Sales`, `Accounting`, `Legal`, `Management` | Gọi `POST /api/actual-volumes`, `PUT`, `DELETE` | Trả `403 Forbidden`; riêng `GET` trả `200 OK` cho đủ 6 vai trò. | Cao |

---

## 5. Kịch bản Kiểm thử `PB-19` — Đối soát, Khóa kỳ & Mở khóa Đặc biệt (`PAY-02`)

| Mã TC | Tên kịch bản | Tiền điều kiện | Bước thực hiện / Dữ liệu đầu vào | Kết quả mong đợi | Mức độ |
| :---: | :--- | :--- | :--- | :--- | :---: |
| **TC-PB19-01** | Luồng chuẩn `Draft → Reconciled → Locked` | SL1 đang `Draft` có 2 dòng > 0 | `Operations`/`Accounting` gọi `POST .../reconcile` → `Operations`/`Management` gọi `POST .../lock` | Lần lượt chuyển `Reconciled` (`reconciledBy/At != null`, `AuditLog RECONCILE`) → `Locked` (`lockedBy/At != null`, `AuditLog LOCK_PERIOD`). | Cao |
| **TC-PB19-02** | Mở lại bản nháp từ `Reconciled` (`reopen-draft`) có lý do | SL1 đang `Reconciled` | `POST /api/actual-volumes/{id}/reopen-draft` với lý do `< 5` ký tự → rồi nhập lý do `>= 5` ký tự | Lý do ngắn trả `400`/`422`; lý do hợp lệ trả `200 OK`, chuyển `Draft`, ghi `AuditLog` (`REOPEN_DRAFT`). | Trung bình |
| **TC-PB19-03** | Chặn khóa thẳng từ `Draft` bỏ qua bước Đối soát | SL1 đang `Draft` | Gọi thẳng `POST /api/actual-volumes/{id}/lock` | `422 Unprocessable Entity`, `errorCode = "VOLUME_STATUS_TRANSITION_INVALID"`. | Cao |
| **TC-PB19-04** | Chặn chỉnh sửa & xóa bản ghi đã khóa kỳ (`PAY-02`) | SL1 đang `Locked` | `Operations` hoặc `Admin` gọi `PUT` hoặc `DELETE /api/actual-volumes/{id}` | `422 Unprocessable Entity`, `errorCode = "VOLUME_PERIOD_LOCKED"`. | Cao |
| **TC-PB19-05** | Cho phép chốt sổ (`reconcile`/`lock`) đầu tháng sau khi hợp đồng vừa chuyển `Expired` | SL1 kỳ `2026-12` đã tạo hợp lệ; sang `01/01/2027` hợp đồng H1 vừa tự chuyển `Expired` | Gọi `POST .../reconcile` và `POST .../lock` | Cả 2 đều thành công `200 OK` (chỉ chặn nếu hợp đồng bị `Cancelled`). | Cao |
| **TC-PB19-06** | **Concurrency `Task.WhenAll` (`PAY-02`)**: Sửa `PUT` và Khóa kỳ `POST /lock` (hoặc 2 lệnh chuyển trạng thái) chạy đồng thời | SL1 đang `Draft`/`Reconciled` cùng `rowVersion` | Gửi đồng thời `PUT` và `POST .../reconcile` (hoặc 2 lệnh `POST .../lock`) bằng `Task.WhenAll` | Khóa hàng `FOR UPDATE` + `rowVersion` bảo đảm không mất cập nhật: 1 yêu cầu thành công, yêu cầu kia nhận `409 CONCURRENCY_CONFLICT` hoặc `422`. | Cao |
| **TC-PB19-07** | Chỉ `Management` và `Admin` được gọi `POST /api/actual-volumes/{id}/unlock` | SL1 đang `Locked` | `Sales`, `Operations`, `Accounting`, `Legal` gọi `POST .../unlock` | Tất cả 4 vai trò trên nhận **`403 Forbidden`**. | Cao |
| **TC-PB19-08** | Mở khóa đặc biệt bắt buộc lý do ≥ 10 ký tự | Đăng nhập `huy.vo` (`Management`), SL1 đang `Locked` | Gọi `POST .../unlock` với `reason = "sai so"` (6 ký tự) | `422 Unprocessable Entity`, `errorCode = "VOLUME_UNLOCK_REASON_REQUIRED"`. | Cao |
| **TC-PB19-09** | Mở khóa đặc biệt thành công: reset `locked_*`/`reconciled_*`, tăng `unlockCount`, ghi `AuditLog` & phát Outbox `actual_volume.unlocked` | Đăng nhập `huy.vo` (`Management`), SL1 đang `Locked` (`isBilled = false`) | Gọi `POST .../unlock` với `reason = "Điều chỉnh lại số liệu container theo biên bản đối chiếu cảng"` → chạy `OutboxProcessor` | `200 OK`: `status = "Draft"`, **`lockedBy = null`, `lockedAt = null`, `reconciledBy = null`, `reconciledAt = null`**, `unlockCount = 1`, `unlockedBy = "BGD-001 \| Võ Hoàng Huy"`, ghi `AuditLog` (`UNLOCK_PERIOD`), người tạo ở Phòng Khai thác nhận thông báo `Warning` trên `/notifications`. | Cao |
| **TC-PB19-10** | Chặn mở khóa kỳ sản lượng đã lập bảng thanh toán (`is_billed = true`) | Cập nhật `is_billed = true` trên SL1 `Locked` trong DB test | `Admin` gọi `POST .../unlock` với lý do hợp lệ | `422 Unprocessable Entity`, `errorCode = "VOLUME_ALREADY_BILLED"`. | Cao |

---

## 6. Kịch bản Kiểm thử `PB-20` — Hồ sơ Khách hàng 360°

| Mã TC | Tên kịch bản | Tiền điều kiện | Bước thực hiện / Dữ liệu đầu vào | Kết quả mong đợi | Mức độ |
| :---: | :--- | :--- | :--- | :--- | :---: |
| **TC-PB20-01** | `GET /api/customers/{id}/overview` trả chính xác 8 chỉ số KPI từ PostgreSQL | `KH-ABC-001` có 2 HĐ `Active` (1 HĐ còn 10 ngày hết hạn), 1 HĐ `Draft`, 1 Bảng giá `Effective`, 1 Bảng giá `Draft`, 1 Sản lượng `Locked` | Gọi `GET /api/customers/{kh1Id}/overview` | `200 OK`; `totalContracts = 3`, `activeContracts = 2`, `expiringSoonContracts = 1`, `totalActiveContractValue` bằng đúng tổng 2 HĐ `Active`, `totalPriceLists = 2`, `effectivePriceLists = 1`, `totalActualVolumeRecords = 1`, `lockedVolumeRecords = 1`. | Cao |
| **TC-PB20-02** | `GET /api/customers/{id}/overview` trả `404 CUSTOMER_NOT_FOUND` khi `id` không tồn tại | `Guid.NewGuid()` ngẫu nhiên | Gọi `GET /api/customers/{unknownId}/overview` | `404 Not Found`, `errorCode = "CUSTOMER_NOT_FOUND"`. | Trung bình |
| **TC-PB20-03** | Toàn bộ 6 vai trò đăng nhập đều truy cập được `GET /api/customers/{id}/overview` | Đăng nhập lần lượt 6 vai trò | Gọi `GET /api/customers/{kh1Id}/overview` | Cả 6 vai trò trả `200 OK`; chưa đăng nhập trả `401 Unauthorized`. | Trung bình |
| **TC-PB20-04** | Lọc chéo 3 tab `/customers/:id` chỉ hiển thị đúng dữ liệu của khách hàng đang mở | Có dữ liệu ở cả `KH-ABC-001` và `KH-ABC-002` | Mở `/customers/{kh1Id}` và chuyển 3 tab `Hợp đồng`, `Bảng giá`, `Sản lượng thực tế` | Không lẫn dữ liệu của `KH-ABC-002`; số lượng dòng khớp 100% các thẻ KPI. | Cao |
| **TC-PB20-05** | Điều hướng từ `/customers` → `/customers/:id` → chi tiết HĐ / Bảng giá / Sản lượng | Mở `/customers` | Bấm tên/nút xem `KH-ABC-001` → bấm 1 bảng giá → quay lại bấm `+ Tạo bảng giá` | Điều hướng chính xác; form tạo mới tự điền sẵn `customerId = KH-ABC-001`. | Trung bình |
| **TC-PB20-06** | Ẩn nút `+ Tạo hợp đồng` / `+ Tạo bảng giá` trên `/customers/:id` với vai trò không có quyền ghi | Đăng nhập `binh.tran` (`Operations`) hoặc `chi.le` (`Accounting`) | Mở `/customers/{kh1Id}` | Không hiển thị nút tạo hợp đồng/bảng giá; vẫn xem đầy đủ 3 tab. | Trung bình |

---

## 7. Kịch bản Kiểm thử `PB-28` — Cảnh báo Sắp hết hạn `30/15/7` ngày

| Mã TC | Tên kịch bản | Tiền điều kiện | Bước thực hiện / Dữ liệu đầu vào | Kết quả mong đợi | Mức độ |
| :---: | :--- | :--- | :--- | :--- | :---: |
| **TC-PB28-01** | Phát cảnh báo mốc `30d` (`Info`) cho HĐ `Active` & Bảng giá `Effective` còn 25 ngày | HĐ H1 `Active` & BG1 `Effective` đều còn 25 ngày đến hạn | Chạy `DocumentLifecycleService.RunAsync(asOfDate)` → chạy `OutboxProcessor` | Tạo 1 Outbox `contract.expiring_soon` và 1 Outbox `price_list.expiring_soon` khóa `:30d`; tạo thông báo mức `Info` tới người tạo (`Sales`) và các tài khoản `Management` Active. | Cao |
| **TC-PB28-02** | Phát cảnh báo mốc `15d` (`Warning`) khi còn 12 ngày và mốc `7d` (`Danger`) khi còn 5 ngày | HĐ H1 & BG1 còn 12 ngày, sau đó tiến đồng hồ còn 5 ngày | Chạy `DocumentLifecycleService.RunAsync` ở 2 mốc ngày | Mốc 12 ngày phát khóa `:15d` (`Warning`); mốc 5 ngày phát khóa `:7d` (`Danger`), đầy đủ `ActionUrl` trỏ đúng `/contracts/{id}` và `/price-lists/{id}`. | Cao |
| **TC-PB28-03** | **Chống lỗi `23505` Rollback khi chạy lặp**: Chạy `DocumentLifecycleService.RunAsync` 2 lần liên tiếp cùng ngày (và ngày hôm sau vẫn trong cùng mốc `15d`) | HĐ H1 còn 14 ngày (`15d`) + HĐ H2 `Approved` đến ngày kích hoạt | Chạy `RunAsync(D)` lần 1 → chạy `RunAsync(D)` lần 2 → chạy `RunAsync(D+1)` (còn 13 ngày) | **Không phát sinh ngoại lệ `23505`**, không rollback kích hoạt H2; số Outbox `contract.expiring_soon` cho H1 mốc `15d` giữ nguyên đúng **1 bản ghi**. | Cao |
| **TC-PB28-04** | Không gửi cảnh báo cho hồ sơ còn `> 30` ngày hoặc không ở trạng thái `Active`/`Effective` | HĐ `Draft` còn 5 ngày, HĐ `Active` còn 45 ngày, BG `Superseded` còn 3 ngày | Chạy `DocumentLifecycleService.RunAsync` | `expiringContractAlertCount == 0`, `expiringPriceListAlertCount == 0`. | Cao |
| **TC-PB28-05** | Sau khi ngày hết hạn thay đổi (chuẩn bị cho Phụ lục gia hạn S06), cảnh báo lại theo mốc ngày mới | HĐ H1 đã cảnh báo `:30d` cho `2026-12-31`, sau đó `EffectiveTo` đổi thành `2027-06-30` | Chạy `RunAsync(2027-06-05)` (còn 25 ngày) | Khóa idempotency chứa `20270630:30d` khác khóa cũ → phát cảnh báo mới bình thường. | Trung bình |
| **TC-PB28-06** | Endpoint mới `POST /api/admin/jobs/document-lifecycle/run` bảo vệ RBAC chỉ `Admin` | Đăng nhập `Sales`/`Management` vs `Admin` | Gọi `POST /api/admin/jobs/document-lifecycle/run` | `Sales`/`Management` trả `403 Forbidden`; `Admin` trả `200 OK` kèm đầy đủ thống kê hợp đồng, bảng giá & cảnh báo. | Cao |
| **TC-PB28-07** | Giữ nguyên tương thích ngược `POST /api/admin/jobs/contract-lifecycle/run` và constructor 6 tham số của `ContractLifecycleService` | Bộ test Sprint 04 hiện hữu | Chạy toàn bộ `Sprint04OutboxNotificationsLifecycleTests` | 100% xanh, không cần sửa bất kỳ dòng test Sprint 04 nào. | Cao |
| **TC-PB28-08** | Khử trùng người nhận nếu cùng người tạo có vai trò `Admin`/`Management` | Người tạo đồng thời nằm trong nhóm `Management` | Chạy `DocumentLifecycleNotificationOutboxEventHandler` | Mỗi `(outboxEventId, recipientUserId)` chỉ sinh đúng 1 bản ghi `notifications` nhờ `UNIQUE(dedup_key)`. | Trung bình |

---

## 8. Kịch bản Kiểm thử Giao diện & E2E (`1366×768`)

| Mã TC | Tên kịch bản | Bước thực hiện | Kết quả mong đợi | Mức độ |
| :---: | :--- | :--- | :--- | :---: |
| **TC-UX-01** | Không tràn ngang (`0.00px`) trên mọi màn hình mới tại `1366×768` | Mở `/price-lists`, `/actual-volumes`, `/customers/:id` (3 tab), `/approvals` tại viewport `1366×768` | Đo DOM `table.scrollWidth <= container.clientWidth` đạt `0.00px` tràn ngang; không hiện thanh cuộn ngang trang. | Cao |
| **TC-UX-02** | Chiều cao Sidebar `Admin` vừa vặn laptop `1366×768` | Đăng nhập `admin`, đứng tại `/` và `/price-lists` | Cụm Quản trị mặc định thu gọn (`~608px`), toàn bộ 9 mục điều hướng hiển thị trọn vẹn không bị thanh cuộn trắng che khuất. | Cao |
| **TC-UX-03** | Hộp thoại `ApprovalDecisionModal` đúng `PRC-06` & màu `<Badge />` `PeriodLocked` | Từ chối Bảng giá trên `/approvals` và xem Sản lượng đã khóa kỳ | Hộp thoại Từ chối Bảng giá nêu rõ cho phép sửa & gửi duyệt lại; badge *Đã khóa kỳ* dùng màu xanh chàm/xanh lục (không dùng đỏ của tài khoản bị khóa). | Cao |
| **TC-UX-04** | Lưu tạm `sessionStorage`, xác nhận hủy & 100% tiếng Việt nghiệp vụ | Nhập dở form Bảng giá, Sản lượng, modal Khách hàng → chuyển trang quay lại → bấm Hủy; kiểm tra `/audit-logs` & `/admin/outbox` | Dữ liệu nháp tự khôi phục; bấm Hủy hiện modal xác nhận; 100% nhãn, trạng thái, bảng diff nhật ký và danh mục sự kiện hiển thị tiếng Việt chuẩn, không có mã kỹ thuật. | Cao |
