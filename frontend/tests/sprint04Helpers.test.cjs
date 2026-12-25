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

const utils = loadTsModule('../src/lib/utils.ts', {
  clsx: (...args) => args.filter(Boolean).join(' '),
  'tailwind-merge': { twMerge: (s) => s },
});
const authTypes = loadTsModule('../src/types/auth.ts');
const workflowTypes = loadTsModule('../src/types/workflow.ts');
const notificationTypes = loadTsModule('../src/types/notification.ts');
const outboxTypes = loadTsModule('../src/types/outbox.ts');
const auditTypes = loadTsModule('../src/types/auditLog.ts');

test('formatDateVN parses date-only strings without timezone drift and formats UTC timestamps in VN timezone', () => {
  assert.equal(utils.formatDateVN('2026-04-01'), '01/04/2026');
  assert.equal(utils.formatDateVN('2026-12-31'), '31/12/2026');
  // 2026-04-01T18:30:00Z = 01:30 ngày 02/04/2026 giờ Việt Nam (UTC+7)
  assert.equal(utils.formatDateVN('2026-04-01T18:30:00Z'), '02/04/2026');
  assert.equal(utils.formatDateVN(null), '—');
});

test('daysUntilVietnamDate computes day delta accurately across UTC+7 midnight boundary', () => {
  // 2026-04-10T18:00:00Z -> ngày 11/04/2026 tại Việt Nam
  const nowUtc = new Date('2026-04-10T18:00:00Z');
  assert.equal(utils.getVietnamTodayDateOnly(nowUtc), '2026-04-11');
  assert.equal(utils.daysUntilVietnamDate('2026-04-11', nowUtc), 0);
  assert.equal(utils.daysUntilVietnamDate('2026-04-21', nowUtc), 10);
  assert.equal(utils.daysUntilVietnamDate('2026-04-10', nowUtc), -1);
});

test('stripEmployeeCodePrefix removes employee code prefix cleanly', () => {
  assert.equal(utils.stripEmployeeCodePrefix('NV-KD-001 | Nguyễn Văn An'), 'Nguyễn Văn An');
  assert.equal(utils.stripEmployeeCodePrefix('SYSTEM | Tác vụ tự động'), 'Tác vụ tự động');
  assert.equal(utils.stripEmployeeCodePrefix('Trần Thị Bình'), 'Trần Thị Bình');
  assert.equal(utils.stripEmployeeCodePrefix(null), '');
});

test('resolveDocumentActionUrl maps all supported document types to target routes', () => {
  const id = '11111111-1111-1111-1111-111111111111';
  assert.equal(workflowTypes.resolveDocumentActionUrl('CONTRACT', id), `/contracts/${id}`);
  assert.equal(workflowTypes.resolveDocumentActionUrl('ADDENDUM', id), `/addendums/${id}`);
  assert.equal(workflowTypes.resolveDocumentActionUrl('PRICE_LIST', id), `/price-lists/${id}`);
  assert.equal(
    workflowTypes.resolveDocumentActionUrl('PAYMENT_STATEMENT', id),
    `/payment-statements/${id}`
  );
  assert.equal(workflowTypes.resolveDocumentActionUrl('CONTRACT', null), '/contracts');
});

test('getRoleMetadata recognizes System actor role distinctly from Sales', () => {
  const sys = authTypes.getRoleMetadata('System');
  assert.equal(sys.role, 'System');
  assert.equal(sys.label, 'Hệ thống tự động');
  assert.equal(sys.departmentCode, 'HT');

  const sysLower = authTypes.getRoleMetadata('system');
  assert.equal(sysLower.label, 'Hệ thống tự động');
});

