# Báo cáo Kết quả Kiểm thử Hệ thống & Nghiệm thu End-to-End (Test Execution Report)
## Hạng mục: Sprint 05 — `PB-16`, `PB-17`, `PB-18`, `PB-19`, `PB-20`, `PB-28` (Bảng giá Dịch vụ & Phiên bản, Sản lượng Thực tế & Khóa kỳ, Khách hàng 360° & Cảnh báo Sắp hết hạn `30/15/7` ngày)

| Thuộc tính | Nội dung chi tiết |
| :--- | :--- |
| **Phạm vi Product Backlog** | `PB-16` (Bảng giá dịch vụ & chống chồng lấn `PRC-01..03` — 8 SP), `PB-17` (Trình duyệt Bảng giá, phiên bản `Superseded`, sửa/gửi lại `Rejected` `PRC-04..06` — 5 SP), `PB-18` (Ghi nhận & chỉnh sửa Sản lượng thực tế — 5 SP), `PB-19` (Đối soát, khóa kỳ & mở khóa đặc biệt `PAY-02` — 5 SP), `PB-20` (Trang Khách hàng 360° — 3 SP), `PB-28` (Cảnh báo tự động sắp hết hạn `30/15/7` ngày qua Outbox — 3 SP) — **29 SP** |
| **Thuộc Sprint** | `Sprint 05` (Milestone `#5`) |
| **Mã công việc (Task)** | `TASK-89` — Kiểm thử End-to-End (E2E) toàn luồng Sprint 05 ở `1366×768` trên đủ 6 vai trò và lập Báo cáo Kiểm thử |
| **Liên kết GitHub Issues** | Issues `#149..#154` (`PB-16..20`, `PB-28`), `#162` (`TASK-81`), `#168` (`TASK-87`), `#169` (`TASK-88`), `#170` (`TASK-89`) |
| **Người thực hiện** | Đặng Hữu Phú (`PhuHuuDang`) — Đảm bảo Chất lượng & Kiểm thử (QA/QC) |
| **Tài liệu đối chiếu** | `docs/specs/sprint-05-spec.md`, `docs/design/sprint-05/UI-UX-Design-Spec-Sprint05.md`, `docs/testing/test-cases-sprint-05.md` |
| **Kết luận nghiệm thu QA** | **ĐẠT (PASSED — 330/330 Automated Tests CI Xanh & 62/62 Test Cases PASS, `0.00px` tràn ngang tại `1366×768`, `0` lỗi P0/P1/P2 tồn đọng)** |

---

## 1. Mục tiêu & Phạm vi Kiểm thử Sprint 05

Báo cáo tổng hợp toàn diện kết quả kiểm thử tự động đa tầng (Unit, API RFC 7807, PostgreSQL Schema `btree_gist`, Integration, Concurrency `Task.WhenAll` cho `PRC-03` & `PAY-02`, Idempotency chạy lặp `PB-28`) và kiểm thử End-to-End (E2E) trực tiếp trên trình duyệt tại độ phân giải laptop chuẩn **`1366×768` (Zoom 100%)** cho toàn bộ 6 hạng mục Sprint 05, đồng thời khẳng định **0 lỗi hồi quy** trên toàn bộ nền tảng Sprint 01–04 (`PB-01..PB-15`, `PB-27`):

1. **Kiểm thử Đơn vị & Quy tắc Miền (`UnitTests` & `frontend/tests`)**:
   - Xác minh toàn bộ hằng số, validator và DTO Sprint 05: `PriceListValidator` (`PRC-01`, `PRC-02`, trùng `serviceCode`, đơn giá `> 0`, VAT `0..100`), `ActualVolumeValidator` (định dạng `YYYY-MM`, số lượng `> 0`, khoảng ngày hợp lệ), `ServiceCatalogDefaults` (12 dịch vụ chuẩn phủ đủ 4 nhóm dịch vụ & 5 đơn vị đo), `DocumentLifecycleRunResult`, cùng 5 nhóm bài kiểm thử Frontend mới (`sprint05Helpers.test.cjs`: `formatQuantityVN`, `computeClampedPeriodBounds`, biến thể `PeriodLocked`, ngưỡng cảnh báo `30/15/7` ngày, định dạng tóm tắt vòng đời và nhãn tiếng Việt 100%).
