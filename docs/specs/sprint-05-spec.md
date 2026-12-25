# Tài liệu Đặc tả Nghiệp vụ & Hợp đồng API — Sprint 05
## Dự án: Hệ thống Quản trị Kinh doanh — Công ty ABC Logistics (`ABC Business Management`)

| Thuộc tính | Nội dung chi tiết |
| :--- | :--- |
| **Phạm vi Sprint** | **Sprint 05** (`PB-16`, `PB-17`, `PB-18`, `PB-19`, `PB-20`, `PB-28` — Tổng **29 Story Points**) |
| **Mã công việc (Task)** | `TASK-75` — Phân tích nghiệp vụ và chốt Tài liệu Đặc tả & API Contract Sprint 05 |
| **Liên kết GitHub Issues** | Milestone `#5`, Parent Issues `#149` (`PB-16`), `#150` (`PB-17`), `#151` (`PB-18`), `#152` (`PB-19`), `#153` (`PB-20`), `#154` (`PB-28`), Issue `#156` (`TASK-75`) |
| **Người thực hiện** | Nguyễn Khả Như (`KN12345N`) — Phân tích Nghiệp vụ (BA) |
| **Phiên bản tài liệu** | `v1.0` — Ban hành đầu Chặng 1 Sprint 05 |
| **Tài liệu tham chiếu** | `docs/requirements/QTKD_DATH.pdf` (Mục 4.1, 4.4, 4.5, 4.9, 5.2, 5.3, 5.5), `docs/specs/sprint-03-spec.md`, `docs/specs/sprint-04-spec.md` |

---

## 1. Mục tiêu Nghiệp vụ & Bối cảnh Mở rộng Sprint 05

Sau khi hoàn thiện 100% nền tảng cốt lõi đa chứng từ ở Sprint 01–04 (JWT/RBAC 6 vai trò, Khách hàng, Hợp đồng, Động cơ Phê duyệt động 2 tầng `IDocumentApprovalHandler`, cấp mã tuần tự `document_code_sequences`, Outbox Pattern `SKIP LOCKED`, Thông báo bất đồng bộ chống IDOR và Vòng đời Hợp đồng theo múi giờ Việt Nam `UTC+7`), **Sprint 05** mở rộng hệ thống sang 4 mảng nghiệp vụ kế tiếp trong quy trình Quản trị Kinh doanh ABC Logistics:

1. **Quản lý Bảng giá Dịch vụ (`PB-16`, `PB-17`)**: Thiết lập bảng giá theo Khách hàng hoặc Hợp đồng kết hợp Nhóm dịch vụ (`PRC-01`), kiểm soát thời gian hiệu lực (`PRC-02`), chống chồng lấn thời gian hiệu lực ở cả tầng dịch vụ và tầng CSDL PostgreSQL (`PRC-03`), tích hợp quy trình phê duyệt động `PRICE_LIST` cho phép chỉnh sửa & gửi duyệt lại khi bị từ chối (`PRC-06`), quản lý phiên bản tự động cắt gọn ngày kết thúc và chuyển bản cũ sang `Superseded` (`PRC-04`), khóa sửa trực tiếp bảng giá đã dùng tính phí (`PRC-05`), và tự động chuyển hiệu lực/hết hạn theo lịch Việt Nam `UTC+7`.
2. **Quản lý Sản lượng Thực tế & Khóa kỳ (`PB-18`, `PB-19`)**: Phòng Khai thác ghi nhận sản lượng thực tế theo hợp đồng `Active` và kỳ vận hành `YYYY-MM` (container, tấn hàng, chuyến vận chuyển, ngày lưu kho, giờ thiết bị), đối soát và khóa kỳ (`Draft → Reconciled → Locked`) làm đầu vào đáng tin cậy cho tính cước ở Sprint 06 (`PAY-02`), chỉ cho phép `Management`/`Admin` mở khóa đặc biệt khi có lý do bắt buộc ≥ 10 ký tự kèm Audit Log và thông báo bất đồng bộ.
3. **Tra cứu Khách hàng 360° (`PB-20`)**: Trang chi tiết khách hàng `/customers/:id` tổng hợp chỉ số KPI thực tế từ CSDL và cung cấp 3 tab tra cứu liên kết trực tiếp tới Hợp đồng, Bảng giá và Sản lượng thực tế của khách hàng đó (sẵn sàng mở rộng tab Bảng thanh toán ở Sprint 06 và Công nợ ở Sprint 07).
4. **Cảnh báo Sắp hết hạn Tự động (`PB-28`)**: Tác vụ nền `IDocumentLifecycleService` quét Hợp đồng `Active` và Bảng giá `Effective` sắp hết hạn theo 3 mốc cấu hình (`30 / 15 / 7` ngày trước ngày hết hạn theo lịch Việt Nam `UTC+7`), phát sự kiện qua Outbox tới người phụ trách và Ban Giám đốc với cơ chế lọc khóa chống gửi trùng.

---

## 2. Quy tắc Nghiệp vụ Chi tiết (Acceptance Criteria & Business Rules)

### 2.1. Danh mục Nhóm Dịch vụ & Đơn vị tính Chuẩn ABC Logistics
Để bảo đảm dữ liệu giữa **Bảng giá (`PB-16`)**, **Sản lượng thực tế (`PB-18`)** và **Engine Tính cước (`PB-21` Sprint 06)** đối khớp chính xác tuyệt đối, hệ thống chuẩn hóa danh mục cố định sau:

| Nhóm dịch vụ (`ServiceCategory`) | Tên hiển thị tiếng Việt | Đơn vị tính thường dùng (`UnitOfMeasure`) | Mã dịch vụ gợi ý mẫu |
| :--- | :--- | :--- | :--- |
| `CONTAINER_OPS` | Khai thác Container & Cảng | `CONTAINER` (Container), `EQUIPMENT_HOUR` (Giờ thiết bị) | `DV-CONT-20`, `DV-CONT-40`, `DV-CANG-NANGHA` |
| `TRANSPORT` | Vận chuyển hàng hóa | `TRIP` (Chuyến), `CONTAINER` (Container), `TON` (Tấn hàng) | `DV-VC-NOIDIA`, `DV-VC-CONT20`, `DV-VC-CONT40` |
| `WAREHOUSING` | Lưu kho & bãi | `STORAGE_DAY` (Ngày lưu kho), `TON` (Tấn hàng) | `DV-LK-KHO`, `DV-LK-BAI`, `DV-LK-LANH` |
| `HANDLING` | Bốc xếp & vận hành thiết bị | `TON` (Tấn hàng), `CONTAINER` (Container), `EQUIPMENT_HOUR` (Giờ thiết bị) | `DV-BX-TON`, `DV-BX-CONT`, `DV-TB-XENANG` |

