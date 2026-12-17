export interface AuditLogItem {
  id: string;
  entityType: string;
  entityId: string;
  entityCode: string;
  action: string;
  actorId?: string | null;
  actorName: string;
  actorRole: string;
  previousStatus?: string | null;
  newStatus?: string | null;
  oldValuesJson?: string | null;
  newValuesJson?: string | null;
  note?: string | null;
  traceId?: string | null;
  occurredAt: string;
}

export interface AuditLogQueryParams {
  entityType?: string;
  entityId?: string;
  action?: string;
  actor?: string;
  search?: string;
  fromDate?: string;
  toDate?: string;
  page?: number;
  pageSize?: number;
}

export const AUDIT_ENTITY_TYPE_LABELS: Record<string, string> = {
  Contract: 'Hợp đồng',
  Customer: 'Khách hàng',
  User: 'Người dùng',
  Auth: 'Đăng nhập',
  DocumentType: 'Loại hồ sơ',
  WorkflowDefinition: 'Quy trình duyệt',
  WorkflowInstance: 'Phiên phê duyệt',
};

export const AUDIT_ACTION_LABELS: Record<string, string> = {
  CREATE: 'Tạo mới',
  UPDATE: 'Cập nhật',
  ACTIVATE: 'Kích hoạt',
  UPLOAD_ATTACHMENT: 'Tải tệp đính kèm',
  DELETE_ATTACHMENT: 'Xóa tệp đính kèm',
  STATUS_CHANGE: 'Đổi trạng thái',
  LOGIN: 'Đăng nhập',
  SUBMIT: 'Gửi duyệt',
  CLONE: 'Nhân bản',
  APPROVE_STEP: 'Duyệt bước',
  APPROVE: 'Phê duyệt',
  REJECT: 'Từ chối',
  REQUEST_REVISION: 'Yêu cầu chỉnh sửa',
};

export function getAuditEntityLabel(entityType: string): string {
  return AUDIT_ENTITY_TYPE_LABELS[entityType] ?? entityType;
}

export function getAuditActionLabel(action: string): string {
  return AUDIT_ACTION_LABELS[action] ?? action;
}

const AUDIT_STATUS_LABELS: Record<string, string> = {
  Draft: 'Bản nháp',
  Submitted: 'Đã gửi duyệt',
  UnderReview: 'Đang thẩm định',
  RevisionRequested: 'Yêu cầu chỉnh sửa',
  Approved: 'Đã phê duyệt',
  Active: 'Đang hoạt động',
  Inactive: 'Tạm ngưng',
  Locked: 'Đã khóa',
  Rejected: 'Từ chối',
  Expired: 'Hết hiệu lực',
  Cancelled: 'Đã hủy',
};

export function getAuditStatusLabel(
  status?: string | null,
  entityType?: string | null
): string {
  if (!status) return '—';
  if (status === 'Active' && entityType === 'Contract') {
    return 'Đang hiệu lực';
  }
  return AUDIT_STATUS_LABELS[status] ?? status;
}