2. **Kiểm thử Chuẩn hóa Mã lỗi RFC 7807 (`Api.Tests`)**:
   - Xác minh toàn bộ 17 mã lỗi RFC 7807 mới của Sprint 05: `404` (`PRICE_LIST_NOT_FOUND`, `ACTUAL_VOLUME_NOT_FOUND`), `409` (`PRICE_LIST_OVERLAP_CONFLICT`, `PRICE_LIST_OPEN_VERSION_EXISTS`, `PRICE_LIST_DUPLICATE_SERVICE_CODE`, `ACTUAL_VOLUME_PERIOD_EXISTS`), và `422` (`PRICE_LIST_SCOPE_INVALID`, `PRICE_LIST_EDIT_FORBIDDEN`, `PRICE_LIST_BILLING_LOCKED`, `PRICE_LIST_DELETE_FORBIDDEN`, `PRICE_LIST_SUBMIT_FORBIDDEN`, `PRICE_LIST_VERSION_FORBIDDEN`, `CONTRACT_NOT_ACTIVE_FOR_VOLUME`, `VOLUME_PERIOD_LOCKED`, `VOLUME_STATUS_TRANSITION_INVALID`, `VOLUME_UNLOCK_REASON_REQUIRED`, `VOLUME_ALREADY_BILLED`).
3. **Kiểm thử Lược đồ PostgreSQL, `btree_gist` & Dịch vụ Lõi (`Infrastructure.Tests`)**:
   - Xác minh migration `AddSprint05PriceListsAndActualVolumes` triển khai đầy đủ 4 bảng mới (`price_lists`, `price_list_items`, `actual_volume_records`, `actual_volume_items`), seed đủ 4 `WorkflowDefinition` mặc định (`CONTRACT`, `PRICE_LIST`, `PAYMENT_STATEMENT`, `ADDENDUM`), ràng buộc `ck_price_lists_currency` (`VND`), `ux_price_lists_root_version`, và chứng minh ràng buộc loại trừ `ex_price_lists_no_overlapping_effective` (`btree_gist`) chặn trực tiếp ở tầng PostgreSQL (`SQLSTATE 23P01`) cho cả phạm vi `Customer` và `Contract`.
   - Xác minh hàm phân ngưỡng `DocumentLifecycleService.ResolveExpiryBucket` (`30/15/7` ngày và ngưỡng tùy chỉnh), khóa `BuildExpiryAlertIdempotencyKey` (nhúng `endDate` hỗ trợ gia hạn phụ lục Sprint 06), và tính phân tách hoàn toàn (0 trùng lặp) của 3 lớp `IOutboxEventHandler` phủ đủ 12 loại sự kiện Outbox.
4. **Kiểm thử Tích hợp & Đồng thời `Task.WhenAll` (`IntegrationTests`)**:
   - Kiểm chứng toàn trình `PB-16/17` (`PRC-01..06`, chỉnh sửa bản `Rejected → Draft` và duyệt lại Vòng 2, kích hoạt `v2` tự động hạ `v1 → Superseded` và cắt gọn `v1.valid_to = v2.valid_from - 1`, chứng minh sớm `PRC-05` trả `422 PRICE_LIST_BILLING_LOCKED`, bài kiểm thử đồng thời `Task.WhenAll` hai bảng giá chồng lấn duyệt cùng lúc chỉ có đúng 1 bản `Effective`).
   - Kiểm chứng toàn trình `PB-18/19` (`PAY-02`, chốt sổ kỳ cuối khi hợp đồng vừa hết hạn, bài kiểm thử đồng thời `Task.WhenAll` giữa `PUT` và `Reconcile`, khóa kỳ chặn sửa/xóa, phân quyền mở khóa đặc biệt chỉ `Management`/`Admin` với lý do `>= 10` ký tự, reset cờ đối soát/khóa và phát thông báo Outbox tới Phòng Khai thác).
   - Kiểm chứng `PB-28` (`DocumentLifecycleService` chạy lặp 2 lần cùng ngày trả `200 OK`, `0` lỗi `23505`, `0` cảnh báo trùng; tiến mốc từ `15d` sang `7d` phát đúng cảnh báo mới; thông báo gửi tới `Sales` và toàn bộ `Management` đang hoạt động), `PB-20` (8 chỉ số KPI thật trên `GET /api/customers/{id}/overview`), và `GET /api/actual-volumes/contracts/{contractId}/suggested-services` (ưu tiên chặt `Contract > Customer > Catalog` theo `asOfDate`).