- **Danh sách đơn vị đo chuẩn (`UnitOfMeasure`)**:
  - `CONTAINER` → `Container`
  - `TON` → `Tấn hàng`
  - `TRIP` → `Chuyến`
  - `STORAGE_DAY` → `Ngày lưu kho`
  - `EQUIPMENT_HOUR` → `Giờ thiết bị`
- **Đơn vị tiền tệ chuẩn**: Khóa thống nhất `'VND'` trên toàn bộ Bảng giá (`CHECK (currency = 'VND')`), đồng bộ với Hợp đồng và chuẩn hiển thị tiền tệ `formatCurrencyVND` để tránh sai lệch cộng dồn tiền tệ khi tính cước ở Sprint 06.

### 2.2. Quy tắc Bảng giá Dịch vụ (`PB-16`, `PB-17` — `PRC-01` .. `PRC-06`)

- **`PRC-01` — Phạm vi áp dụng rõ ràng (`ScopeType`)**:
  - Mỗi bảng giá phải khai báo `scopeType` thuộc `Contract` (Áp dụng riêng cho một Hợp đồng cụ thể) hoặc `Customer` (Áp dụng chung cho một Khách hàng), đi kèm `customerId` bắt buộc (khách hàng phải ở trạng thái `Active`) và `serviceCategory` thuộc 4 nhóm dịch vụ chuẩn.
  - Nếu `scopeType == "Contract"`: `contractId` bắt buộc khác `null`, hợp đồng phải thuộc đúng `customerId` đó và ở trạng thái `Approved` hoặc `Active` (trả `422 PRICE_LIST_SCOPE_INVALID` nếu vi phạm).
  - Nếu `scopeType == "Customer"`: `contractId` bắt buộc phải là `null`.
  - **Quy tắc ưu tiên phân giải đơn giá (`Contract > Customer`)**: Khi tra cứu gợi ý dịch vụ cho Sản lượng (Sprint 05) và tính cước Bảng thanh toán (Sprint 06) theo cặp `(serviceCategory, serviceCode)`, hệ thống luôn ưu tiên đơn giá từ Bảng giá hiệu lực ở cấp `Contract` trước; mã/nhóm dịch vụ nào không có bảng giá riêng theo hợp đồng mới tự động áp dụng Bảng giá hiệu lực cấp `Customer` (`contract_id IS NULL`).

- **`PRC-02` — Thời gian hiệu lực hợp lệ**:
  - Bắt buộc nhập `validFrom` và `validTo`; luôn thỏa mãn `validFrom <= validTo` (ràng buộc ở cả FluentValidation lẫn `CHECK (valid_from <= valid_to)` trong PostgreSQL).
  - Nếu `scopeType == "Contract"`: khoảng `[validFrom, validTo]` phải giao (có phần trùng hợp lệ) với thời hạn hiệu lực `[contract.EffectiveFrom, contract.EffectiveTo]` của hợp đồng.

- **`PRC-03` — Chống chồng lấn thời gian hiệu lực bảng giá `Effective` (Bảo vệ 2 tầng)**:
  - **Không cho phép** tồn tại đồng thời hai bảng giá `Effective` có khoảng đóng `[validFrom, validTo]` giao nhau cho cùng bộ định danh phạm vi `(customerId, COALESCE(contractId, Guid.Empty), serviceCategory)`.
  - **Tầng 1 — Kiểm soát ứng dụng + khóa `pg_advisory_xact_lock`**: Mọi thao tác `Create`, `Update`, `Submit`, `Approve` (bước cuối) và tác vụ `LifecycleJob` kích hoạt `Approved → Effective` đều lấy khóa transaction advisory theo `(customerId, contractId ?? Guid.Empty, serviceCategory)`:
    - Nếu tồn tại bảng giá **khác chuỗi phiên bản** (`root_price_list_id != current.RootPriceListId`) đang ở trạng thái `Effective` hoặc `Approved` bị giao khoảng thời gian → chặn ngay và trả `409 Conflict` (`PRICE_LIST_OVERLAP_CONFLICT`).
  - **Tầng 2 — Ràng buộc cứng PostgreSQL (`btree_gist` partial Exclusion Constraint)**:
    - Ràng buộc `ex_price_lists_no_overlapping_effective` áp dụng trực tiếp trên bảng `price_lists` với điều kiện `WHERE (status = 'Effective')`. Mọi vi phạm SQLSTATE `23P01` đều được ánh xạ chuẩn sang `409 Conflict` (`PRICE_LIST_OVERLAP_CONFLICT`).