test('notification helpers cap unread badge at 99+ and format relative VN time', () => {
  assert.equal(notificationTypes.formatUnreadBadgeCount(0), '');
  assert.equal(notificationTypes.formatUnreadBadgeCount(-2), '');
  assert.equal(notificationTypes.formatUnreadBadgeCount(5), '5');
  assert.equal(notificationTypes.formatUnreadBadgeCount(99), '99');
  assert.equal(notificationTypes.formatUnreadBadgeCount(120), '99+');

  const now = new Date('2026-04-20T10:00:00Z');
  assert.equal(
    notificationTypes.formatRelativeTimeVN('2026-04-20T09:59:30Z', now),
    'Vừa xong'
  );
  assert.equal(
    notificationTypes.formatRelativeTimeVN('2026-04-20T09:45:00Z', now),
    '15 phút trước'
  );
  assert.equal(
    notificationTypes.formatRelativeTimeVN('2026-04-20T07:00:00Z', now),
    '3 giờ trước'
  );
  assert.equal(
    notificationTypes.formatRelativeTimeVN('2026-04-18T10:00:00Z', now),
    '2 ngày trước'
  );
});

test('outbox helpers map all statuses and event types to 100% Vietnamese labels', () => {
  assert.equal(outboxTypes.getOutboxStatusLabel('Pending'), 'Đang chờ xử lý');
  assert.equal(outboxTypes.getOutboxStatusLabel('Processing'), 'Đang gửi');
  assert.equal(outboxTypes.getOutboxStatusLabel('Processed'), 'Đã hoàn tất');
  assert.equal(outboxTypes.getOutboxStatusLabel('Failed'), 'Gửi thất bại');

  assert.equal(
    outboxTypes.getOutboxEventTypeLabel('workflow.submitted'),
    'Gửi duyệt hồ sơ'
  );
  assert.equal(
    outboxTypes.getOutboxEventTypeLabel('contract.activated'),
    'Hợp đồng tự động có hiệu lực'
  );
  assert.equal(
    outboxTypes.getOutboxEventTypeLabel('contract.expired'),
    'Hợp đồng tự động hết hiệu lực'
  );

  assert.equal(outboxTypes.canRetryOutboxEvent('Failed'), true);
  assert.equal(outboxTypes.canRetryOutboxEvent('Pending'), true);
  assert.equal(outboxTypes.canRetryOutboxEvent('Processed'), false);
  assert.equal(outboxTypes.canRetryOutboxEvent('Processing'), false);
});

test('audit lifecycle/outbox labels and parseAuditDiffRows translate fields and values into Vietnamese', () => {
  assert.equal(auditTypes.getAuditEntityLabel('OutboxEvent'), 'Hàng đợi sự kiện');
  assert.equal(auditTypes.getAuditEntityLabel('Notification'), 'Thông báo');
  assert.equal(auditTypes.getAuditActionLabel('DELETE'), 'Xóa bản nháp');
  assert.equal(auditTypes.getAuditActionLabel('AUTO_ACTIVATE'), 'Tự động kích hoạt');
  assert.equal(auditTypes.getAuditActionLabel('AUTO_EXPIRE'), 'Tự động hết hạn');
  assert.equal(auditTypes.getAuditActionLabel('RETRY_OUTBOX'), 'Thử gửi lại sự kiện');

  const rows = auditTypes.parseAuditDiffRows(
    JSON.stringify({ status: 'Draft', contractValue: 50000000 }),
    JSON.stringify({ status: 'Active', contractValue: 75000000, decision: 'Approve' }),
    'Contract'
  );

  const byKey = Object.fromEntries(rows.map((r) => [r.fieldKey, r]));
  assert.equal(byKey.status.fieldLabel, 'Trạng thái');
  assert.equal(byKey.status.oldValue, 'Bản nháp');
  assert.equal(byKey.status.newValue, 'Đang hiệu lực');
  assert.equal(byKey.status.changed, true);

  assert.equal(byKey.contractValue.fieldLabel, 'Giá trị hợp đồng');
  assert.match(byKey.contractValue.newValue, /75\.000\.000\s₫/);

  assert.equal(byKey.decision.fieldLabel, 'Quyết định phê duyệt');
  assert.equal(byKey.decision.oldValue, '—');
  assert.equal(byKey.decision.newValue, 'Phê duyệt');
});