5. **Kiểm thử End-to-End (E2E) Trình duyệt `1366×768` (`TASK-89`)**:
   - Thực thi trực tiếp 4 luồng liên phòng ban khép kín (`an.nguyen`, `binh.tran`, `chi.le`, `dung.pham`, `huy.vo`, `admin`) trên hệ thống thực tế, đo trực tiếp độ tràn ngang của toàn bộ 13 tuyến màn hình, đo chiều cao Sidebar tài khoản `Admin`, kiểm tra `sessionStorage` draft và bảo mật không lưu mật khẩu, và tái kiểm chứng 100% sau khi áp dụng PR tinh chỉnh `#189`.

---

## 2. Môi trường Kiểm thử & Bộ Tài khoản Kiểm chứng

### 2.1. Thông số Môi trường

| Thành phần | Phiên bản / Cấu hình | Ghi chú |
| :--- | :--- | :--- |
| **Hệ điều hành** | Windows 11 64-bit (Local E2E) & Ubuntu Latest (GitHub Actions CI) | Pipeline `.github/workflows/ci.yml` chạy đồng bộ trên `postgres:17-alpine` |
| **Backend Runtime** | .NET SDK `10.0.x` (ASP.NET Core Web API, EF Core `10.0.14`, Npgsql) | Build Release: **`0 Warning(s), 0 Error(s)`** |
| **Cơ sở dữ liệu** | PostgreSQL `17-alpine` (CI) & PostgreSQL `18.6` (Local E2E sạch) | Áp dụng đầy đủ 5 Migrations (`InitialContractSchema` → `AddSprint05PriceListsAndActualVolumes`) |
| **Frontend Runtime** | Node.js `22.x`, React `18.3`, TypeScript `5.6`, Vite `6`, Tailwind CSS `v4` | Kiểm thử thực tế ở khung nhìn cố định **`1366×768`** (Zoom `100%`) |
| **Công cụ Kiểm thử** | `xUnit 2.9.3`, `WebApplicationFactory<Program>`, `node --test`, Trình duyệt Chromium E2E | Toàn bộ `tests/backend/*` và `frontend/tests/*` chạy tự động trên mọi PR |

### 2.2. Tài khoản tham gia Kiểm chứng E2E Đủ 6 Vai trò

| Vai trò (`Role`) | Tài khoản (`username`) | Mã NV | Họ tên | Vai trò trong chuỗi E2E Sprint 05 |
| :--- | :--- | :---: | :--- | :--- |
| `Sales` | `an.nguyen` | `NV-KD-001` | Nguyễn Văn An | Xem Khách hàng 360°, tạo HĐ `HD-2026-001`, tạo & trình duyệt Bảng giá `BG-2026-001` (2 vòng), tạo phiên bản `v2` (`BG-2026-002`), kiểm tra hủy modal KH |
| `Operations` | `binh.tran` | `NV-KT-001` | Trần Minh Bình | Tạo Sản lượng `SL-2026-001` từ dải gợi ý bảng giá hiệu lực, đối soát & khóa kỳ, xác minh không thấy nút Mở khóa, nhận thông báo mở khóa |
| `Accounting` | `chi.le` | `NV-KTO-001` | Lê Thị Chi | Kiểm tra `/approvals` hiển thị `2 hạng mục giá`, từ chối Vòng 1 (kiểm chứng thông báo `PRC-06`), phê duyệt Bước 1 Vòng 2 |
| `Legal` | `dung.pham` | `NV-PC-001` | Phạm Minh Dũng | Phê duyệt Bước 1 hợp đồng `HD-2026-001` |
| `Management` | `huy.vo` | `BGD-001` | Võ Hoàng Huy | Phê duyệt Bước 2 hợp đồng `HD-2026-001` & bảng giá `BG-2026-001`, mở khóa đặc biệt `SL-2026-001` (kiểm chặn lý do `< 10` ký tự) |
| `Admin` | `admin` | `QT-001` | Quản trị hệ thống | Đo chiều cao Sidebar (thu gọn/mở rộng), chạy *Kiểm tra vòng đời & cảnh báo hết hạn* 2 lần liên tiếp trên `/admin/outbox`, kiểm tra `/audit-logs`, kiểm tra `sessionStorage` modal `/admin/users` |