- **`PRC-04` — Quản lý nhiều phiên bản & Tự động chuyển `Superseded` có bảo toàn giá lịch sử**:
  - Hỗ trợ tạo phiên bản kế tiếp (`POST /api/price-lists/{id}/new-version`) từ bảng giá ở trạng thái `Approved`, `Effective`, `Expired` hoặc `Superseded`.
  - Phiên bản mới giữ nguyên `root_price_list_id` (trỏ về phiên bản `v1`), gán `parent_price_list_id = source.Id`, tăng `version_number = MAX(version_number trong chuỗi) + 1`, sinh mã bảng giá mới tuần tự (`BG-YYYY-NNN`), sao chép toàn bộ dòng dịch vụ (`price_list_items`), đặt trạng thái `Draft` và **luôn đặt lại `is_referenced_by_billing = false`**.
  - **Chặn rẽ nhánh song song**: Không cho phép tạo phiên bản mới nếu cùng chuỗi `root_price_list_id` đang có sẵn một phiên bản ở trạng thái mở (`Draft`, `Submitted`, `UnderReview`, `RevisionRequested`, `Approved`) → trả `409 PRICE_LIST_OPEN_VERSION_EXISTS`.
  - **Chuyển tiếp nguyên tử khi phiên bản mới (`v2`) chuyển sang `Effective`** (cả khi hoàn tất bước duyệt cuối lẫn khi Lifecycle Job chạy đến ngày `v2.valid_from`):
    - Trong cùng transaction đã giữ `pg_advisory_xact_lock`, tìm các phiên bản cũ cùng chuỗi `root_price_list_id` đang ở trạng thái `Effective` giao thời gian với `v2`.
    - **Bảo toàn lịch sử cho tính cước kỳ trước (Sprint 06 `PB-21`)**: Nếu `v2.valid_from > v1.valid_from`, tự động cắt gọn `v1.valid_to = v2.valid_from.AddDays(-1)` trước khi chuyển `v1` sang trạng thái `Superseded` (ví dụ `v1` `01/01–31/12` bị `v2` `01/07–31/12` thay thế sẽ chốt lịch sử `v1` còn `01/01–30/06`, giúp Kế toán lập bảng thanh toán kỳ tháng 6 vào đầu tháng 7 vẫn tra được đơn giá đúng mà không chồng lấn).
    - **Thứ tự ghi SQL an toàn với `ex_price_lists_no_overlapping_effective`**: Bắt buộc cập nhật hạ `v1` xuống `Superseded` trước bằng `ExecuteUpdateAsync` (kèm tăng `row_version` và ghi `AuditLog` `SUPERSEDE`) rồi mới cập nhật `v2.Status = Effective` nhằm tránh lỗi `23P01` khi EF Core sắp thứ tự batch `UPDATE` theo `Guid Id`.

- **`PRC-05` — Khóa chỉnh sửa bảng giá đã dùng tính phí**:
  - Cột `is_referenced_by_billing` (mặc định `false`) đánh dấu bảng giá đã từng tham chiếu bởi bảng thanh toán.
  - Mọi thao tác `PUT` hoặc `DELETE` trên bảng giá có `is_referenced_by_billing == true` đều bị chặn cứng bằng **`422 Unprocessable Entity` (`PRICE_LIST_BILLING_LOCKED`)**, hướng dẫn người dùng sử dụng tính năng **Tạo phiên bản mới (`new-version`)**.
  - Tương tự, các bảng giá đang ở trạng thái `Submitted`, `UnderReview`, `Approved`, `Effective`, `Superseded`, `Expired` không cho phép sửa trực tiếp (`422 PRICE_LIST_EDIT_FORBIDDEN`).

- **`PRC-06` — Cho phép chỉnh sửa & gửi duyệt lại Bảng giá bị Từ chối (`Rejected`)**:
  - Khác với Hợp đồng (`CTR-04` chặn sửa bản `Rejected`), Bảng giá ở trạng thái `Rejected` (và `is_referenced_by_billing == false`) **được phép chỉnh sửa trực tiếp** (`PUT /api/price-lists/{id}`) và **gửi duyệt lại** (`POST /api/price-lists/{id}/submit`).
  - Khi gọi `PUT /api/price-lists/{id}` trên bảng giá đang `Rejected`, hệ thống tự chuyển trạng thái `Rejected → Draft` (ghi `AuditLog` hành động `UPDATE` kèm trạng thái trước/sau) để Phòng Kinh doanh rà soát nhiều lần trước khi bấm gửi duyệt Vòng mới.
  - Nếu người dùng bấm `POST /api/price-lists/{id}/submit` trực tiếp khi trạng thái đang `Rejected` (không sửa nội dung) vẫn được chấp nhận nếu đạt đủ điều kiện `PRC-01..03` và có ít nhất 1 hạng mục dịch vụ.

- **Vòng đời Trạng thái Bảng giá (`Sơ đồ 5.2`)**:
  - `Draft` → `Submitted` (gửi duyệt) → `UnderReview` (duyệt bước trung gian) → `RevisionRequested` / `Rejected` / `Approved` / `Effective` / `Expired`.
  - Khi bước duyệt cuối cùng được phê duyệt (`OnWorkflowApprovedAsync`):
    - Nếu `validFrom <= todayVN <= validTo`: chuyển thẳng sang **`Effective`** (đồng thời hạ bản cũ cùng chuỗi sang `Superseded` theo `PRC-04`). Chỉ phát duy nhất 1 sự kiện Outbox `workflow.approved` (ghi rõ đã được phê duyệt và có hiệu lực ngay), không phát thêm `price_list.activated` cùng lúc để tránh lặp thông báo trên chuông người dùng.
    - Nếu `validFrom > todayVN`: chuyển sang **`Approved`** (chờ đến ngày `validFrom`, tác vụ `DocumentLifecycleService` sẽ tự động kích hoạt sang `Effective` và phát sự kiện `price_list.activated`).
    - Nếu `validTo < todayVN`: chuyển sang **`Expired`**.
  - Hàng ngày theo lịch Việt Nam `UTC+7`: tác vụ nền `IDocumentLifecycleService` chuyển `Approved → Effective` (khi `validFrom <= todayVN <= validTo`, kèm `Superseded` bản cũ cùng chuỗi) và `Approved | Effective → Expired` (khi `validTo < todayVN`, phát `price_list.expired`).

### 2.3. Quy tắc Sản lượng Thực tế & Khóa kỳ (`PB-18`, `PB-19` — `PAY-02`)

- **Cấu trúc Kỳ vận hành**:
  - Mỗi bản ghi sản lượng (`actual_volume_records`, mã tự sinh `SL-YYYY-NNN`) gắn với **1 Hợp đồng** và **1 Kỳ thanh toán dạng `YYYY-MM`**, bảo vệ duy nhất bằng `UNIQUE (contract_id, billing_period)` (trùng kỳ trả `409 ACTUAL_VOLUME_PERIOD_EXISTS`).
  - Khoảng ngày `[periodFrom, periodTo]` phải thỏa `periodFrom <= periodTo` và **nằm trọn trong phần giao** của tháng `billingPeriod` với khoảng hiệu lực hợp đồng `[contract.EffectiveFrom, contract.EffectiveTo]`.
  - Mỗi dòng sản lượng (`actual_volume_items`) lưu `serviceCode`, `serviceName`, `serviceCategory`, `unitOfMeasure`, `quantity > 0` (`numeric(18,3)`), tùy chọn `operationDate` (nếu nhập phải thuộc `[periodFrom, periodTo]`), `referenceNo`, `notes` và `priceListItemId` (nếu chọn từ gợi ý bảng giá).

