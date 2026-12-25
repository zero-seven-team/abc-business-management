const { test } = require('node:test');
const assert = require('node:assert/strict');
const { readFileSync } = require('node:fs');
const path = require('node:path');
const ts = require('typescript');

function loadTsModule(relativePath, mocks = {}) {
  const source = readFileSync(path.join(__dirname, relativePath), 'utf8');
  const compiled = ts.transpileModule(source, {
    compilerOptions: {
      module: ts.ModuleKind.CommonJS,
      target: ts.ScriptTarget.ES2020,
    },
  }).outputText;

  const customRequire = (id) => {
    if (id in mocks) return mocks[id];
    return require(id);
  };

  const mod = { exports: {} };
  new Function('require', 'exports', compiled)(customRequire, mod.exports);
  return mod.exports;
}

const priceListTypes = loadTsModule('../src/types/priceList.ts');
const actualVolumeTypes = loadTsModule('../src/types/actualVolume.ts');
const outboxTypes = loadTsModule('../src/types/outbox.ts');
const customerTypes = loadTsModule('../src/types/customer.ts');
const auditTypes = loadTsModule('../src/types/auditLog.ts');

test('formatQuantityVN strips trailing decimals for whole numbers and keeps up to 3 decimals for fractions', () => {
  assert.equal(actualVolumeTypes.formatQuantityVN(40), '40');
  assert.equal(actualVolumeTypes.formatQuantityVN(1200), '1.200');
  assert.equal(actualVolumeTypes.formatQuantityVN(125.5), '125,5');
  assert.equal(actualVolumeTypes.formatQuantityVN(12.345), '12,345');
  assert.equal(actualVolumeTypes.formatQuantityVN(Number.NaN), '0');
});

test('computeClampedPeriodBounds intersects billing month with contract effective bounds accurately', () => {
  assert.deepEqual(
    actualVolumeTypes.computeClampedPeriodBounds(
      '2026-12',
      '2026-12-05',
      '2027-06-30'
    ),
    { periodFrom: '2026-12-05', periodTo: '2026-12-31' }
  );

  assert.deepEqual(
    actualVolumeTypes.computeClampedPeriodBounds(
      '2028-02',
      '2028-01-01',
      '2028-12-31'
    ),
    { periodFrom: '2028-02-01', periodTo: '2028-02-29' }
  );

  assert.equal(
    actualVolumeTypes.computeClampedPeriodBounds(
      '2026-11',
      '2026-12-01',
      '2027-12-31'
    ),
    null
  );

  assert.equal(actualVolumeTypes.computeClampedPeriodBounds('2026-13'), null);
});

test('price list and actual volume status helpers map to Vietnamese labels and semantic badge variants', () => {
  assert.equal(priceListTypes.getPriceListStatusLabel('Effective'), 'Đang hiệu lực');
  assert.equal(priceListTypes.getPriceListStatusLabel('Superseded'), 'Đã thay thế');
  assert.equal(priceListTypes.getPriceListStatusLabel('Expired'), 'Hết hiệu lực');
  assert.equal(priceListTypes.getPriceListBadgeVariant('Effective'), 'Effective');
  assert.equal(priceListTypes.getPriceListBadgeVariant('Superseded'), 'Superseded');

  assert.equal(actualVolumeTypes.getActualVolumeStatusLabel('Draft'), 'Đang nhập liệu');
  assert.equal(actualVolumeTypes.getActualVolumeStatusLabel('Reconciled'), 'Đã đối soát');
  assert.equal(actualVolumeTypes.getActualVolumeStatusLabel('Locked'), 'Đã khóa kỳ');
  assert.equal(actualVolumeTypes.getActualVolumeBadgeVariant('Reconciled'), 'Reconciled');
  // Không tái sử dụng màu đỏ của trạng thái tài khoản Locked cho kỳ sản lượng đã khóa
  assert.equal(actualVolumeTypes.getActualVolumeBadgeVariant('Locked'), 'PeriodLocked');
});