---

## 3. Tổng hợp Kết quả Kiểm thử Tự động (Automated Test Suites Summary)

So với **244 bài kiểm thử tự động** ở cuối Sprint 04, Sprint 05 bổ sung **86 bài kiểm thử mới** (`+81 Backend`, `+5 Frontend`), nâng tổng số lên **330 bài kiểm thử tự động** (vượt mục tiêu Definition of Done **≥ 315 tests**) với tỷ lệ **100% PASS** (`0 Failed, 0 Skipped, 0 Warning`):

| STT | Bộ kiểm thử (Test Suite) | Tệp kiểm thử mới bổ sung ở Sprint 05 | Số lượng Test | Thay đổi so với Sprint 04 | Kết quả CI (PG 17) | Trọng tâm kiểm chứng |
| :-: | :--- | :--- | :-: | :-: | :-: | :--- |
| 1 | `AbcBusinessManagement.UnitTests` | `Sprint05DomainAndValidatorTests.cs`, `Sprint05DtosAndCatalogUnitTests.cs` | **93** | `+21` | **93 / 93 Pass** | Validator Bảng giá & Sản lượng, 12 dịch vụ chuẩn, DTO `DocumentLifecycleRunResult`, `OutboxEventTypes` (12 sự kiện) |
| 2 | `AbcBusinessManagement.Api.Tests` | `Sprint05ErrorHandlingTests.cs` | **59** | `+17` | **59 / 59 Pass** | Ánh xạ RFC 7807 cho đầy đủ 17 mã lỗi Sprint 05 (`404`, `409`, `422`) |
| 3 | `AbcBusinessManagement.Infrastructure.Tests` | `Sprint05SchemaAndSeedTests.cs`, `Sprint05LifecycleHelperTests.cs` | **69** | `+32` | **69 / 69 Pass** | Lược đồ 4 bảng mới, 4 workflows seed, ràng buộc `btree_gist` (`23P01`), ngưỡng `30/15/7` ngày, khóa idempotency & 3 Outbox handlers phân tách |
| 4 | `AbcBusinessManagement.IntegrationTests` | `Sprint05PriceListsAndActualVolumesTests.cs`, `Sprint05LifecycleCustomer360AndSuggestedServicesTests.cs` | **86** | `+11` | **86 / 86 Pass** | Toàn trình `PB-16..20, 28`, 2 bài `Task.WhenAll` (`PRC-03`, `PAY-02`), test sớm `PRC-05`, chạy lặp `PB-28` 0 lỗi `23505`, Customer 360° 8 KPIs, `Contract > Customer > Catalog` |
| 5 | `frontend/tests/*.test.cjs` + Build | `sprint05Helpers.test.cjs` + `tsc -b && vite build` | **23** + Build | `+5` | **23 / 23 Pass** | `formatQuantityVN`, `computeClampedPeriodBounds`, badge `PeriodLocked`, ngưỡng cảnh báo `30/15/7`, tóm tắt vòng đời & nhãn tiếng Việt 100% |
| **Tổng** | **Toàn bộ Test Suites (Sprint 01 – 05)** | **5 Test Projects / Suites** | **330** | **`+86`** | **330 / 330 (100% Pass)** | **0 hồi quy, 0 cảnh báo biên dịch, CI xanh 100%** |

---

## 4. Kết quả Thực thi Chi tiết 62 Kịch bản Kiểm thử Sprint 05 (`TC-PB16-01` .. `TC-UI-06`)

