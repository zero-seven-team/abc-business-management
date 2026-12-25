export type NotificationSeverity = 'Info' | 'Success' | 'Warning' | 'Danger';

export interface NotificationItem {
  id: string;
  eventType: string;
  title: string;
  message: string;
  severity: NotificationSeverity | string;
  entityType?: string | null;
  entityId?: string | null;
  entityCode?: string | null;
  actionUrl?: string | null;
  isRead: boolean;
  readAt?: string | null;
  createdAt: string;
}

export interface NotificationQueryParams {
  unreadOnly?: boolean;
  page?: number;
  pageSize?: number;
}

export interface NotificationPagedResponse {
  items: NotificationItem[];
  page: number;
  pageSize: number;
  totalItems: number;
  totalPages: number;
  unreadCount: number;
}

export interface UnreadCountResponse {
  unreadCount: number;
}

export interface MarkAllReadResponse {
  markedCount: number;
  unreadCount: number;
}

export const NOTIFICATION_SEVERITY_LABELS: Record<string, string> = {
  Info: 'Thông tin',
  Success: 'Hoàn tất',
  Warning: 'Cần xử lý',
  Danger: 'Cảnh báo',
};

export function getNotificationSeverityLabel(severity?: string | null): string {
  if (!severity) return 'Thông tin';
  return NOTIFICATION_SEVERITY_LABELS[severity] ?? 'Thông tin';
}

export function formatUnreadBadgeCount(count: number): string {
  if (!Number.isFinite(count) || count <= 0) return '';
  if (count > 99) return '99+';
  return String(Math.floor(count));
}

export function formatRelativeTimeVN(
  dateStr?: string | null,
  now: Date = new Date()
): string {
  if (!dateStr) return '—';
  const target = new Date(dateStr);
  if (Number.isNaN(target.getTime())) return dateStr;

  const diffSeconds = Math.floor((now.getTime() - target.getTime()) / 1000);
  if (diffSeconds < 60) return 'Vừa xong';

  const diffMinutes = Math.floor(diffSeconds / 60);
  if (diffMinutes < 60) return `${diffMinutes} phút trước`;

  const diffHours = Math.floor(diffMinutes / 60);
  if (diffHours < 24) return `${diffHours} giờ trước`;

  const diffDays = Math.floor(diffHours / 24);
  if (diffDays < 7) return `${diffDays} ngày trước`;

  return new Intl.DateTimeFormat('vi-VN', {
    day: '2-digit',
    month: '2-digit',
    year: 'numeric',
    hour: '2-digit',
    minute: '2-digit',
    hour12: false,
    timeZone: 'Asia/Ho_Chi_Minh',
  }).format(target);
}
