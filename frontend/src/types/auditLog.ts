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

export interface AuditDiffRow {
  fieldKey: string;
  fieldLabel: string;
  oldValue: string;
  newValue: string;
  changed: boolean;
}

export const AUDIT_ENTITY_TYPE_LABELS: Record<string, string> = {
  Contract: 'Hợp đồng',
  PriceList: 'Bảng giá dịch vụ',
  ActualVolume: 'Sản lượng thực tế',
  Customer: 'Khách hàng',
  User: 'Người dùng',
  Auth: 'Đăng nhập',
  DocumentType: 'Loại hồ sơ',
  WorkflowDefinition: 'Quy trình duyệt',
  WorkflowInstance: 'Phiên phê duyệt',
  OutboxEvent: 'Hàng đợi sự kiện',
  Notification: 'Thông báo',
};

export const AUDIT_ACTION_LABELS: Record<string, string> = {
  CREATE: 'Tạo mới',
  UPDATE: 'Cập nhật',
  DELETE: 'Xóa bản nháp',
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
  AUTO_ACTIVATE: 'Tự động kích hoạt',
  AUTO_EXPIRE: 'Tự động hết hạn',
  RETRY_OUTBOX: 'Thử gửi lại sự kiện',
  CREATE_VERSION: 'Tạo phiên bản mới',
  SUPERSEDE: 'Thay thế phiên bản',
  RECONCILE: 'Xác nhận đối soát',
  REOPEN_DRAFT: 'Mở lại bản nháp',
  LOCK_PERIOD: 'Khóa kỳ sản lượng',
  UNLOCK_PERIOD: 'Mở khóa kỳ đặc biệt',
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
  Effective: 'Đang hiệu lực',
  Superseded: 'Đã thay thế',
  Reconciled: 'Đã đối soát',
  Inactive: 'Tạm ngưng',
  Locked: 'Đã khóa',
  Deleted: 'Đã xóa',
  Rejected: 'Từ chối',
  Expired: 'Hết hiệu lực',
  Cancelled: 'Đã hủy',
  Pending: 'Đang chờ xử lý',
  Processing: 'Đang gửi',
  Processed: 'Đã hoàn tất',
  Failed: 'Gửi thất bại',
  InProgress: 'Đang xử lý',
};

const AUDIT_ROLE_LABELS: Record<string, string> = {
  Sales: 'Phòng Kinh doanh',
  Operations: 'Phòng Khai thác',
  Accounting: 'Phòng Kế toán',
  Legal: 'Phòng Pháp chế',
  Management: 'Ban Giám đốc',
  Admin: 'Quản trị hệ thống',
  System: 'Hệ thống tự động',
};

const AUDIT_DECISION_LABELS: Record<string, string> = {
  Approve: 'Phê duyệt',
  Reject: 'Từ chối',
  RequestRevision: 'Yêu cầu chỉnh sửa',
};