| Phân hệ / Nhóm kịch bản | Phạm vi mã TC | Số lượng TC | Phương thức kiểm chứng | Kết quả |
| :--- | :--- | :---: | :--- | :---: |
| **Bảng giá dịch vụ & chống chồng lấn (`PB-16`, `PRC-01..03`)** | `TC-PB16-01` .. `TC-PB16-14` | **14** | Unit + Schema `btree_gist` (`23P01`) + Integration `Task.WhenAll` + E2E `/price-lists` | **14 / 14 PASS** |
| **Trình duyệt Bảng giá, phiên bản & khóa tính phí (`PB-17`, `PRC-04..06`)** | `TC-PB17-01` .. `TC-PB17-12` | **12** | Integration (`Rejected → Draft`, `v1 → Superseded` + cắt `valid_to`, test sớm `PRC-05`) + E2E | **12 / 12 PASS** |
| **Ghi nhận Sản lượng & Gợi ý dịch vụ (`PB-18`)** | `TC-PB18-01` .. `TC-PB18-10` | **10** | Unit + Integration (`Contract > Customer > Catalog`, `asOfDate`) + E2E `/actual-volumes/new` | **10 / 10 PASS** |
| **Đối soát, Khóa kỳ & Mở khóa đặc biệt (`PB-19`, `PAY-02`)** | `TC-PB19-01` .. `TC-PB19-10` | **10** | Integration (`Task.WhenAll`, `403` Ops/Acc, `reason >= 10`, reset cờ + Outbox) + E2E | **10 / 10 PASS** |
| **Khách hàng 360° (`PB-20`)** | `TC-PB20-01` .. `TC-PB20-05` | **5** | Integration (8 KPIs thật, 6 vai trò, `404`) + E2E `/customers/:id` (3 tab thật) | **5 / 5 PASS** |
| **Cảnh báo sắp hết hạn tự động `30/15/7` ngày (`PB-28`)** | `TC-PB28-01` .. `TC-PB28-05` | **5** | Unit + Integration (3 mốc `30/15/7`, chạy lặp 2 lần 0 `23505`, tiến mốc, `Sales` + `Management`) + E2E | **5 / 5 PASS** |
| **Giao diện `1366×768`, Sidebar Admin, Việt hóa & `sessionStorage`** | `TC-UI-01` .. `TC-UI-06` | **6** | E2E trình duyệt trực tiếp `1366×768` trên đủ 13 tuyến màn hình + tái kiểm chứng sau PR `#189` | **6 / 6 PASS** |
| **Tổng cộng Sprint 05** | **`TC-PB16-01` .. `TC-UI-06`** | **62** | **Tự động hóa kết hợp E2E trình duyệt thực tế** | **62 / 62 PASS (100%)** |

---

## 5. Kết quả Kiểm thử End-to-End (E2E) & Đo đạc Giao diện tại `1366×768`

### 5.1. Bảng Đo đạc Bố cục, Tràn ngang & Chiều cao Sidebar (Sau tái kiểm chứng PR `#189`)

| Tuyến màn hình (`Route`) | Tràn ngang trang (`px`) | Tràn ngang bảng (`table / container`) | Sidebar (`aside / nav / overflow dọc`) | Lỗi Console / HTTP `5xx` / Từ khóa kỹ thuật |
| :--- | :---: | :---: | :--- | :---: |
| `/` (`Admin` — Quản trị thu gọn) | `0.00px` | `0.00px` (`710.67 / 710.67`) | `768px` / `453px` (11 mục) / `0.00px` | `0` / `0` / `0` |
| `/customers` (sau PR `#189`) | `0.00px` | **`0.00px`** (`1076.67 / 1076.67`) | `768px` / `453px` (`Admin`) · `320px` (`Sales`) / `0.00px` | `0` / `0` / `0` |
| `/customers/:id` (cả 3 tab) | `0.00px` | `0.00px` (`1076.67 / 1076.67`) | `768px` / `453px` / `0.00px` | `0` / `0` / `0` |
| `/price-lists` | `0.00px` | `0.00px` (`1076.67 / 1076.67`) | `768px` / `320px` (`Sales`) / `0.00px` | `0` / `0` / `0` |
| `/price-lists/new` | `0.00px` | `N/A` (Biểu mẫu 2 cột, `0` `<input disabled>`) | `768px` / `320px` / `0.00px` | `0` / `0` / `0` |
| `/price-lists/:id` | `0.00px` | `0.00px` (2 bảng: `712.00 / 712.00`) | `768px` / `320px` / `0.00px` | `0` / `0` / `0` |
| `/actual-volumes` | `0.00px` | `0.00px` (`1076.67 / 1076.67`) | `768px` / `280px` (`Ops`) / `0.00px` | `0` / `0` / `0` |
| `/actual-volumes/new` | `0.00px` | `N/A` (Biểu mẫu + dải gợi ý bảng giá) | `768px` / `280px` / `0.00px` | `0` / `0` / `0` |
| `/actual-volumes/:id` | `0.00px` | `0.00px` (`712.00 / 712.00`) | `768px` / `280px` / `0.00px` | `0` / `0` / `0` |
| `/approvals` | `0.00px` | `0.00px` (`1076.67 / 1076.67`) | `768px` / `280px` / `0.00px` | `0` / `0` / `0` |
| `/audit-logs` | `0.00px` | `0.00px` (không tràn cuộn) | `768px` / `453px` / `0.00px` | `0` / `0` / `0` |
| `/admin/outbox` (`Admin` mở rộng) | `0.00px` | `0.00px` (`1061.33 / 1061.33`) | `768px` / `557px` (14 mục) / `0.00px` | `0` / `0` / `0` |
| `/admin/users` (`Admin` mở rộng) | `0.00px` | `0.00px` (`1076.67 / 1076.67`) | `768px` / `557px` (14 mục) / `0.00px` | `0` / `0` / `0` |

