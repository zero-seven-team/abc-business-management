export type OutboxEventStatus =
  | 'Pending'
  | 'Processing'
  | 'Processed'
  | 'Failed';

export interface OutboxEventItem {
  id: string;
  eventType: string;
  aggregateType: string;
  aggregateId: string;
  idempotencyKey: string;
  status: OutboxEventStatus | string;
  retryCount: number;
  maxRetries: number;
  nextAttemptAt: string;
  lockedUntil?: string | null;
  lastError?: string | null;
  createdAt: string;
  processedAt?: string | null;
}

export interface OutboxSummary {
  pendingCount: number;
  processingCount: number;
  processedCount: number;
  failedCount: number;
}

export interface OutboxEventPagedResponse {
  items: OutboxEventItem[];
  page: number;
  pageSize: number;
  totalItems: number;
  totalPages: number;
  summary: OutboxSummary;
}

export interface OutboxEventQueryParams {
  status?: string;
  eventType?: string;
  page?: number;
  pageSize?: number;
}

export interface OutboxProcessBatchResult {
  claimedCount: number;
  processedCount: number;
  retriedCount: number;
  failedCount: number;
  executedAtUtc: string;
}

export interface ContractLifecycleRunResult {
  evaluatedDate: string;
  lockAcquired: boolean;
  activatedCount: number;
  expiredCount: number;
  activatedContractCodes: string[];
  expiredContractCodes: string[];
  executedAtUtc: string;
}

export const OUTBOX_STATUS_LABELS: Record<OutboxEventStatus, string> = {
  Pending: 'Đang chờ xử lý',
  Processing: 'Đang gửi',
  Processed: 'Đã hoàn tất',
  Failed: 'Gửi thất bại',
};

export const OUTBOX_EVENT_TYPE_LABELS: Record<string, string> = {
  'workflow.submitted': 'Gửi duyệt hồ sơ',
  'workflow.step_approved': 'Chuyển tiếp bước phê duyệt',
  'workflow.approved': 'Hoàn tất phê duyệt hồ sơ',
  'workflow.rejected': 'Từ chối phê duyệt hồ sơ',
  'workflow.revision_requested': 'Yêu cầu chỉnh sửa hồ sơ',
  'contract.activated': 'Hợp đồng tự động có hiệu lực',
  'contract.expired': 'Hợp đồng tự động hết hiệu lực',
  'actual_volume.unlocked': 'Mở khóa kỳ sản lượng thực tế',
  'price_list.activated': 'Bảng giá tự động có hiệu lực',
  'price_list.expired': 'Bảng giá tự động hết hiệu lực',
  'contract.expiring_soon': 'Cảnh báo hợp đồng sắp hết hạn',
  'price_list.expiring_soon': 'Cảnh báo bảng giá sắp hết hạn',
};

export const OUTBOX_AGGREGATE_TYPE_LABELS: Record<string, string> = {
  WorkflowInstance: 'Phiên phê duyệt',
  Contract: 'Hợp đồng',
  PriceList: 'Bảng giá dịch vụ',
  ActualVolumeRecord: 'Sản lượng thực tế',
};

export function getOutboxStatusLabel(status?: string | null): string {
  if (!status) return 'Không xác định';
  if (status in OUTBOX_STATUS_LABELS) {
    return OUTBOX_STATUS_LABELS[status as OutboxEventStatus];
  }
  return 'Không xác định';
}

export function getOutboxEventTypeLabel(eventType?: string | null): string {
  if (!eventType) return 'Sự kiện hệ thống';
  const normalized = eventType.trim().toLowerCase();
  return OUTBOX_EVENT_TYPE_LABELS[normalized] ?? 'Sự kiện hệ thống';
}

export function getOutboxAggregateTypeLabel(
  aggregateType?: string | null
): string {
  if (!aggregateType) return 'Hồ sơ hệ thống';
  return OUTBOX_AGGREGATE_TYPE_LABELS[aggregateType] ?? 'Hồ sơ hệ thống';
}

export function canRetryOutboxEvent(
  status?: string | null,
  retryCount?: number
): boolean {
  if (status === 'Failed') return true;
  if (status === 'Pending') {
    return retryCount === undefined ? true : retryCount > 0;
  }
  return false;
}