test('resolveExpiryAlertLevel and formatDocumentLifecycleSummary reflect PB-28 30/15/7 thresholds', () => {
  assert.equal(outboxTypes.resolveExpiryAlertLevel(-1), null);
  assert.equal(outboxTypes.resolveExpiryAlertLevel(31), null);

  const d0 = outboxTypes.resolveExpiryAlertLevel(0);
  assert.equal(d0.thresholdDays, 7);
  assert.equal(d0.severity, 'Danger');
  assert.equal(d0.label, 'Hết hạn hôm nay');

  const d7 = outboxTypes.resolveExpiryAlertLevel(7);
  assert.equal(d7.thresholdDays, 7);
  assert.equal(d7.severity, 'Danger');

  const d8 = outboxTypes.resolveExpiryAlertLevel(8);
  assert.equal(d8.thresholdDays, 15);
  assert.equal(d8.severity, 'Warning');

  const d15 = outboxTypes.resolveExpiryAlertLevel(15);
  assert.equal(d15.thresholdDays, 15);
  assert.equal(d15.severity, 'Warning');

  const d16 = outboxTypes.resolveExpiryAlertLevel(16);
  assert.equal(d16.thresholdDays, 30);
  assert.equal(d16.severity, 'Info');

  const d30 = outboxTypes.resolveExpiryAlertLevel(30);
  assert.equal(d30.thresholdDays, 30);
  assert.equal(d30.severity, 'Info');

  const summary = outboxTypes.formatDocumentLifecycleSummary({
    evaluatedDate: '2026-12-25',
    lockAcquired: true,
    activatedContractCount: 1,
    expiredContractCount: 2,
    activatedPriceListCount: 1,
    supersededPriceListCount: 1,
    expiredPriceListCount: 0,
    activatedContractCodes: ['HD-2026-010'],
    expiredContractCodes: ['HD-2026-001', 'HD-2026-002'],
    activatedPriceListCodes: ['BG-2026-002'],
    supersededPriceListCodes: ['BG-2026-001'],
    expiredPriceListCodes: [],
    expiringContractAlertCount: 3,
    expiringPriceListAlertCount: 2,
    executedAtUtc: '2026-12-25T10:00:00Z',
  });
  assert.match(summary, /Hợp đồng: kích hoạt 1, hết hiệu lực 2/);
  assert.match(summary, /Bảng giá: kích hoạt 1, thay thế 1, hết hiệu lực 0/);
  assert.match(summary, /Cảnh báo sắp hết hạn mới: 3 hợp đồng, 2 bảng giá/);
});

test('Sprint 05 outbox labels, customer draft keys and audit labels are 100% Vietnamese', () => {
  assert.equal(
    outboxTypes.getOutboxEventTypeLabel('actual_volume.unlocked'),
    'Mở khóa kỳ sản lượng thực tế'
  );
  assert.equal(
    outboxTypes.getOutboxEventTypeLabel('price_list.activated'),
    'Bảng giá tự động có hiệu lực'
  );
  assert.equal(
    outboxTypes.getOutboxEventTypeLabel('price_list.expired'),
    'Bảng giá tự động hết hiệu lực'
  );
  assert.equal(
    outboxTypes.getOutboxEventTypeLabel('contract.expiring_soon'),
    'Cảnh báo hợp đồng sắp hết hạn'
  );
  assert.equal(
    outboxTypes.getOutboxEventTypeLabel('price_list.expiring_soon'),
    'Cảnh báo bảng giá sắp hết hạn'
  );
  assert.equal(outboxTypes.getOutboxAggregateTypeLabel('PriceList'), 'Bảng giá dịch vụ');
  assert.equal(
    outboxTypes.getOutboxAggregateTypeLabel('ActualVolumeRecord'),
    'Sản lượng thực tế'
  );

  assert.equal(
    customerTypes.getCustomerFormDraftKey(null),
    'abc_customer_create_draft'
  );
  assert.equal(
    customerTypes.getCustomerFormDraftKey('cust-123'),
    'abc_customer_edit_draft_cust-123'
  );

  assert.equal(auditTypes.getAuditEntityLabel('PriceList'), 'Bảng giá dịch vụ');
  assert.equal(auditTypes.getAuditEntityLabel('ActualVolume'), 'Sản lượng thực tế');
  assert.equal(auditTypes.getAuditActionLabel('CREATE_VERSION'), 'Tạo phiên bản mới');
  assert.equal(auditTypes.getAuditActionLabel('SUPERSEDE'), 'Thay thế phiên bản');
  assert.equal(auditTypes.getAuditActionLabel('RECONCILE'), 'Xác nhận đối soát');
  assert.equal(auditTypes.getAuditActionLabel('REOPEN_DRAFT'), 'Mở lại bản nháp');
  assert.equal(auditTypes.getAuditActionLabel('LOCK_PERIOD'), 'Khóa kỳ sản lượng');
  assert.equal(auditTypes.getAuditActionLabel('UNLOCK_PERIOD'), 'Mở khóa kỳ đặc biệt');
});