### 5.2. Tóm tắt Kết quả 4 Luồng E2E Nghiệp vụ Khép kín
1. **Luồng A (`KH-ABC-001` 360° & Hợp đồng Active sắp hết hạn)**: Mở `/customers/:id` xác minh 4 thẻ KPI, 3 tab không lặp tiêu đề `<h2>`. Bấm `+ Tạo hợp đồng` tự chọn sẵn khách hàng, lập `HD-2026-001` (`01/12/2026 – 05/01/2027`, `250.000.000 ₫`, tải tệp PDF), duyệt qua `dung.pham` & `huy.vo`, `admin` chạy vòng đời đưa hợp đồng lên `Đang hiệu lực` kèm phát cảnh báo sắp hết hạn (`1` hợp đồng).
2. **Luồng B (Bảng giá `BG-2026-001` 2 vòng & phiên bản `v2`)**: Tạo bảng giá `Theo hợp đồng` gắn `HD-2026-001` (`01/12/2026 – 04/01/2027`, 2 hạng mục `DV-CONT-20`/`DV-CONT-40`), `chi.le` thấy `2 hạng mục giá` trên `/approvals`, hộp thoại Từ chối hiển thị đúng hướng dẫn `PRC-06`; `an.nguyen` sửa bảng giá bị từ chối tự chuyển về `Bản nháp` và gửi duyệt Vòng 2 → `chi.le` & `huy.vo` phê duyệt chuyển thẳng **`Đang hiệu lực`** (badge xanh lá) + Timeline 2 vòng đầy đủ; tạo phiên bản `v2` (`BG-2026-002`) hiển thị đầy đủ trong bảng **Lịch sử các phiên bản**.
3. **Luồng C (Sản lượng `SL-2026-001`, gợi ý bảng giá, khóa/mở khóa & thông báo)**: `binh.tran` mở `/actual-volumes/new` chọn `HD-2026-001` → dải **Gợi ý từ bảng giá hiệu lực** hiển thị `+ DV-CONT-20 HĐ` và `+ DV-CONT-40 HĐ`; lưu sản lượng `40` & `12,5` hiển thị gọn không dư `,000`; chuyển `Đã đối soát` (xanh dương) → `Đã khóa kỳ` (xanh chàm Indigo, không dùng màu đỏ); `Operations` không thấy nút Mở khóa; `huy.vo` (`Management`) bị chặn khi lý do `< 10` ký tự và mở khóa thành công với lý do hợp lệ → `binh.tran` nhận thông báo mở khóa ngay trên chuông & `/notifications`.
4. **Luồng D (KPI Khách hàng 360° thật, chạy lặp `PB-28`, Nhật ký tiếng Việt & Bảo mật `sessionStorage`)**: `/customers/:id` khớp 100% số liệu thật giữa 4 thẻ KPI (`1` HĐ hiệu lực `250.000.000 ₫`, `1` bảng giá hiệu lực / tổng `2`, `0` kỳ đã khóa / tổng `1`) và 3 tab có nhãn sắp hết hạn; chạy *Kiểm tra vòng đời & cảnh báo hết hạn* lần 2 trả `200 OK` với `0` cảnh báo trùng lặp; `/audit-logs` Việt hóa 100% với liên kết bấm được; modal Khách hàng hiển thị hộp thoại xác nhận hủy khi có thay đổi chưa lưu; modal Người dùng khôi phục nháp sau `F5` nhưng **tuyệt đối không lưu mật khẩu** vào `sessionStorage`.