- **Máy trạng thái & Quy tắc Chốt sổ (`Draft → Reconciled → Locked`)**:
  1. **Tạo mới (`POST`)**: Chỉ `Operations` và `Admin`; hợp đồng bắt buộc ở trạng thái **`Active`** (trả `422 CONTRACT_NOT_ACTIVE_FOR_VOLUME` nếu khác); tối thiểu 1 dòng sản lượng hợp lệ.
  2. **Chỉnh sửa / Xóa (`PUT` / `DELETE`)**: Chỉ `Operations` và `Admin` khi bản ghi ở trạng thái **`Draft`** (trả `422 VOLUME_PERIOD_LOCKED` nếu đã `Locked`, hoặc `422 VOLUME_STATUS_TRANSITION_INVALID` nếu đang `Reconciled`). Kiểm tra `expectedRowVersion` kết hợp khóa hàng `FOR UPDATE` để tránh xung đột cập nhật song song với khóa kỳ (`409 CONCURRENCY_CONFLICT`).
  3. **Đối soát (`POST /{id}/reconcile`: `Draft → Reconciled`)**: `Operations`, `Accounting`, `Admin`; yêu cầu bản ghi có tối thiểu 1 dòng sản lượng có `quantity > 0`. Cho phép thực hiện kể cả khi sang đầu tháng sau hợp đồng vừa tự chuyển `Expired` (miễn hợp đồng không bị `Cancelled`), giúp Phòng Khai thác chốt sổ kỳ cuối của hợp đồng không bị gián đoạn.
  4. **Mở lại nháp từ Đối soát (`POST /{id}/reopen-draft`: `Reconciled → Draft`)**: `Operations`, `Accounting`, `Admin`; yêu cầu ghi chú lý do tối thiểu 5 ký tự.
  5. **Khóa kỳ (`POST /{id}/lock`: `Reconciled → Locked`)**: `Operations`, `Management`, `Admin`; khóa cứng dữ liệu làm đầu vào đáng tin cậy cho tính cước (`PAY-02`), cho phép chốt sổ kỳ cuối khi hợp đồng không bị `Cancelled`.
  6. **Mở khóa đặc biệt (`POST /{id}/unlock`: `Locked → Draft`)**:
     - **Chỉ `Management` hoặc `Admin`** (các vai trò khác nhận `403 Forbidden`).
     - Bắt buộc nhập `reason` dài **tối thiểu 10 ký tự** (`422 VOLUME_UNLOCK_REASON_REQUIRED`).
     - Chặn mở khóa nếu bản ghi đã dùng lập bảng thanh toán (`is_billed == true` → `422 VOLUME_ALREADY_BILLED`).
     - Chuyển trạng thái về **`Draft`**, **đặt lại `locked_by = null`, `locked_at = null`, `reconciled_by = null`, `reconciled_at = null`** (để bắt buộc trải qua lại đầy đủ chu trình `Draft → Reconciled → Locked`), lưu vết `unlocked_by`, `unlocked_at`, `unlock_reason`, tăng `unlock_count`, ghi `AuditLog` (`UNLOCK_PERIOD`) và đẩy sự kiện Outbox `actual_volume.unlocked` thông báo cho người tạo bản ghi ở Phòng Khai thác.

### 2.4. Tra cứu Khách hàng 360° (`PB-20`)
- Endpoint `GET /api/customers/{id}/overview` trả về hồ sơ chi tiết khách hàng cùng bộ KPI tổng hợp trực tiếp từ PostgreSQL: `totalContracts`, `activeContracts`, `expiringSoonContracts` (còn `0..30` ngày theo `todayVN`), `totalActiveContractValue`, `totalPriceLists`, `effectivePriceLists`, `totalActualVolumeRecords`, `lockedVolumeRecords`.
- Danh sách chi tiết từng tab trên `/customers/:id` sử dụng lại các API phân trang/lọc chuẩn (`GET /api/contracts?customerId={id}`, `GET /api/price-lists?customerId={id}`, `GET /api/actual-volumes?customerId={id}`).

### 2.5. Cảnh báo Sắp hết hạn Tự động (`PB-28`)
- Cấu hình trong `appsettings.json` mục `"ExpiryAlerts"`: `{ "ThresholdDays": [30, 15, 7] }`.
- Tác vụ `IDocumentLifecycleService` (chạy định kỳ qua `ContractLifecycleBackgroundService` và kích hoạt thủ công bởi `Admin`) chạy 3 bước trong cùng 1 transaction có khóa `pg_try_advisory_xact_lock` (không thay đổi constructor 6 tham số của `ContractLifecycleService` cũ để bảo toàn tương thích ngược):
  1. Cập nhật vòng đời Hợp đồng (`Approved → Active/Expired`, `Active → Expired`).
  2. Cập nhật vòng đời Bảng giá (`Approved → Effective [kèm Superseded & cắt valid_to]`, `Approved | Effective → Expired`).
  3. Quét cảnh báo sắp hết hạn (`ExpiryAlertScanner`) cho Hợp đồng `Active` và Bảng giá `Effective` theo `daysRemaining = endDate.DayNumber - todayVN.DayNumber`:
     - `16 <= daysRemaining <= 30` → mốc `30d`, mức độ `Info`.
     - `8 <= daysRemaining <= 15` → mốc `15d`, mức độ `Warning`.
     - `0 <= daysRemaining <= 7` → mốc `7d`, mức độ `Danger`.
- **Khóa Idempotency & Chống lỗi `23505` khi chạy lặp**:
  - Khóa chuẩn: `exp-alert:{CONTRACT|PRICE_LIST}:{documentId:N}:{endDate:yyyyMMdd}:{30|15|7}d` (nhúng `endDate` để nếu sau này có Phụ lục gia hạn ngày hết hạn mới ở Sprint 06 thì hệ thống vẫn tự động cảnh báo theo mốc mới).
  - Trước khi gọi `outboxService.Enqueue()`, `ExpiryAlertScanner` gom danh sách `candidateKeys` truy vấn 1 lần các khóa đã tồn tại trong `outbox_events` (`AsNoTracking`) và bỏ qua các khóa đã phát hành → đảm bảo chạy lặp N lần không phát trùng và tuyệt đối không làm văng `23505` gây rollback transaction vòng đời.
