const { test } = require('node:test');
const assert = require('node:assert/strict');
const { readFileSync } = require('node:fs');
const path = require('node:path');
const ts = require('typescript');

function loadTsModule(relativePath) {
  const source = readFileSync(path.join(__dirname, relativePath), 'utf8');
  const compiled = ts.transpileModule(source, {
    compilerOptions: { module: ts.ModuleKind.CommonJS, target: ts.ScriptTarget.ES2020 },
  }).outputText;
  const mod = { exports: {} };
  new Function('require', 'exports', compiled)(require, mod.exports);
  return mod.exports;
}

const contractTypes = loadTsModule('../src/types/contract.ts');
const authTypes = loadTsModule('../src/types/auth.ts');
const auditTypes = loadTsModule('../src/types/auditLog.ts');

test('isContractEditableStatus enforces editable statuses strictly', () => {
  assert.equal(contractTypes.isContractEditableStatus('Draft'), true);
  assert.equal(contractTypes.isContractEditableStatus('RevisionRequested'), true);
  for (const locked of [
    'Submitted',
    'UnderReview',
    'Approved',
    'Active',
    'Rejected',
    'Expired',
    'Cancelled',
    '',
    null,
    undefined,
  ]) {
    assert.equal(contractTypes.isContractEditableStatus(locked), false, String(locked));
  }
});

test('role metadata covers all 6 department roles and generates initials cleanly', () => {
  assert.equal(authTypes.ROLE_LIST.length, 6);
  assert.equal(authTypes.getRoleMetadata('Sales').departmentCode, 'KD');
  assert.equal(authTypes.getRoleMetadata('Operations').departmentCode, 'KT');
  assert.equal(authTypes.getRoleMetadata('Accounting').departmentCode, 'KE');
  assert.equal(authTypes.getRoleMetadata('Legal').departmentCode, 'PC');
  assert.equal(authTypes.getRoleMetadata('Management').departmentCode, 'BGD');
  assert.equal(authTypes.getRoleMetadata('Admin').departmentCode, 'QT');

  assert.equal(authTypes.getInitials('Nguyễn Văn An'), 'NA');
  assert.equal(authTypes.getInitials('Admin'), 'AD');
  assert.equal(authTypes.getInitials(''), 'ND');
});

test('audit log Vietnamese labels map entity types and actions cleanly', () => {
  assert.equal(auditTypes.getAuditEntityLabel('Contract'), 'Hợp đồng');
  assert.equal(auditTypes.getAuditEntityLabel('Customer'), 'Khách hàng');
  assert.equal(auditTypes.getAuditEntityLabel('User'), 'Người dùng');
  assert.equal(auditTypes.getAuditActionLabel('CREATE'), 'Tạo mới');
  assert.equal(auditTypes.getAuditActionLabel('DELETE_ATTACHMENT'), 'Xóa tệp đính kèm');
});