---

## 6. Theo dõi Khắc phục Các Lỗi Phát hiện trong Quá trình Kiểm thử Sprint 05

| STT | Mức độ | Phát hiện trong kiểm thử | Biện pháp khắc phục & PR xác minh | Trạng thái |
| :-: | :---: | :--- | :--- | :---: |
| 1 | **P1** *(phát hiện sớm ở `TASK-87`)* | EF Core vẫn theo dõi tập hợp `Items` trong `ChangeTracker` sau khi gọi `ExecuteDeleteAsync` tại `PriceListService.UpdateAsync` và `ActualVolumeService.UpdateAsync`, gây `DbUpdateConcurrencyException` (`409 CONCURRENCY_CONFLICT`) khi cập nhật bảng giá/sản lượng. | Tách toàn bộ thực thể con hiện hữu (`EntityState.Detached`) trước khi làm rỗng tập hợp và chạy `ExecuteDeleteAsync` (**PR `#181`**). Đã xác minh PASS ở cả bộ Integration Tests và E2E Luồng B/C. | **Đã khắc phục & Đóng** |
| 2 | **P2** *(phát hiện ở E2E `1366×768`)* | Bảng `/customers` tràn ngang nhẹ `16.67px` (`1093.27 / 1076.67px`) do cột thao tác còn giữ nút `Hợp đồng` thừa bên cạnh nút `Hồ sơ` (360°). | Bỏ nút `Hợp đồng` trùng lặp trong từng dòng bảng `/customers` (**PR `#189`**). Tái kiểm chứng trực tiếp tại `1366×768`: **`1076.67 / 1076.67px` (`0.00px` tràn ngang)**. | **Đã khắc phục & Tái kiểm chứng** |
| 3 | **P2** *(phát hiện ở E2E)* | Nút đóng `×` của hộp thoại *Tạo phiên bản bảng giá mới* trên `PriceListDetailPage.tsx` thiếu `aria-label="Đóng hộp thoại"`. | Bổ sung `aria-label="Đóng hộp thoại"` (**PR `#189`**) và xác minh truy cập bằng `getByRole('button', { name: 'Đóng hộp thoại' })`. | **Đã khắc phục & Tái kiểm chứng** |
| 4 | **P2** *(phát hiện ở E2E)* | Chuỗi thông báo mở khóa kỳ sản lượng xuất hiện dấu `..` nếu lý do người dùng nhập đã kết thúc bằng dấu chấm. | Chuẩn hóa `payload.Reason.Trim().TrimEnd('.')` trong `ActualVolumeNotificationOutboxEventHandler.cs` (**PR `#189`**). | **Đã khắc phục & Đóng** |

---

## 7. Kết luận Nghiệm thu Chất lượng Sprint 05

- Toàn bộ **330 / 330 bài kiểm thử tự động** (`307 Backend + 23 Frontend`, `0 Warning, 0 Error`) và **62 / 62 kịch bản kiểm thử Sprint 05** đạt **100% PASS**.
- Toàn bộ 4 luồng nghiệp vụ liên phòng ban trên 6 vai trò vận hành ổn định trên PostgreSQL thật; toàn bộ 13 tuyến màn hình đạt **`0.00px` tràn ngang** tại `1366×768`, chiều cao Sidebar `Admin` gọn nhẹ (`453px` thu gọn / `557px` mở rộng, `0.00px` cuộn dọc), `0` lỗi Console/HTTP `5xx`, `0` từ khóa kỹ thuật/AI lọt lên giao diện.
- **Đề xuất QA**: Đủ điều kiện nghiệm thu **100% Sprint 05 (`29 SP`)** và bàn giao sang Chặng 6 hoàn tất báo cáo tổng kết và đóng Milestone `#5`.
