import React, { useCallback, useEffect, useState } from 'react';
import axios from 'axios';
import { useNavigate } from 'react-router-dom';
import {
  AlertCircle,
  AlertTriangle,
  ArrowUpRight,
  Bell,
  Check,
  CheckCheck,
  CheckCircle2,
  ChevronLeft,
  ChevronRight,
  Info,
  Loader2,
  RefreshCw,
} from 'lucide-react';
import { Button } from '@/components/ui/button';
import { Card, CardContent } from '@/components/ui/card';
import { Alert } from '@/components/ui/alert';
import {
  getMyNotifications,
  markAllNotificationsAsRead,
  markNotificationAsRead,
} from '@/services/notificationService';
import { extractProblemDetails } from '@/services/apiClient';
import {
  formatRelativeTimeVN,
  type NotificationItem,
} from '@/types/notification';
import { getOutboxEventTypeLabel } from '@/types/outbox';
import { cn, formatDateTimeVN } from '@/lib/utils';

const PAGE_SIZE = 20;

function renderSeverityVisual(severity: string) {
  switch (severity) {
    case 'Success':
      return {
        icon: <CheckCircle2 className="h-4 w-4" strokeWidth={1.8} />,
        wrapperClass: 'bg-emerald-50 text-[#16A34A] ring-1 ring-inset ring-emerald-200/70',
      };
    case 'Warning':
      return {
        icon: <AlertTriangle className="h-4 w-4" strokeWidth={1.8} />,
        wrapperClass: 'bg-amber-50 text-[#D97706] ring-1 ring-inset ring-amber-200/70',
      };
    case 'Danger':
      return {
        icon: <AlertCircle className="h-4 w-4" strokeWidth={1.8} />,
        wrapperClass: 'bg-red-50 text-[#DC2626] ring-1 ring-inset ring-red-200/70',
      };
    default:
      return {
        icon: <Info className="h-4 w-4" strokeWidth={1.8} />,
        wrapperClass: 'bg-sky-50 text-[#0284C7] ring-1 ring-inset ring-sky-200/70',
      };
  }
}