const AUDIT_FIELD_LABELS: Record<string, string> = {
  contractCode: 'Mã hợp đồng',
  contractName: 'Tên hợp đồng',
  contractValue: 'Giá trị hợp đồng',
  priceListCode: 'Mã bảng giá',
  scopeType: 'Phạm vi áp dụng',
  serviceCategory: 'Nhóm dịch vụ',
  versionNumber: 'Phiên bản',
  validFrom: 'Hiệu lực từ ngày',
  validTo: 'Hiệu lực đến ngày',
  isReferencedByBilling: 'Đã tham chiếu thanh toán',
  supersededByCode: 'Thay thế bởi bảng giá',
  supersededByVersion: 'Phiên bản thay thế',
  supersededAt: 'Thời điểm thay thế',
  sourcePriceListCode: 'Bảng giá gốc',
  volumeCode: 'Mã sản lượng',
  billingPeriod: 'Kỳ vận hành',
  periodFrom: 'Kỳ từ ngày',
  periodTo: 'Kỳ đến ngày',
  reconciledBy: 'Người đối soát',
  reconciledAt: 'Thời điểm đối soát',
  lockedBy: 'Người khóa kỳ',
  lockedAt: 'Thời điểm khóa kỳ',
  unlockedBy: 'Người mở khóa kỳ',
  unlockedAt: 'Thời điểm mở khóa',
  unlockReason: 'Lý do mở khóa kỳ',
  unlockCount: 'Số lần mở khóa',
  itemCount: 'Số hạng mục',
  items: 'Danh sách hạng mục',
  notes: 'Ghi chú',
  reason: 'Lý do',
  effectiveFrom: 'Ngày bắt đầu hiệu lực',
  effectiveTo: 'Ngày kết thúc hiệu lực',
  paymentTerms: 'Điều khoản thanh toán',
  note: 'Ghi chú',
  status: 'Trạng thái',
  customerId: 'Mã khách hàng (ID)',
  customerCode: 'Mã khách hàng',
  customerName: 'Tên khách hàng',
  companyName: 'Tên công ty',
  taxCode: 'Mã số thuế',
  address: 'Địa chỉ',
  phone: 'Số điện thoại',
  email: 'Email',
  contactPerson: 'Người liên hệ',
  legalRepresentative: 'Người đại diện pháp luật',
  employeeCode: 'Mã nhân viên',
  username: 'Tên đăng nhập',
  fullName: 'Họ và tên',
  role: 'Vai trò phòng ban',
  department: 'Phòng ban',
  passwordChanged: 'Đổi mật khẩu',
  code: 'Mã danh mục',
  name: 'Tên hiển thị',
  codePrefix: 'Tiền tố mã hồ sơ',
  requiresApproval: 'Yêu cầu phê duyệt',
  requiresESign: 'Yêu cầu ký điện tử',
  isActive: 'Đang áp dụng',
  description: 'Mô tả',
  version: 'Phiên bản',
  stepOrder: 'Thứ tự bước',
  stepName: 'Tên bước phê duyệt',
  stepCount: 'Số bước phê duyệt',
  steps: 'Danh sách bước duyệt',
  requiredRole: 'Phòng ban phụ trách',
  assigneeName: 'Người được giao xử lý',
  decision: 'Quyết định phê duyệt',
  comment: 'Ý kiến / Lý do',
  currentStepOrder: 'Bước hiện tại',
  workflowDefinitionId: 'Quy trình áp dụng (ID)',
  workflowInstanceId: 'Phiên phê duyệt (ID)',
  documentCode: 'Mã hồ sơ',
  documentTypeCode: 'Loại hồ sơ',
  fileName: 'Tên tệp đính kèm',
  fileSizeBytes: 'Dung lượng tệp',
  contentType: 'Định dạng tệp',
  eventType: 'Loại sự kiện',
  retryCount: 'Số lần thử',
  maxRetries: 'Số lần thử tối đa',
  nextAttemptAt: 'Thời điểm thử lại',
  lastError: 'Lỗi ghi nhận gần nhất',
  evaluatedDate: 'Ngày đối soát hiệu lực',
  isManualTrigger: 'Kích hoạt thủ công',
  triggerMode: 'Phương thức kích hoạt',
  attachmentCount: 'Số tệp đính kèm',
  previousStatus: 'Trạng thái trước',
  newStatus: 'Trạng thái sau',
};

const DATE_ONLY_PATTERN = /^(\d{4})-(\d{2})-(\d{2})$/;
const ISO_DATETIME_PATTERN = /^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2}/;

export function getAuditStatusLabel(
  status?: string | null,
  entityType?: string | null
): string {
  if (!status) return '—';
  if (status === 'Active' && entityType === 'Contract') {
    return 'Đang hiệu lực';
  }
  if (entityType === 'ActualVolume') {
    if (status === 'Draft') return 'Đang nhập liệu';
    if (status === 'Locked') return 'Đã khóa kỳ';
  }
  return AUDIT_STATUS_LABELS[status] ?? status;
}

export function getAuditFieldLabel(fieldKey: string): string {
  if (fieldKey in AUDIT_FIELD_LABELS) {
    return AUDIT_FIELD_LABELS[fieldKey];
  }
  const camel = fieldKey.charAt(0).toLowerCase() + fieldKey.slice(1);
  if (camel in AUDIT_FIELD_LABELS) {
    return AUDIT_FIELD_LABELS[camel];
  }
  return fieldKey;
}

