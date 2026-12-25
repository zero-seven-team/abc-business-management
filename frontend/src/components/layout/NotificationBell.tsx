import React, { useCallback, useEffect, useRef, useState } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import {
  AlertCircle,
  AlertTriangle,
  Bell,
  CheckCheck,
  CheckCircle2,
  Info,
  Loader2,
} from 'lucide-react';
import { useAuth } from '@/context/AuthContext';
import { APPROVALS_UPDATED_EVENT } from '@/services/approvalService';
import {
  NOTIFICATIONS_UPDATED_EVENT,
  getMyNotifications,
  getUnreadNotificationCount,
  markAllNotificationsAsRead,
  markNotificationAsRead,
} from '@/services/notificationService';
import {
  formatRelativeTimeVN,
  formatUnreadBadgeCount,
  type NotificationItem,
} from '@/types/notification';
import { cn } from '@/lib/utils';

const POLL_INTERVAL_MS = 30_000;

function renderSeverityIcon(severity: string) {
  switch (severity) {
    case 'Success':
      return (
        <span className="flex h-7 w-7 shrink-0 items-center justify-center rounded-full bg-emerald-50 text-[#16A34A]">
          <CheckCircle2 className="h-3.5 w-3.5" strokeWidth={1.8} />
        </span>
      );
    case 'Warning':
      return (
        <span className="flex h-7 w-7 shrink-0 items-center justify-center rounded-full bg-amber-50 text-[#D97706]">
          <AlertTriangle className="h-3.5 w-3.5" strokeWidth={1.8} />
        </span>
      );
    case 'Danger':
      return (
        <span className="flex h-7 w-7 shrink-0 items-center justify-center rounded-full bg-red-50 text-[#DC2626]">
          <AlertCircle className="h-3.5 w-3.5" strokeWidth={1.8} />
        </span>
      );
    default:
      return (
        <span className="flex h-7 w-7 shrink-0 items-center justify-center rounded-full bg-sky-50 text-[#0284C7]">
          <Info className="h-3.5 w-3.5" strokeWidth={1.8} />
        </span>
      );
  }
}