- **Người nhận thông báo**: Người tạo/người trình hồ sơ (Phòng Kinh doanh) và toàn bộ tài khoản `Management` đang `Active` (khử trùng từng người nhận qua `UNIQUE(notifications.dedup_key)`).
- **Phân tách Handler theo Open/Closed**:
  - `NotificationOutboxEventHandler` bổ sung xử lý sự kiện `actual_volume.unlocked` (đi liền với `ActualVolumeService`).
  - Lớp mới `DocumentLifecycleNotificationOutboxEventHandler : IOutboxEventHandler` xử lý độc lập 4 sự kiện vòng đời & cảnh báo mới: `price_list.activated`, `price_list.expired`, `contract.expiring_soon`, `price_list.expiring_soon`.

---

## 3. Thiết kế Cơ sở Dữ liệu PostgreSQL (4 Bảng Mới & Seed Quy trình)

### 3.1. Bảng `price_lists`
| Cột | Kiểu PostgreSQL | Ràng buộc |
| :--- | :--- | :--- |
| `id` | `uuid` | `PRIMARY KEY` |
| `price_list_code` | `varchar(30)` | `NOT NULL`, `UNIQUE` (`BG-YYYY-NNN` từ `document_code_sequences`) |
| `name` | `varchar(250)` | `NOT NULL` |
| `scope_type` | `varchar(20)` | `NOT NULL`, `CHECK (scope_type IN ('Contract', 'Customer'))` |
| `customer_id` | `uuid` | `NOT NULL`, `FK -> customers(id) ON DELETE RESTRICT` |
| `contract_id` | `uuid` | `NULL`, `FK -> contracts(id) ON DELETE RESTRICT`, `CHECK ((scope_type = 'Contract' AND contract_id IS NOT NULL) OR (scope_type = 'Customer' AND contract_id IS NULL))` |
| `service_category` | `varchar(40)` | `NOT NULL`, `CHECK (service_category IN ('CONTAINER_OPS','TRANSPORT','WAREHOUSING','HANDLING'))` |
| `version_number` | `int` | `NOT NULL DEFAULT 1`, `CHECK (version_number >= 1)` |
| `parent_price_list_id` | `uuid` | `NULL`, `FK -> price_lists(id) ON DELETE SET NULL` |
| `root_price_list_id` | `uuid` | `NOT NULL`, `UNIQUE (root_price_list_id, version_number)` |
| `applied_addendum_id` | `uuid` | `NULL` (cột dự phòng liên kết Phụ lục ở Sprint 06) |
| `valid_from` | `date` | `NOT NULL` |
| `valid_to` | `date` | `NOT NULL`, `CHECK (valid_from <= valid_to)` |
| `currency` | `varchar(10)` | `NOT NULL DEFAULT 'VND'`, `CHECK (currency = 'VND')` |
| `status` | `varchar(30)` | `NOT NULL DEFAULT 'Draft'`, `CHECK (status IN ('Draft','Submitted','UnderReview','RevisionRequested','Rejected','Approved','Effective','Superseded','Expired'))` |
| `is_referenced_by_billing` | `boolean` | `NOT NULL DEFAULT false` |
| `notes` | `varchar(1000)` | `NULL` |
| `created_by` / `updated_by` | `varchar(200)` | `NOT NULL` / `NULL` |
| `approved_at` / `effective_at` / `superseded_at` | `timestamptz` | `NULL` |
| `row_version` | `int` | `NOT NULL DEFAULT 1` (`IsConcurrencyToken`) |
| `created_at` / `updated_at` | `timestamptz` | `NOT NULL` / `NULL` |

- **Ràng buộc chống chồng lấn hiệu lực tầng CSDL (viết tường minh bằng `migrationBuilder.Sql` trong `Up()`, không `DROP EXTENSION` trong `Down()`)**:
```sql
CREATE EXTENSION IF NOT EXISTS btree_gist;

ALTER TABLE price_lists
ADD CONSTRAINT ex_price_lists_no_overlapping_effective
EXCLUDE USING gist (
    customer_id WITH =,
    COALESCE(contract_id, '00000000-0000-0000-0000-000000000000'::uuid) WITH =,
    service_category WITH =,
    daterange(valid_from, valid_to, '[]') WITH &&
)
WHERE (status = 'Effective');
```
- **Indexes**: `ux_price_lists_code`, `ux_price_lists_root_version (root_price_list_id, version_number)`, `ix_price_lists_customer_status (customer_id, status)`, `ix_price_lists_contract_status (contract_id, status)`, `ix_price_lists_lifecycle (status, valid_from, valid_to)`.

### 3.2. Bảng `price_list_items`
| Cột | Kiểu PostgreSQL | Ràng buộc |
| :--- | :--- | :--- |
| `id` | `uuid` | `PRIMARY KEY` |
| `price_list_id` | `uuid` | `NOT NULL`, `FK -> price_lists(id) ON DELETE CASCADE` |
| `service_code` | `varchar(50)` | `NOT NULL`, `UNIQUE (price_list_id, service_code)` |
| `service_name` | `varchar(250)` | `NOT NULL` |
| `unit_of_measure` | `varchar(30)` | `NOT NULL`, `CHECK (unit_of_measure IN ('CONTAINER','TON','TRIP','STORAGE_DAY','EQUIPMENT_HOUR'))` |
| `unit_price` | `numeric(18,2)` | `NOT NULL`, `CHECK (unit_price > 0)` |
| `vat_rate` | `numeric(5,2)` | `NOT NULL DEFAULT 8.00`, `CHECK (vat_rate >= 0 AND vat_rate <= 100)` |
| `description` | `varchar(500)` | `NULL` |
| `sort_order` | `int` | `NOT NULL DEFAULT 1` |