export const NotificationsPage: React.FC = () => {
  const navigate = useNavigate();

  const [items, setItems] = useState<NotificationItem[]>([]);
  const [unreadOnly, setUnreadOnly] = useState(false);
  const [page, setPage] = useState(1);
  const [totalItems, setTotalItems] = useState(0);
  const [totalPages, setTotalPages] = useState(1);
  const [unreadCount, setUnreadCount] = useState(0);

  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [markingAll, setMarkingAll] = useState(false);
  const [markingId, setMarkingId] = useState<string | null>(null);
  const [reloadTick, setReloadTick] = useState(0);

  useEffect(() => {
    const controller = new AbortController();
    setLoading(true);
    setError(null);

    getMyNotifications(
      {
        unreadOnly,
        page,
        pageSize: PAGE_SIZE,
      },
      controller.signal
    )
      .then((res) => {
        setItems(res.items);
        setTotalItems(res.totalItems);
        setTotalPages(Math.max(1, res.totalPages));
        setUnreadCount(res.unreadCount);
      })
      .catch((err) => {
        if (axios.isCancel(err)) return;
        const problem = extractProblemDetails(err);
        setError(problem.detail || problem.title);
      })
      .finally(() => {
        if (!controller.signal.aborted) {
          setLoading(false);
        }
      });

    return () => controller.abort();
  }, [unreadOnly, page, reloadTick]);

  const handleMarkAllRead = useCallback(async () => {
    if (markingAll || unreadCount === 0) return;
    setMarkingAll(true);
    setError(null);
    try {
      const res = await markAllNotificationsAsRead();
      setUnreadCount(res.unreadCount);
      if (unreadOnly) {
        setItems([]);
        setTotalItems(0);
        setTotalPages(1);
        setPage(1);
      } else {
        setItems((prev) => prev.map((item) => ({ ...item, isRead: true })));
      }
    } catch (err) {
      const problem = extractProblemDetails(err);
      setError(problem.detail || problem.title);
    } finally {
      setMarkingAll(false);
    }
  }, [markingAll, unreadCount, unreadOnly]);

  const handleMarkSingleRead = async (
    event: React.MouseEvent,
    item: NotificationItem
  ) => {
    event.stopPropagation();
    if (item.isRead || markingId) return;
    setMarkingId(item.id);
    try {
      await markNotificationAsRead(item.id);
      setUnreadCount((prev) => Math.max(0, prev - 1));
      if (unreadOnly) {
        setItems((prev) => prev.filter((n) => n.id !== item.id));
        setTotalItems((prev) => Math.max(0, prev - 1));
      } else {
        setItems((prev) =>
          prev.map((n) => (n.id === item.id ? { ...n, isRead: true } : n))
        );
      }
    } catch (err) {
      const problem = extractProblemDetails(err);
      setError(problem.detail || problem.title);
    } finally {
      setMarkingId(null);
    }
  };

  const handleOpenItem = async (item: NotificationItem) => {
    if (!item.isRead) {
      try {
        await markNotificationAsRead(item.id);
        setUnreadCount((prev) => Math.max(0, prev - 1));
      } catch {
        // Không chặn điều hướng nếu cập nhật trạng thái đọc lỗi tạm thời
      }
    }
    if (item.actionUrl) {
      navigate(item.actionUrl);
    }
  };

  const startItem = totalItems === 0 ? 0 : (page - 1) * PAGE_SIZE + 1;
  const endItem = Math.min(page * PAGE_SIZE, totalItems);

  return (
    <div className="space-y-4">
      {/* Page Header */}
      <div className="flex flex-col gap-3 sm:flex-row sm:items-center sm:justify-between">
        <div className="flex flex-wrap items-baseline gap-2.5">
          <h1 className="text-xl font-semibold leading-snug text-slate-900">
            Thông báo của tôi
          </h1>
          {!loading && (
            <span className="text-xs text-slate-500">
              <span className="font-medium text-slate-700 tabular-nums">
                {unreadCount}
              </span>{' '}
              chưa đọc
            </span>
          )}
        </div>

        <div className="flex flex-wrap items-center gap-2">
          <Button
            variant="secondary"
            size="sm"
            onClick={() => setReloadTick((t) => t + 1)}
            disabled={loading}
          >
            <RefreshCw
              className={cn('h-3.5 w-3.5', loading && 'animate-spin')}
            />
            <span>Làm mới</span>
          </Button>

          <Button
            size="sm"
            data-testid="btn-mark-all-notifications-read"
            disabled={markingAll || unreadCount === 0}
            onClick={() => void handleMarkAllRead()}
          >
            {markingAll ? (
              <Loader2 className="h-3.5 w-3.5 animate-spin" />
            ) : (
              <CheckCheck className="h-3.5 w-3.5" />
            )}
            <span>Đánh dấu tất cả đã đọc</span>
          </Button>
        </div>
      </div>

      <Card>
        {/* Filter Tabs */}
        <div className="flex flex-wrap items-center justify-between gap-2.5 border-b border-slate-200/80 px-4 py-3">
          <div
            role="tablist"
            aria-label="Lọc trạng thái đọc thông báo"
            className="inline-flex shrink-0 items-center rounded-lg border border-slate-200/70 bg-slate-100/80 p-0.5"
          >
            <button
              type="button"
              role="tab"
              aria-selected={!unreadOnly}
              onClick={() => {
                setUnreadOnly(false);
                setPage(1);
              }}
              className={cn(
                'flex cursor-pointer items-center gap-1.5 rounded-md px-3 py-1 text-xs font-medium whitespace-nowrap transition-colors',
                !unreadOnly
                  ? 'bg-white text-slate-900 shadow-[0_1px_2px_rgba(15,23,42,0.06)]'
                  : 'text-slate-600 hover:text-slate-900'
              )}
            >
              <span>Tất cả</span>
            </button>

            <button
              type="button"
              role="tab"
              aria-selected={unreadOnly}
              onClick={() => {
                setUnreadOnly(true);
                setPage(1);
              }}
              className={cn(
                'flex cursor-pointer items-center gap-1.5 rounded-md px-3 py-1 text-xs font-medium whitespace-nowrap transition-colors',
                unreadOnly
                  ? 'bg-white text-slate-900 shadow-[0_1px_2px_rgba(15,23,42,0.06)]'
                  : 'text-slate-600 hover:text-slate-900'
              )}
            >
              <span>Chưa đọc</span>
              <span className="rounded-full bg-blue-50 px-1.5 py-0.5 text-[10.5px] font-semibold text-[#1D4ED8] tabular-nums">
                {unreadCount}
              </span>
            </button>
          </div>

          {!loading && totalItems > 0 && (
            <span className="text-xs text-slate-500 whitespace-nowrap">
              Tổng số{' '}
              <strong className="font-medium text-slate-800 tabular-nums">
                {totalItems}
              </strong>{' '}
              thông báo
            </span>
          )}
        </div>

        <CardContent className="p-0">
          {error ? (
            <div className="p-5">
              <Alert variant="danger" title="Không tải được danh sách thông báo">
                {error}
              </Alert>
            </div>
          ) : loading ? (
            <div className="flex items-center justify-center gap-2 py-12 text-xs text-slate-500">
              <Loader2 className="h-4 w-4 animate-spin text-[#1D4ED8]" />
              <span>Đang tải danh sách thông báo…</span>
            </div>
          ) : items.length === 0 ? (
            <div className="space-y-1.5 py-14 text-center">
              <Bell
                className="mx-auto h-8 w-8 text-slate-300"
                strokeWidth={1.5}
              />
              <div className="text-sm font-medium text-slate-700">
                {unreadOnly
                  ? 'Bạn đã đọc hết toàn bộ thông báo'
                  : 'Chưa có thông báo nào'}
              </div>
              <p className="text-xs text-slate-500">
                {unreadOnly
                  ? 'Chuyển sang tab Tất cả để tra cứu lại lịch sử thông báo trước đó.'
                  : 'Mọi cập nhật phê duyệt và vòng đời hợp đồng liên quan đến bạn sẽ hiển thị tại đây.'}
              </p>
            </div>
          ) : (
            <>
              <div className="divide-y divide-slate-200/75">
                {items.map((item) => {
                  const visual = renderSeverityVisual(item.severity);
                  return (
                    <div
                      key={item.id}
                      role="button"
                      tabIndex={0}
                      onClick={() => void handleOpenItem(item)}
                      onKeyDown={(e) => {
                        if (e.key === 'Enter' || e.key === ' ') {
                          e.preventDefault();
                          void handleOpenItem(item);
                        }
                      }}
                      className={cn(
                        'flex cursor-pointer flex-col gap-3 px-5 py-3.5 transition-colors hover:bg-slate-50 sm:flex-row sm:items-start sm:justify-between',
                        !item.isRead && 'bg-blue-50/35 hover:bg-blue-50/55'
                      )}
                    >
                      <div className="flex min-w-0 flex-1 items-start gap-3">
                        <div
                          className={cn(
                            'mt-0.5 flex h-8 w-8 shrink-0 items-center justify-center rounded-full',
                            visual.wrapperClass
                          )}
                        >
                          {visual.icon}
                        </div>

                        <div className="min-w-0 flex-1 space-y-1">
                          <div className="flex flex-wrap items-center gap-2">
                            {!item.isRead && (
                              <span
                                aria-label="Thông báo chưa đọc"
                                className="h-2 w-2 shrink-0 rounded-full bg-[#1D4ED8]"
                              />
                            )}
                            <span
                              className={cn(
                                'text-sm leading-snug',
                                item.isRead
                                  ? 'font-medium text-slate-700'
                                  : 'font-semibold text-slate-900'
                              )}
                            >
                              {item.title}
                            </span>
                            {item.entityCode && (
                              <span className="rounded bg-slate-100 px-1.5 py-0.5 font-mono text-[11px] font-medium text-[#1D4ED8]">
                                {item.entityCode}
                              </span>
                            )}
                          </div>

                          <p className="text-xs leading-relaxed text-slate-600">
                            {item.message}
                          </p>

                          <div className="flex flex-wrap items-center gap-x-3 gap-y-1 text-[11px] text-slate-400">
                            <span>{getOutboxEventTypeLabel(item.eventType)}</span>
                            <span>·</span>
                            <span
                              title={formatDateTimeVN(item.createdAt)}
                              className="tabular-nums"
                            >
                              {formatRelativeTimeVN(item.createdAt)} (
                              {formatDateTimeVN(item.createdAt)})
                            </span>
                          </div>
                        </div>
                      </div>

                      <div className="flex shrink-0 items-center gap-1.5 sm:pl-3">
                        {!item.isRead && (
                          <Button
                            variant="ghost"
                            size="sm"
                            disabled={markingId === item.id}
                            onClick={(e) => void handleMarkSingleRead(e, item)}
                            title="Đánh dấu đã đọc"
                          >
                            {markingId === item.id ? (
                              <Loader2 className="h-3.5 w-3.5 animate-spin" />
                            ) : (
                              <Check className="h-3.5 w-3.5" />
                            )}
                            <span>Đã đọc</span>
                          </Button>
                        )}

                        {item.actionUrl && (
                          <Button
                            variant="secondary"
                            size="sm"
                            onClick={(e) => {
                              e.stopPropagation();
                              void handleOpenItem(item);
                            }}
                          >
                            <span>Xem hồ sơ</span>
                            <ArrowUpRight className="h-3.5 w-3.5" />
                          </Button>
                        )}
                      </div>
                    </div>
                  );
                })}
              </div>

              {/* Pagination */}
              <div className="flex flex-col gap-3 border-t border-slate-200/80 px-5 py-3 text-xs text-slate-600 sm:flex-row sm:items-center sm:justify-between">
                <div className="whitespace-nowrap">
                  Hiển thị{' '}
                  <strong className="font-medium text-slate-900 tabular-nums">
                    {startItem}–{endItem}
                  </strong>{' '}
                  trong tổng số{' '}
                  <strong className="font-medium text-slate-900 tabular-nums">
                    {totalItems}
                  </strong>{' '}
                  thông báo
                </div>

                <div className="flex items-center gap-1">
                  <Button
                    variant="secondary"
                    size="sm"
                    disabled={page <= 1}
                    onClick={() => setPage((p) => Math.max(1, p - 1))}
                  >
                    <ChevronLeft className="h-3.5 w-3.5" />
                    <span>Trước</span>
                  </Button>
                  <span className="px-2 text-xs font-medium text-slate-700 whitespace-nowrap tabular-nums">
                    Trang {page} / {totalPages}
                  </span>
                  <Button
                    variant="secondary"
                    size="sm"
                    disabled={page >= totalPages}
                    onClick={() => setPage((p) => Math.min(totalPages, p + 1))}
                  >
                    <span>Sau</span>
                    <ChevronRight className="h-3.5 w-3.5" />
                  </Button>
                </div>
              </div>
            </>
          )}
        </CardContent>
      </Card>
    </div>
  );
};