export const NotificationBell: React.FC = () => {
  const { user } = useAuth();
  const navigate = useNavigate();

  const [open, setOpen] = useState(false);
  const [unreadCount, setUnreadCount] = useState(0);
  const [items, setItems] = useState<NotificationItem[]>([]);
  const [loadingList, setLoadingList] = useState(false);
  const [markingAll, setMarkingAll] = useState(false);

  const containerRef = useRef<HTMLDivElement>(null);

  const fetchUnreadCount = useCallback(async () => {
    if (!user) {
      setUnreadCount(0);
      return;
    }
    try {
      const res = await getUnreadNotificationCount();
      setUnreadCount(res.unreadCount);
    } catch {
      // Giữ trạng thái hiện tại nếu lỗi mạng tạm thời
    }
  }, [user]);

  const fetchRecentNotifications = useCallback(async () => {
    if (!user) return;
    setLoadingList(true);
    try {
      const res = await getMyNotifications({ page: 1, pageSize: 5 });
      setItems(res.items);
      setUnreadCount(res.unreadCount);
    } catch {
      // Không chặn thao tác người dùng khi lỗi tạm thời
    } finally {
      setLoadingList(false);
    }
  }, [user]);

  useEffect(() => {
    if (!user) {
      setUnreadCount(0);
      setItems([]);
      setOpen(false);
      return;
    }

    void fetchUnreadCount();

    const intervalId = window.setInterval(() => {
      if (document.visibilityState === 'visible') {
        void fetchUnreadCount();
      }
    }, POLL_INTERVAL_MS);

    const handleVisibilityChange = () => {
      if (document.visibilityState === 'visible') {
        void fetchUnreadCount();
      }
    };

    const handleExternalUpdate = () => {
      void fetchUnreadCount();
    };

    document.addEventListener('visibilitychange', handleVisibilityChange);
    window.addEventListener(NOTIFICATIONS_UPDATED_EVENT, handleExternalUpdate);
    window.addEventListener(APPROVALS_UPDATED_EVENT, handleExternalUpdate);

    return () => {
      window.clearInterval(intervalId);
      document.removeEventListener('visibilitychange', handleVisibilityChange);
      window.removeEventListener(
        NOTIFICATIONS_UPDATED_EVENT,
        handleExternalUpdate
      );
      window.removeEventListener(APPROVALS_UPDATED_EVENT, handleExternalUpdate);
    };
  }, [user, fetchUnreadCount]);

  useEffect(() => {
    if (!open) return;
    void fetchRecentNotifications();

    const handleOutsideClick = (event: MouseEvent) => {
      if (
        containerRef.current &&
        !containerRef.current.contains(event.target as Node)
      ) {
        setOpen(false);
      }
    };

    const handleKeyDown = (event: KeyboardEvent) => {
      if (event.key === 'Escape') {
        setOpen(false);
      }
    };

    document.addEventListener('mousedown', handleOutsideClick);
    document.addEventListener('keydown', handleKeyDown);
    return () => {
      document.removeEventListener('mousedown', handleOutsideClick);
      document.removeEventListener('keydown', handleKeyDown);
    };
  }, [open, fetchRecentNotifications]);

  const handleOpenNotification = async (item: NotificationItem) => {
    if (!item.isRead) {
      setItems((prev) =>
        prev.map((n) => (n.id === item.id ? { ...n, isRead: true } : n))
      );
      setUnreadCount((prev) => Math.max(0, prev - 1));
      try {
        await markNotificationAsRead(item.id);
      } catch {
        // Giữ trải nghiệm điều hướng mượt mà
      }
    }

    setOpen(false);
    if (item.actionUrl) {
      navigate(item.actionUrl);
    } else {
      navigate('/notifications');
    }
  };

  const handleMarkAllRead = async () => {
    if (markingAll || unreadCount === 0) return;
    setMarkingAll(true);
    try {
      const res = await markAllNotificationsAsRead();
      setUnreadCount(res.unreadCount);
      setItems((prev) => prev.map((n) => ({ ...n, isRead: true })));
    } catch {
      // Giữ trạng thái hiện tại
    } finally {
      setMarkingAll(false);
    }
  };

  const badgeText = formatUnreadBadgeCount(unreadCount);

  return (
    <div ref={containerRef} className="relative flex shrink-0 items-center">
      <button
        type="button"
        onClick={() => setOpen((prev) => !prev)}
        data-testid="header-notification-bell"
        aria-label={
          unreadCount > 0
            ? `Thông báo (${unreadCount} chưa đọc)`
            : 'Thông báo'
        }
        aria-expanded={open}
        className={cn(
          'relative flex h-8.5 w-8.5 cursor-pointer items-center justify-center rounded-lg text-slate-600 transition-colors hover:bg-slate-100 hover:text-slate-900',
          open && 'bg-slate-100 text-slate-900'
        )}
      >
        <Bell className="h-4.5 w-4.5" strokeWidth={1.7} />
        {badgeText && (
          <span
            data-testid="header-notification-badge"
            className="absolute -right-0.5 -top-0.5 flex h-4.5 min-w-[18px] items-center justify-center rounded-full bg-[#DC2626] px-1 text-[10px] font-semibold leading-none text-white ring-2 ring-white tabular-nums"
          >
            {badgeText}
          </span>
        )}
      </button>

      {open && (
        <div
          role="dialog"
          aria-label="Thông báo gần đây"
          className="absolute right-0 top-12 z-40 w-[360px] max-w-[calc(100vw-2rem)] overflow-hidden rounded-xl border border-slate-200/90 bg-white shadow-[0_12px_32px_rgba(15,23,42,0.12)]"
        >
          {/* Dropdown Header */}
          <div className="flex items-center justify-between gap-2 border-b border-slate-200/80 px-4 py-3">
            <div className="flex items-center gap-2">
              <span className="text-xs font-semibold text-slate-900">
                Thông báo
              </span>
              {unreadCount > 0 && (
                <span className="rounded-full bg-blue-50 px-2 py-0.5 text-[11px] font-medium text-[#1D4ED8] tabular-nums">
                  {unreadCount} chưa đọc
                </span>
              )}
            </div>

            {unreadCount > 0 && (
              <button
                type="button"
                disabled={markingAll}
                onClick={() => void handleMarkAllRead()}
                className="inline-flex cursor-pointer items-center gap-1 rounded-md px-2 py-1 text-[11px] font-medium text-[#1D4ED8] transition-colors hover:bg-blue-50 disabled:cursor-not-allowed disabled:opacity-50 whitespace-nowrap"
              >
                <CheckCheck className="h-3.5 w-3.5" strokeWidth={1.75} />
                <span>Đọc tất cả</span>
              </button>
            )}
          </div>

          {/* Notification Items */}
          <div className="max-h-[340px] divide-y divide-slate-100 overflow-y-auto">
            {loadingList ? (
              <div className="flex items-center justify-center gap-2 py-10 text-xs text-slate-500">
                <Loader2 className="h-4 w-4 animate-spin text-[#1D4ED8]" />
                <span>Đang tải thông báo…</span>
              </div>
            ) : items.length === 0 ? (
              <div className="px-4 py-10 text-center">
                <Bell
                  className="mx-auto h-7 w-7 text-slate-300"
                  strokeWidth={1.5}
                />
                <div className="mt-2 text-xs font-medium text-slate-700">
                  Chưa có thông báo mới
                </div>
                <p className="mt-0.5 text-[11px] text-slate-500">
                  Thông báo phê duyệt và hiệu lực hợp đồng sẽ xuất hiện tại đây.
                </p>
              </div>
            ) : (
              items.map((item) => (
                <button
                  key={item.id}
                  type="button"
                  onClick={() => void handleOpenNotification(item)}
                  className={cn(
                    'flex w-full cursor-pointer items-start gap-2.5 px-4 py-3 text-left transition-colors hover:bg-slate-50',
                    !item.isRead && 'bg-blue-50/40 hover:bg-blue-50/60'
                  )}
                >
                  {renderSeverityIcon(item.severity)}
                  <div className="min-w-0 flex-1">
                    <div className="flex items-start justify-between gap-2">
                      <span
                        className={cn(
                          'line-clamp-1 text-xs leading-snug',
                          item.isRead
                            ? 'font-medium text-slate-700'
                            : 'font-semibold text-slate-900'
                        )}
                      >
                        {item.title}
                      </span>
                      {!item.isRead && (
                        <span
                          aria-label="Chưa đọc"
                          className="mt-1 h-2 w-2 shrink-0 rounded-full bg-[#1D4ED8]"
                        />
                      )}
                    </div>
                    <p className="mt-0.5 line-clamp-2 text-[11px] leading-relaxed text-slate-600">
                      {item.message}
                    </p>
                    <div className="mt-1.5 flex items-center gap-2 text-[10.5px] text-slate-400">
                      {item.entityCode && (
                        <span className="rounded bg-slate-100 px-1.5 py-0.5 font-mono font-medium text-slate-600">
                          {item.entityCode}
                        </span>
                      )}
                      <span className="tabular-nums">
                        {formatRelativeTimeVN(item.createdAt)}
                      </span>
                    </div>
                  </div>
                </button>
              ))
            )}
          </div>

          {/* Dropdown Footer */}
          <div className="border-t border-slate-200/80 bg-[#F8FAFC] px-4 py-2.5 text-center">
            <Link
              to="/notifications"
              onClick={() => setOpen(false)}
              className="text-xs font-medium text-[#1D4ED8] hover:underline"
            >
              Xem tất cả thông báo
            </Link>
          </div>
        </div>
      )}
    </div>
  );
};