### 3.3. Bảng `actual_volume_records`
| Cột | Kiểu PostgreSQL | Ràng buộc |
| :--- | :--- | :--- |
| `id` | `uuid` | `PRIMARY KEY` |
| `volume_code` | `varchar(30)` | `NOT NULL`, `UNIQUE` (`SL-YYYY-NNN` từ `document_code_sequences`) |
| `customer_id` | `uuid` | `NOT NULL`, `FK -> customers(id) ON DELETE RESTRICT` |
| `contract_id` | `uuid` | `NOT NULL`, `FK -> contracts(id) ON DELETE RESTRICT` |
| `billing_period` | `varchar(7)` | `NOT NULL`, `CHECK (billing_period ~ '^[0-9]{4}-(0[1-9]|1[0-2])$')`, `UNIQUE (contract_id, billing_period)` |
| `period_from` / `period_to` | `date` | `NOT NULL`, `CHECK (period_from <= period_to)` |
| `status` | `varchar(20)` | `NOT NULL DEFAULT 'Draft'`, `CHECK (status IN ('Draft','Reconciled','Locked'))` |
| `is_billed` | `boolean` | `NOT NULL DEFAULT false` |
| `notes` | `varchar(1000)` | `NULL` |
| `reconciled_by` / `reconciled_at` | `varchar(200)` / `timestamptz` | `NULL` |
| `locked_by` / `locked_at` | `varchar(200)` / `timestamptz` | `NULL` |
| `unlocked_by` / `unlocked_at` / `unlock_reason` | `varchar(200)` / `timestamptz` / `varchar(1000)` | `NULL` |
| `unlock_count` | `int` | `NOT NULL DEFAULT 0`, `CHECK (unlock_count >= 0)` |
| `created_by` / `updated_by` | `varchar(200)` | `NOT NULL` / `NULL` |
| `row_version` | `int` | `NOT NULL DEFAULT 1` (`IsConcurrencyToken`) |
| `created_at` / `updated_at` | `timestamptz` | `NOT NULL` / `NULL` |

### 3.4. Bảng `actual_volume_items`
| Cột | Kiểu PostgreSQL | Ràng buộc |
| :--- | :--- | :--- |
| `id` | `uuid` | `PRIMARY KEY` |
| `actual_volume_record_id` | `uuid` | `NOT NULL`, `FK -> actual_volume_records(id) ON DELETE CASCADE` |
| `service_code` | `varchar(50)` | `NOT NULL` |
| `service_name` | `varchar(250)` | `NOT NULL` |
| `service_category` | `varchar(40)` | `NOT NULL`, `CHECK (service_category IN ('CONTAINER_OPS','TRANSPORT','WAREHOUSING','HANDLING'))` |
| `unit_of_measure` | `varchar(30)` | `NOT NULL`, `CHECK (unit_of_measure IN ('CONTAINER','TON','TRIP','STORAGE_DAY','EQUIPMENT_HOUR'))` |
| `quantity` | `numeric(18,3)` | `NOT NULL`, `CHECK (quantity > 0)` |
| `operation_date` | `date` | `NULL` |
| `reference_no` | `varchar(100)` | `NULL` |
| `notes` | `varchar(500)` | `NULL` |
| `price_list_item_id` | `uuid` | `NULL`, `FK -> price_list_items(id) ON DELETE SET NULL` |
| `sort_order` | `int` | `NOT NULL DEFAULT 1` |

### 3.5. Dữ liệu Seed Quy trình Phê duyệt Mặc định (`WorkflowSeedData.cs`)
Bổ sung 3 `WorkflowDefinition` đang kích hoạt (`Version = 1`, `IsActive = true`, GUID cố định) cho 3 loại hồ sơ còn lại:
1. **`PRICE_LIST`** (`44444444-4444-4444-4444-444444444402`): Bước 1 *Kiểm tra đơn giá Kế toán* (`Accounting`, mặc định `chi.le` `...2204`) → Bước 2 *Phê duyệt Ban Giám đốc* (`Management`, mặc định `huy.vo` `...2206`).
2. **`PAYMENT_STATEMENT`** (`44444444-4444-4444-4444-444444444403`): Bước 1 *Đối chiếu sản lượng Khai thác* (`Operations`, mặc định `binh.tran` `...2203`) → Bước 2 *Phê duyệt Ban Giám đốc* (`Management`, mặc định `huy.vo` `...2206`).
3. **`ADDENDUM`** (`44444444-4444-4444-4444-444444444404`): Bước 1 *Rà soát pháp chế* (`Legal`, mặc định `dung.pham` `...2205`) → Bước 2 *Phê duyệt Ban Giám đốc* (`Management`, mặc định `huy.vo` `...2206`).

---

## 4. Ma trận Phân quyền (RBAC 6 Vai trò)

| Chức năng / Endpoint | `Sales` | `Operations` | `Accounting` | `Legal` | `Management` | `Admin` |
| :--- | :---: | :---: | :---: | :---: | :---: | :---: |
| Xem danh sách & chi tiết Bảng giá (`/api/price-lists`) | Có | Có | Có | Có | Có | Có |
| Tạo / Sửa / Xóa nháp / Gửi duyệt / Tạo phiên bản Bảng giá | **Có** | Không (403) | Không (403) | Không (403) | Không (403) | **Có** |
| Phê duyệt / Từ chối / Yêu cầu sửa Bảng giá | Theo `AssigneeUserId` (`APR-01`) | Theo `AssigneeUserId` | Theo `AssigneeUserId` | Theo `AssigneeUserId` | Theo `AssigneeUserId` | Theo `AssigneeUserId` |
| Xem danh sách & chi tiết Sản lượng (`/api/actual-volumes`) | Có | Có | Có | Có | Có | Có |
| Tạo / Sửa / Xóa nháp Sản lượng (`Draft`) | Không (403) | **Có** | Không (403) | Không (403) | Không (403) | **Có** |
| Đối soát (`reconcile`) & Mở lại nháp (`reopen-draft`) | Không (403) | **Có** | **Có** | Không (403) | Không (403) | **Có** |
| Khóa kỳ Sản lượng (`lock`) | Không (403) | **Có** | Không (403) | Không (403) | **Có** | **Có** |
| Mở khóa kỳ đặc biệt (`unlock` — bắt buộc lý do ≥ 10 ký tự) | Không (403) | Không (403) | Không (403) | Không (403) | **Có** | **Có** |
| Xem tổng quan Khách hàng 360° (`/api/customers/{id}/overview`) | Có | Có | Có | Có | Có | Có |
| Chạy thủ công Vòng đời & Cảnh báo hết hạn (`POST /api/admin/jobs/document-lifecycle/run`) | Không (403) | Không (403) | Không (403) | Không (403) | Không (403) | **Có** |

