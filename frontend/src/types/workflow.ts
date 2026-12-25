import type { UserRole } from '@/types/auth';

export interface DocumentTypeItem {
  id: string;
  code: string;
  name: string;
  codePrefix: string;
  requiresApproval: boolean;
  requiresESign: boolean;
  isActive: boolean;
  description?: string | null;
  activeWorkflowDefinitionId?: string | null;
  activeWorkflowName?: string | null;
  createdAt: string;
  updatedAt?: string | null;
}

export interface CreateDocumentTypeRequest {
  code: string;
  name: string;
  codePrefix: string;
  requiresApproval: boolean;
  requiresESign: boolean;
  description?: string | null;
}

export interface UpdateDocumentTypeRequest {
  name: string;
  codePrefix: string;
  requiresApproval: boolean;
  requiresESign: boolean;
  isActive: boolean;
  description?: string | null;
}

export interface WorkflowAssigneeOption {
  id: string;
  employeeCode: string;
  fullName: string;
  role: UserRole;
  department: string;
  actorDisplay: string;
}

export interface WorkflowStepDefinition {
  id: string;
  stepOrder: number;
  stepName: string;
  requiredRole: UserRole;
  defaultAssigneeUserId?: string | null;
  defaultAssigneeEmployeeCode?: string | null;
  defaultAssigneeName?: string | null;
  allowReassign: boolean;
}

export interface WorkflowDefinition {
  id: string;
  documentTypeId: string;
  documentTypeCode: string;
  documentTypeName: string;
  name: string;
  version: number;
  isActive: boolean;
  description?: string | null;
  createdBy: string;
  createdAt: string;
  updatedAt?: string | null;
  steps: WorkflowStepDefinition[];
}

export interface WorkflowStepDefinitionInput {
  stepOrder: number;
  stepName: string;
  requiredRole: UserRole;
  defaultAssigneeUserId?: string | null;
  allowReassign: boolean;
}

export interface CreateWorkflowDefinitionRequest {
  documentTypeId: string;
  name: string;
  description?: string | null;
  activateImmediately: boolean;
  steps: WorkflowStepDefinitionInput[];
}

export interface UpdateWorkflowDefinitionRequest {
  name: string;
  description?: string | null;
  steps: WorkflowStepDefinitionInput[];
}

export type WorkflowInstanceStatus =
  | 'InProgress'
  | 'Approved'
  | 'Rejected'
  | 'RevisionRequested'
  | 'Cancelled';

export type WorkflowStepStatus =
  | 'Pending'
  | 'InProgress'
  | 'Approved'
  | 'Rejected'
  | 'RevisionRequested'
  | 'Skipped';

export type WorkflowDecision = 'Approve' | 'Reject' | 'RequestRevision';

export interface WorkflowStepInstance {
  id: string;
  stepOrder: number;
  stepName: string;
  requiredRole: UserRole;
  assigneeUserId: string;
  assigneeName: string;
  status: WorkflowStepStatus;
  decision?: WorkflowDecision | null;
  comment?: string | null;
  actedByUserId?: string | null;
  actedByName?: string | null;
  actedAt?: string | null;
  version: number;
  canCurrentUserAct: boolean;
}

export interface WorkflowInstance {
  id: string;
  documentTypeCode: string;
  documentId: string;
  documentCode: string;
  documentTitle: string;
  workflowDefinitionId: string;
  workflowDefinitionVersion: number;
  status: WorkflowInstanceStatus;
  currentStepOrder: number;
  submittedByUserId: string;
  submittedByName: string;
  submittedAt: string;
  completedAt?: string | null;
  version: number;
  steps: WorkflowStepInstance[];
}

export interface StepAssigneeOverrideInput {
  stepOrder: number;
  assigneeUserId: string;
}

export interface SubmitContractRequest {
  note?: string | null;
  stepAssignees?: StepAssigneeOverrideInput[];
}

export interface SubmitContractResponse {
  contractId: string;
  contractCode: string;
  contractStatus: string;
  isIdempotentReplay: boolean;
  workflowInstance: WorkflowInstance;
}

export interface PendingApprovalQueryParams {
  documentTypeCode?: string;
  search?: string;
  page?: number;
  pageSize?: number;
}

export interface PendingApprovalItem {
  workflowInstanceId: string;
  stepInstanceId: string;
  stepOrder: number;
  totalSteps: number;
  stepName: string;
  requiredRole: UserRole;
  documentTypeCode: string;
  documentId: string;
  documentCode: string;
  documentTitle: string;
  customerName?: string | null;
  contractValue?: number | null;
  valueSummaryLabel?: string | null;
  submittedByName: string;
  submittedAt: string;
  instanceVersion: number;
  stepVersion: number;
}

export interface ApprovalDecisionRequest {
  comment?: string | null;
  expectedVersion?: number | null;
}

export interface ApprovalActionResult {
  documentStatus: string;
  workflowInstance: WorkflowInstance;
}

export interface ApprovalProgressStep {
  stepInstanceId: string;
  stepOrder: number;
  stepName: string;
  requiredRole: UserRole;
  assigneeUserId: string;
  assigneeName: string;
  status: WorkflowStepStatus;
  decision?: WorkflowDecision | null;
  comment?: string | null;
  actedByName?: string | null;
  actedAt?: string | null;
  canCurrentUserAct: boolean;
}