function formatAuditFieldValue(
  fieldKey: string,
  value: unknown,
  entityType?: string | null
): string {
  if (value === null || value === undefined || value === '') return '—';
  if (typeof value === 'boolean') return value ? 'Có' : 'Không';

  const normalizedKey = fieldKey.charAt(0).toLowerCase() + fieldKey.slice(1);

  if (typeof value === 'number') {
    if (normalizedKey === 'contractValue') {
      return `${new Intl.NumberFormat('vi-VN').format(value)} ₫`;
    }
    if (normalizedKey === 'fileSizeBytes') {
      if (value >= 1024 * 1024) {
        return `${(value / (1024 * 1024)).toFixed(2)} MB`;
      }
      if (value >= 1024) {
        return `${Math.round(value / 1024)} KB`;
      }
      return `${value} B`;
    }
    return new Intl.NumberFormat('vi-VN').format(value);
  }

  if (typeof value === 'string') {
    const trimmed = value.trim();
    if (!trimmed) return '—';

    if (
      normalizedKey === 'status' ||
      normalizedKey === 'previousStatus' ||
      normalizedKey === 'newStatus'
    ) {
      return getAuditStatusLabel(trimmed, entityType);
    }

    if (normalizedKey === 'role' || normalizedKey === 'requiredRole') {
      return AUDIT_ROLE_LABELS[trimmed] ?? trimmed;
    }

    if (normalizedKey === 'decision') {
      return AUDIT_DECISION_LABELS[trimmed] ?? trimmed;
    }

    if (normalizedKey === 'triggerMode') {
      if (trimmed.toLowerCase() === 'manual') return 'Kích hoạt thủ công';
      if (trimmed.toLowerCase() === 'scheduled') return 'Tác vụ định kỳ tự động';
    }

    const dateMatch = DATE_ONLY_PATTERN.exec(trimmed);
    if (dateMatch) {
      return `${dateMatch[3]}/${dateMatch[2]}/${dateMatch[1]}`;
    }

    if (ISO_DATETIME_PATTERN.test(trimmed)) {
      const parsed = new Date(trimmed);
      if (!Number.isNaN(parsed.getTime())) {
        return new Intl.DateTimeFormat('vi-VN', {
          day: '2-digit',
          month: '2-digit',
          year: 'numeric',
          hour: '2-digit',
          minute: '2-digit',
          hour12: false,
          timeZone: 'Asia/Ho_Chi_Minh',
        }).format(parsed);
      }
    }

    return trimmed;
  }

  if (Array.isArray(value)) {
    if (value.length === 0) return 'Không có mục nào';
    if (value.every((item) => typeof item === 'string' || typeof item === 'number')) {
      return value.join(', ');
    }
    return `${value.length} mục`;
  }

  if (typeof value === 'object') {
    const entries = Object.entries(value as Record<string, unknown>);
    if (entries.length === 0) return '—';
    return entries
      .map(([k, v]) => `${getAuditFieldLabel(k)}: ${formatAuditFieldValue(k, v, entityType)}`)
      .join(' · ');
  }

  return String(value);
}

function parseJsonObject(raw?: string | null): Record<string, unknown> | null {
  if (!raw || !raw.trim()) return null;
  try {
    const parsed: unknown = JSON.parse(raw);
    if (parsed && typeof parsed === 'object' && !Array.isArray(parsed)) {
      return parsed as Record<string, unknown>;
    }
    return { value: parsed };
  } catch {
    return null;
  }
}

export function parseAuditDiffRows(
  oldValuesJson?: string | null,
  newValuesJson?: string | null,
  entityType?: string | null
): AuditDiffRow[] {
  const oldObj = parseJsonObject(oldValuesJson);
  const newObj = parseJsonObject(newValuesJson);
  if (!oldObj && !newObj) return [];

  const keySet = new Set<string>([
    ...Object.keys(oldObj ?? {}),
    ...Object.keys(newObj ?? {}),
  ]);

  const rows: AuditDiffRow[] = [];
  for (const key of keySet) {
    const oldDisplay = formatAuditFieldValue(key, oldObj?.[key], entityType);
    const newDisplay = formatAuditFieldValue(key, newObj?.[key], entityType);
    rows.push({
      fieldKey: key,
      fieldLabel: getAuditFieldLabel(key),
      oldValue: oldDisplay,
      newValue: newDisplay,
      changed: oldDisplay !== newDisplay,
    });
  }

  return rows;
}