---

## 5. Hợp đồng RESTful API Chi tiết

### 5.1. Nhóm API Bảng giá (`/api/price-lists`)
- `GET /api/price-lists?search=&customerId=&contractId=&scopeType=&serviceCategory=&status=&page=1&pageSize=10&sortBy=createdAt&sortDir=desc`
  - Trả về `PagedResult<PriceListSummaryResponse>` gồm: `id`, `priceListCode`, `name`, `scopeType`, `customerId`, `customerCode`, `customerName`, `contractId`, `contractCode`, `serviceCategory`, `versionNumber`, `validFrom`, `validTo`, `currency`, `status`, `itemCount`, `isReferencedByBilling`, `createdBy`, `createdAt`, `currentStepOrder`, `totalSteps`, `currentStepName`, `currentAssigneeName`.
- `GET /api/price-lists/service-catalog`
  - Trả về danh mục 4 `serviceCategories`, 5 `unitsOfMeasure` và danh sách dịch vụ mẫu chuẩn ABC Logistics.
- `GET /api/price-lists/{id}`
  - Trả về `PriceListDetailResponse` đầy đủ thông tin, danh sách `items`, danh sách `versions` (các phiên bản cùng `rootPriceListId` sắp theo `versionNumber DESC`), `rowVersion`, và các cờ thao tác ngữ cảnh (`canEdit`, `canDelete`, `canSubmit`, `canCreateNewVersion`).
- `POST /api/price-lists` (`Sales`, `Admin`) → `201 Created`:
  - Request body: `{ name, scopeType, customerId, contractId?, serviceCategory, validFrom, validTo, notes?, items: [{ serviceCode, serviceName, unitOfMeasure, unitPrice, vatRate, description? }] }`.
- `PUT /api/price-lists/{id}` (`Sales`, `Admin`) → `200 OK`:
  - Request body tương tự `POST` (không đổi `scopeType`/`customerId`/`contractId` khi đã ở phiên bản `v2+`) kèm `expectedRowVersion`. Khi bản ghi đang `Rejected`, tự chuyển về `Draft`.
- `DELETE /api/price-lists/{id}` (`Sales`, `Admin`) → `204 No Content`: chỉ xóa khi `Status == Draft`, chưa có `WorkflowInstance` và `isReferencedByBilling == false`.
- `POST /api/price-lists/{id}/submit` (`Sales`, `Admin`) → `201 Created` (hoặc `200 OK` khi idempotent replay): hỗ trợ header `Idempotency-Key` và body `{ note?, stepAssignees?: [{ stepOrder, assigneeUserId }] }`.
- `POST /api/price-lists/{id}/new-version` (`Sales`, `Admin`) → `201 Created`:
  - Body tùy chọn `{ name?, validFrom?, validTo?, notes? }` → tạo phiên bản `v+1` ở trạng thái `Draft` với `isReferencedByBilling = false`.

### 5.2. Nhóm API Sản lượng Thực tế (`/api/actual-volumes`)
- `GET /api/actual-volumes?search=&customerId=&contractId=&billingPeriod=&status=&page=1&pageSize=10`
  - Trả về `PagedResult<ActualVolumeSummaryResponse>`: `id`, `volumeCode`, `customerId`, `customerCode`, `customerName`, `contractId`, `contractCode`, `billingPeriod`, `periodFrom`, `periodTo`, `status`, `itemCount`, `totalQuantitySummary`, `unlockCount`, `createdBy`, `createdAt`.
- `GET /api/actual-volumes/contracts/{contractId}/suggested-services?asOfDate=YYYY-MM-DD`
  - Trả về danh sách dịch vụ gợi ý từ các Bảng giá `Effective` áp dụng cho hợp đồng (ưu tiên `Contract > Customer` theo từng `(serviceCategory, serviceCode)`), fallback danh mục chuẩn nếu chưa có bảng giá hiệu lực.
- `GET /api/actual-volumes/{id}` → `ActualVolumeDetailResponse` kèm `items`, thông tin đối soát/khóa/mở khóa, `rowVersion` và cờ quyền (`canEdit`, `canDelete`, `canReconcile`, `canReopenDraft`, `canLock`, `canUnlock`).
- `POST /api/actual-volumes` (`Operations`, `Admin`) → `201 Created`:
  - Body: `{ contractId, billingPeriod, periodFrom, periodTo, notes?, items: [{ serviceCode, serviceName, serviceCategory, unitOfMeasure, quantity, operationDate?, referenceNo?, notes?, priceListItemId? }] }`.
- `PUT /api/actual-volumes/{id}` (`Operations`, `Admin`) → `200 OK`: chỉ khi `Status == Draft`, kiểm tra `expectedRowVersion`.
- `DELETE /api/actual-volumes/{id}` (`Operations`, `Admin`) → `204 No Content`: chỉ khi `Status == Draft`.
- `POST /api/actual-volumes/{id}/reconcile` (`Operations`, `Accounting`, `Admin`) → `200 OK`: body `{ note?, expectedRowVersion? }`.
- `POST /api/actual-volumes/{id}/reopen-draft` (`Operations`, `Accounting`, `Admin`) → `200 OK`: body `{ reason, expectedRowVersion? }` (`reason >= 5` ký tự).
- `POST /api/actual-volumes/{id}/lock` (`Operations`, `Management`, `Admin`) → `200 OK`: body `{ note?, expectedRowVersion? }`.
- `POST /api/actual-volumes/{id}/unlock` (`Management`, `Admin`) → `200 OK`: body `{ reason, expectedRowVersion? }` (`reason >= 10` ký tự).

### 5.3. Nhóm API Khách hàng 360°, Hộp duyệt & Tác vụ Vòng đời
- `GET /api/customers/{id}/overview` (6 vai trò) → `200 OK`:
  - Trả về `CustomerOverviewResponse`: `customer` (`CustomerResponse`) + `metrics`: `{ totalContracts, activeContracts, expiringSoonContracts, totalActiveContractValue, totalPriceLists, effectivePriceLists, totalActualVolumeRecords, lockedVolumeRecords }`.