export interface ApprovalRoundSummary {
  roundNumber: number;
  workflowInstanceId: string;
  workflowDefinitionVersion: number;
  instanceVersion: number;
  status: WorkflowInstanceStatus;
  currentStepOrder: number;
  totalSteps: number;
  submittedByName: string;
  submittedAt: string;
  completedAt?: string | null;
}

export interface ApprovalRoundDetail extends ApprovalRoundSummary {
  steps: ApprovalProgressStep[];
}

export interface DocumentApprovalProgress {
  documentTypeCode: string;
  documentId: string;
  documentCode: string;
  documentTitle: string;
  documentStatus: string;
  hasWorkflow: boolean;
  totalRounds: number;
  activeRound?: ApprovalRoundSummary | null;
  completedSteps: ApprovalProgressStep[];
  currentStep?: ApprovalProgressStep | null;
  remainingSteps: ApprovalProgressStep[];
  rounds: ApprovalRoundDetail[];
}

export function resolveDocumentActionUrl(
  documentTypeCode?: string | null,
  documentId?: string | null
): string {
  if (!documentId) return '/contracts';
  switch ((documentTypeCode ?? '').trim().toUpperCase()) {
    case 'CONTRACT':
      return `/contracts/${documentId}`;
    case 'PRICE_LIST':
      return `/price-lists/${documentId}`;
    case 'PAYMENT_STATEMENT':
      return `/payment-statements/${documentId}`;
    case 'ADDENDUM':
      return `/addendums/${documentId}`;
    default:
      return `/contracts/${documentId}`;
  }
}

export const DOCUMENT_TYPE_LABELS: Record<string, string> = {
  CONTRACT: 'Hợp đồng dịch vụ',
  ADDENDUM: 'Phụ lục hợp đồng',
  PRICE_LIST: 'Bảng giá dịch vụ',
  PAYMENT_STATEMENT: 'Bảng thanh toán',
};

export function getDocumentTypeLabel(code?: string | null): string {
  if (!code) return 'Hồ sơ';
  return DOCUMENT_TYPE_LABELS[code.toUpperCase()] ?? code;
}

export const WORKFLOW_INSTANCE_STATUS_LABELS: Record<string, string> = {
  InProgress: 'Đang xử lý',
  Approved: 'Đã phê duyệt',
  Rejected: 'Đã từ chối',
  RevisionRequested: 'Yêu cầu chỉnh sửa',
  Cancelled: 'Đã hủy',
};

export function getWorkflowInstanceStatusLabel(status?: string | null): string {
  if (!status) return 'Không xác định';
  return WORKFLOW_INSTANCE_STATUS_LABELS[status] ?? status;
}

export const WORKFLOW_STEP_STATUS_LABELS: Record<string, string> = {
  Pending: 'Chưa tới lượt',
  InProgress: 'Đang chờ xử lý',
  Approved: 'Đã phê duyệt',
  Rejected: 'Từ chối',
  RevisionRequested: 'Yêu cầu chỉnh sửa',
  Skipped: 'Đã bỏ qua',
};

export function getWorkflowStepStatusLabel(status?: string | null): string {
  if (!status) return 'Không xác định';
  return WORKFLOW_STEP_STATUS_LABELS[status] ?? status;
}

export const MIN_DECISION_COMMENT_LENGTH = 5;
export const MAX_DECISION_COMMENT_LENGTH = 1000;

export function normalizeWorkflowSteps<T extends { stepOrder: number }>(
  steps: T[]
): T[] {
  return steps.map((step, index) => ({
    ...step,
    stepOrder: index + 1,
  }));
}

export function validateWorkflowSteps(
  steps: WorkflowStepDefinitionInput[]
): string | null {
  if (!Array.isArray(steps) || steps.length === 0) {
    return 'Quy trình phê duyệt phải có ít nhất 1 bước xử lý.';
  }

  for (let index = 0; index < steps.length; index += 1) {
    const step = steps[index];
    if (step.stepOrder !== index + 1) {
      return 'Thứ tự các bước phê duyệt phải liên tiếp từ 1 đến N.';
    }
    const trimmedName = (step.stepName || '').trim();
    if (!trimmedName) {
      return `Vui lòng nhập tên cho Bước ${index + 1}.`;
    }
    if (trimmedName.length > 150) {
      return `Tên Bước ${index + 1} không được vượt quá 150 ký tự.`;
    }
    if (!step.requiredRole) {
      return `Vui lòng chọn vai trò phòng ban cho Bước ${index + 1}.`;
    }
  }

  return null;
}

export function validateDecisionComment(
  decision: WorkflowDecision,
  comment?: string | null
): string | null {
  const trimmed = (comment ?? '').trim();
  if (trimmed.length > MAX_DECISION_COMMENT_LENGTH) {
    return `Nhận xét/lý do không được vượt quá ${MAX_DECISION_COMMENT_LENGTH} ký tự.`;
  }

  if (
    (decision === 'Reject' || decision === 'RequestRevision') &&
    trimmed.length < MIN_DECISION_COMMENT_LENGTH
  ) {
    return `Vui lòng nhập lý do tối thiểu ${MIN_DECISION_COMMENT_LENGTH} ký tự.`;
  }

  return null;
}

export function createIdempotencyKey(): string {
  if (typeof crypto !== 'undefined' && typeof crypto.randomUUID === 'function') {
    return crypto.randomUUID();
  }
  return `idem-${Date.now()}-${Math.random().toString(36).slice(2, 10)}`;
}
