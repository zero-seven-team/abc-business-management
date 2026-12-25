import { apiClient } from '@/services/apiClient';
import type {
  MarkAllReadResponse,
  NotificationItem,
  NotificationPagedResponse,
  NotificationQueryParams,
  UnreadCountResponse,
} from '@/types/notification';

export const NOTIFICATIONS_UPDATED_EVENT = 'abc:notifications-updated';

export function notifyNotificationsUpdated(): void {
  if (typeof window !== 'undefined') {
    window.dispatchEvent(new CustomEvent(NOTIFICATIONS_UPDATED_EVENT));
  }
}

export async function getMyNotifications(
  params: NotificationQueryParams = {},
  signal?: AbortSignal
): Promise<NotificationPagedResponse> {
  const response = await apiClient.get<NotificationPagedResponse>(
    '/notifications',
    {
      params: {
        unreadOnly: params.unreadOnly ?? false,
        page: params.page ?? 1,
        pageSize: params.pageSize ?? 20,
      },
      signal,
    }
  );
  return response.data;
}

export async function getUnreadNotificationCount(
  signal?: AbortSignal
): Promise<UnreadCountResponse> {
  const response = await apiClient.get<UnreadCountResponse>(
    '/notifications/unread-count',
    { signal }
  );
  return response.data;
}

export async function markNotificationAsRead(
  id: string
): Promise<NotificationItem> {
  const response = await apiClient.patch<NotificationItem>(
    `/notifications/${id}/read`
  );
  notifyNotificationsUpdated();
  return response.data;
}

export async function markAllNotificationsAsRead(): Promise<MarkAllReadResponse> {
  const response = await apiClient.patch<MarkAllReadResponse>(
    '/notifications/read-all'
  );
  notifyNotificationsUpdated();
  return response.data;
}