- `GET /api/approvals/pending`: mở rộng trường tùy chọn `valueSummaryLabel` (ví dụ `"4 hạng mục giá"` cho `PRICE_LIST`, giữ nguyên `contractValue` cho `CONTRACT`).
- `POST /api/admin/jobs/document-lifecycle/run` (`Admin`) → `200 OK`:
  - Query tùy chọn `?asOfDate=YYYY-MM-DD`; trả về `DocumentLifecycleRunResult` gồm: `evaluatedDate`, `lockAcquired`, `activatedContractCodes`, `expiredContractCodes`, `activatedPriceListCodes`, `supersededPriceListCodes`, `expiredPriceListCodes`, `expiringContractAlertCount`, `expiringPriceListAlertCount`, `executedAtUtc`.
  - Giữ nguyên tương thích ngược `POST /api/admin/jobs/contract-lifecycle/run` trả `ContractLifecycleRunResult`.

---

## 6. Danh mục Mã lỗi Chuẩn hóa RFC 7807 (Bổ sung Sprint 05)

| HTTP | `errorCode` | Ngữ cảnh phát sinh |
| :---: | :--- | :--- |
| `404` | `PRICE_LIST_NOT_FOUND` | Không tìm thấy bảng giá theo `id` |
| `404` | `ACTUAL_VOLUME_NOT_FOUND` | Không tìm thấy bản ghi sản lượng theo `id` |
| `409` | `PRICE_LIST_OVERLAP_CONFLICT` | Chồng lấn khoảng thời gian hiệu lực với bảng giá khác cùng phạm vi & nhóm dịch vụ (`PRC-03` / SQLSTATE `23P01`) |
| `409` | `PRICE_LIST_OPEN_VERSION_EXISTS` | Chuỗi bảng giá đã có một phiên bản mới đang mở, không thể tạo thêm nhánh song song |
| `409` | `PRICE_LIST_DUPLICATE_SERVICE_CODE` | Trùng mã dịch vụ (`serviceCode`) trong cùng một bảng giá |
| `409` | `ACTUAL_VOLUME_PERIOD_EXISTS` | Đã tồn tại bản ghi sản lượng cho cùng hợp đồng và kỳ `YYYY-MM` |
| `422` | `PRICE_LIST_SCOPE_INVALID` | Sai phạm vi áp dụng `Contract`/`Customer`, hợp đồng không thuộc khách hàng hoặc chưa `Approved`/`Active` (`PRC-01`) |
| `422` | `PRICE_LIST_EDIT_FORBIDDEN` | Bảng giá không ở trạng thái cho phép chỉnh sửa (`Draft`/`RevisionRequested`/`Rejected`) |
| `422` | `PRICE_LIST_BILLING_LOCKED` | Bảng giá đã dùng lập bảng thanh toán, không được sửa/xóa trực tiếp — phải tạo phiên bản mới (`PRC-05`) |
| `422` | `PRICE_LIST_DELETE_FORBIDDEN` | Không thể xóa bảng giá đã trình duyệt hoặc khác trạng thái `Draft` |
| `422` | `PRICE_LIST_SUBMIT_FORBIDDEN` | Bảng giá không đủ điều kiện gửi duyệt (sai trạng thái, thiếu hạng mục dịch vụ hoặc khách hàng/hợp đồng không hợp lệ) |
| `422` | `PRICE_LIST_VERSION_FORBIDDEN` | Chỉ tạo phiên bản mới từ bảng giá đã duyệt/hiệu lực/hết hạn/thay thế |
| `422` | `CONTRACT_NOT_ACTIVE_FOR_VOLUME` | Hợp đồng chưa ở trạng thái `Active` khi tạo bản ghi sản lượng mới (`PB-18`) |
| `422` | `VOLUME_PERIOD_LOCKED` | Kỳ sản lượng đã khóa, không được chỉnh sửa/xóa trực tiếp (`PAY-02`) |
| `422` | `VOLUME_STATUS_TRANSITION_INVALID` | Chuyển trạng thái sản lượng không hợp lệ hoặc khoảng ngày nằm ngoài giao tháng/hợp đồng |
| `422` | `VOLUME_UNLOCK_REASON_REQUIRED` | Thiếu lý do mở khóa kỳ sản lượng (bắt buộc tối thiểu 10 ký tự) |
| `422` | `VOLUME_ALREADY_BILLED` | Bản ghi sản lượng đã lập bảng thanh toán, không thể mở khóa |

---

## 7. Danh mục Sự kiện Outbox & Hành động Audit Log Mới

### 7.1. Sự kiện Outbox mới (`OutboxEventTypes`)
| `event_type` | `aggregate_type` | Handler tiếp nhận | Người nhận thông báo | Mức độ (`Severity`) |
| :--- | :--- | :--- | :--- | :---: |
| `actual_volume.unlocked` | `ActualVolumeRecord` | `NotificationOutboxEventHandler` | Người tạo bản ghi sản lượng (`Operations`) | `Warning` |
| `price_list.activated` | `PriceList` | `DocumentLifecycleNotificationOutboxEventHandler` | Người tạo/gửi bảng giá (`Sales`) | `Success` |
| `price_list.expired` | `PriceList` | `DocumentLifecycleNotificationOutboxEventHandler` | Người tạo/gửi bảng giá (`Sales`) | `Warning` |
| `contract.expiring_soon` | `Contract` | `DocumentLifecycleNotificationOutboxEventHandler` | Người tạo/gửi HĐ (`Sales`) + `Management` Active | `Info` (30d) / `Warning` (15d) / `Danger` (7d) |
| `price_list.expiring_soon` | `PriceList` | `DocumentLifecycleNotificationOutboxEventHandler` | Người tạo/gửi bảng giá (`Sales`) + `Management` Active | `Info` (30d) / `Warning` (15d) / `Danger` (7d) |

### 7.2. Hành động & Đối tượng Audit Log mới (`AuditActionConstants`)
- **EntityTypes**: `PriceList`, `ActualVolume`
- **Actions**: `CREATE_VERSION`, `SUPERSEDE`, `RECONCILE`, `REOPEN_DRAFT`, `LOCK_PERIOD`, `UNLOCK_PERIOD`
