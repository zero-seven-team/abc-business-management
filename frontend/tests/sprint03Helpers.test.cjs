const { test } = require('node:test');
const assert = require('node:assert/strict');
const { readFileSync } = require('node:fs');
const path = require('node:path');
const ts = require('typescript');

function loadTsModule(relativePath) {
  const source = readFileSync(path.join(__dirname, relativePath), 'utf8');
  const compiled = ts.transpileModule(source, {
    compilerOptions: {
      module: ts.ModuleKind.CommonJS,
      target: ts.ScriptTarget.ES2020,
    },
  }).outputText;
  const mod = { exports: {} };
  new Function('require', 'exports', compiled)(require, mod.exports);
  return mod.exports;
}

const workflowTypes = loadTsModule('../src/types/workflow.ts');
const auditTypes = loadTsModule('../src/types/auditLog.ts');

test('normalizeWorkflowSteps renumbers step orders consecutively from 1 to N', () => {
  const normalized = workflowTypes.normalizeWorkflowSteps([
    { stepOrder: 3, stepName: 'Bước A', requiredRole: 'Accounting', allowReassign: true },
    { stepOrder: 7, stepName: 'Bước B', requiredRole: 'Legal', allowReassign: false },
    { stepOrder: 1, stepName: 'Bước C', requiredRole: 'Management', allowReassign: true },
  ]);

  assert.deepEqual(
    normalized.map((s) => s.stepOrder),
    [1, 2, 3]
  );
  assert.equal(normalized[1].stepName, 'Bước B');
});

test('validateWorkflowSteps rejects empty steps, gaps, or blank step names', () => {
  assert.ok(workflowTypes.validateWorkflowSteps([]));
  assert.ok(
    workflowTypes.validateWorkflowSteps([
      { stepOrder: 1, stepName: 'Rà soát pháp chế', requiredRole: 'Legal', allowReassign: true },
      { stepOrder: 3, stepName: 'Ban Giám đốc', requiredRole: 'Management', allowReassign: true },
    ])
  );
  assert.ok(
    workflowTypes.validateWorkflowSteps([
      { stepOrder: 1, stepName: '   ', requiredRole: 'Legal', allowReassign: true },
    ])
  );
  assert.equal(
    workflowTypes.validateWorkflowSteps([
      { stepOrder: 1, stepName: 'Rà soát pháp chế', requiredRole: 'Legal', allowReassign: true },
      { stepOrder: 2, stepName: 'Phê duyệt Ban Giám đốc', requiredRole: 'Management', allowReassign: true },
    ]),
    null
  );
});

test('validateDecisionComment enforces mandatory reason >= 5 chars on Reject and RequestRevision', () => {
  assert.equal(workflowTypes.validateDecisionComment('Approve', ''), null);
  assert.equal(workflowTypes.validateDecisionComment('Approve', 'Đồng ý'), null);

  assert.ok(workflowTypes.validateDecisionComment('Reject', ''));
  assert.ok(workflowTypes.validateDecisionComment('Reject', '   '));
  assert.ok(workflowTypes.validateDecisionComment('Reject', 'Sai'));
  assert.equal(
    workflowTypes.validateDecisionComment('Reject', 'Điều khoản phạt vi phạm quá cao.'),
    null
  );

  assert.ok(workflowTypes.validateDecisionComment('RequestRevision', null));
  assert.ok(workflowTypes.validateDecisionComment('RequestRevision', '1234'));
  assert.equal(
    workflowTypes.validateDecisionComment('RequestRevision', 'Bổ sung phụ lục bảng giá.'),
    null
  );
});

test('workflow and Sprint 03 audit labels return Vietnamese business labels', () => {
  assert.equal(workflowTypes.getDocumentTypeLabel('CONTRACT'), 'Hợp đồng dịch vụ');
  assert.equal(workflowTypes.getWorkflowInstanceStatusLabel('InProgress'), 'Đang xử lý');
  assert.equal(workflowTypes.getWorkflowStepStatusLabel('InProgress'), 'Đang chờ xử lý');
  assert.equal(workflowTypes.getWorkflowStepStatusLabel('Skipped'), 'Đã bỏ qua');

  assert.equal(auditTypes.getAuditEntityLabel('DocumentType'), 'Loại hồ sơ');
  assert.equal(auditTypes.getAuditEntityLabel('WorkflowDefinition'), 'Quy trình duyệt');
  assert.equal(auditTypes.getAuditActionLabel('SUBMIT'), 'Gửi duyệt');
  assert.equal(auditTypes.getAuditActionLabel('APPROVE_STEP'), 'Duyệt bước');
  assert.equal(auditTypes.getAuditActionLabel('APPROVE'), 'Phê duyệt');
  assert.equal(auditTypes.getAuditActionLabel('REJECT'), 'Từ chối');
  assert.equal(auditTypes.getAuditActionLabel('REQUEST_REVISION'), 'Yêu cầu chỉnh sửa');
  assert.equal(auditTypes.getAuditActionLabel('CLONE'), 'Nhân bản');
});
