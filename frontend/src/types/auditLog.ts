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
};

export const AUDIT_ACTION_LABELS: Record<string, string> = {
  CREATE: 'Tạo mới',
  UPDATE: 'Cập nhật',
  UPLOAD_ATTACHMENT: 'Tải tệp đính kèm',
  DELETE_ATTACHMENT: 'Xóa tệp đính kèm',
  STATUS_CHANGE: 'Đổi trạng thái',
  LOGIN: 'Đăng nhập',
};

export function getAuditEntityLabel(entityType: string): string {
  return AUDIT_ENTITY_TYPE_LABELS[entityType] ?? entityType;
}

export function getAuditActionLabel(action: string): string {
  return AUDIT_ACTION_LABELS[action] ?? action;
}
