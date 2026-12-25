import React, { useEffect, useState } from 'react';
import axios from 'axios';
import {
  Activity,
  AlertCircle,
  CalendarCheck2,
  CheckCircle2,
  ChevronLeft,
  ChevronRight,
  Clock,
  Loader2,
  Play,
  RefreshCw,
  RotateCcw,
  X,
} from 'lucide-react';
import { Button } from '@/components/ui/button';
import { Card, CardContent } from '@/components/ui/card';
import { Alert } from '@/components/ui/alert';
import { Select } from '@/components/ui/select';
import {
  getOutboxEvents,
  processOutboxNow,
  retryOutboxEvent,
  runContractLifecycleJob,
  runDocumentLifecycleJob,
} from '@/services/outboxAdminService';
import { extractProblemDetails } from '@/services/apiClient';
import {
  OUTBOX_EVENT_TYPE_LABELS,
  OUTBOX_STATUS_LABELS,
  canRetryOutboxEvent,
  formatDocumentLifecycleSummary,
  getOutboxAggregateTypeLabel,
  getOutboxEventTypeLabel,
  getOutboxStatusLabel,
  type OutboxEventItem,
  type OutboxEventStatus,
  type OutboxSummary,
} from '@/types/outbox';
import { cn, formatDateTimeVN, formatDateVN } from '@/lib/utils';

const PAGE_SIZE = 20;

const INITIAL_SUMMARY: OutboxSummary = {
  pendingCount: 0,
  processingCount: 0,
  processedCount: 0,
  failedCount: 0,
};

function getStatusBadgeClasses(status: string): string {
  switch (status) {
    case 'Pending':
      return 'bg-amber-50 text-amber-800 ring-1 ring-inset ring-amber-200/80';
    case 'Processing':
      return 'bg-sky-50 text-sky-800 ring-1 ring-inset ring-sky-200/80';
    case 'Processed':
      return 'bg-emerald-50 text-emerald-800 ring-1 ring-inset ring-emerald-200/80';
    case 'Failed':
      return 'bg-red-50 text-red-700 ring-1 ring-inset ring-red-200/80';
    default:
      return 'bg-slate-100 text-slate-700 ring-1 ring-inset ring-slate-200/80';
  }
}

export const OutboxAdminPage: React.FC = () => {
  const [events, setEvents] = useState<OutboxEventItem[]>([]);
  const [summary, setSummary] = useState<OutboxSummary>(INITIAL_SUMMARY);
  const [page, setPage] = useState(1);
  const [totalItems, setTotalItems] = useState(0);
  const [totalPages, setTotalPages] = useState(1);

  const [statusFilter, setStatusFilter] = useState('');
  const [eventTypeFilter, setEventTypeFilter] = useState('');

  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [reloadTick, setReloadTick] = useState(0);

  const [processingBatch, setProcessingBatch] = useState(false);
  const [runningLifecycle, setRunningLifecycle] = useState(false);
  const [retryingId, setRetryingId] = useState<string | null>(null);

  const [banner, setBanner] = useState<{
    variant: 'success' | 'info' | 'warning' | 'danger';
    title: string;
    message: string;
  } | null>(null);

  const [errorModalEvent, setErrorModalEvent] =
    useState<OutboxEventItem | null>(null);

  useEffect(() => {
    const controller = new AbortController();
    setLoading(true);
    setError(null);

    getOutboxEvents(
      {
        status: statusFilter || undefined,
        eventType: eventTypeFilter || undefined,
        page,
        pageSize: PAGE_SIZE,
      },
      controller.signal
    )
      .then((res) => {
        setEvents(res.items);
        setSummary(res.summary);
        setTotalItems(res.totalItems);
        setTotalPages(Math.max(1, res.totalPages));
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
  }, [statusFilter, eventTypeFilter, page, reloadTick]);

  const handleProcessNow = async () => {
    if (processingBatch) return;
    setProcessingBatch(true);
    setBanner(null);
    try {
      const res = await processOutboxNow();
      setBanner({
        variant: res.failedCount > 0 ? 'warning' : 'success',
        title: 'Đã xử lý hàng đợi sự kiện',
        message: `Đã tiếp nhận ${res.claimedCount} sự kiện: ${res.processedCount} hoàn tất, ${res.retriedCount} hẹn thử lại, ${res.failedCount} thất bại (${formatDateTimeVN(res.executedAtUtc)}).`,
      });
      setReloadTick((t) => t + 1);
    } catch (err) {
      const problem = extractProblemDetails(err);
      setBanner({
        variant: 'danger',
        title: 'Không thể xử lý hàng đợi sự kiện',
        message: problem.detail || problem.title,
      });
    } finally {
      setProcessingBatch(false);
    }
  };

  const handleRunLifecycleJob = async () => {
    if (runningLifecycle) return;
    setRunningLifecycle(true);
    setBanner(null);
    try {
      const res = await runDocumentLifecycleJob();
      if (!res.lockAcquired) {
        setBanner({
          variant: 'info',
          title: 'Tác vụ đang chạy ở tiến trình khác',
          message:
            'Hệ thống đang thực thi phiên kiểm tra vòng đời và cảnh báo hết hạn khác. Vui lòng thử lại sau ít giây.',
        });
      } else {
        setBanner({
          variant: 'success',
          title: `Đã kiểm tra vòng đời & cảnh báo ngày ${formatDateVN(res.evaluatedDate)}`,
          message: formatDocumentLifecycleSummary(res),
        });
      }
      setReloadTick((t) => t + 1);
    } catch (err) {
      const problem = extractProblemDetails(err);
      if (problem.status === 404 && !problem.errorCode) {
        try {
          const legacyRes = await runContractLifecycleJob();
          setBanner({
            variant: 'success',
            title: `Đã đối soát hiệu lực hợp đồng ngày ${formatDateVN(legacyRes.evaluatedDate)}`,
            message: `Kích hoạt ${legacyRes.activatedCount} hợp đồng; chuyển hết hiệu lực ${legacyRes.expiredCount} hợp đồng.`,
          });
          setReloadTick((t) => t + 1);
          return;
        } catch (fallbackErr) {
          const fallbackProblem = extractProblemDetails(fallbackErr);
          setBanner({
            variant: 'danger',
            title: 'Không thể chạy kiểm tra vòng đời hồ sơ',
            message: fallbackProblem.detail || fallbackProblem.title,
          });
          return;
        }
      }
      setBanner({
        variant: 'danger',
        title: 'Không thể chạy kiểm tra vòng đời & cảnh báo hết hạn',
        message: problem.detail || problem.title,
      });
    } finally {
      setRunningLifecycle(false);
    }
  };

  const handleRetryEvent = async (item: OutboxEventItem) => {
    if (retryingId) return;
    setRetryingId(item.id);
    setBanner(null);
    try {
      await retryOutboxEvent(item.id);
      setBanner({
        variant: 'success',
        title: 'Đã đưa sự kiện trở lại hàng đợi xử lý',
        message: `Sự kiện "${getOutboxEventTypeLabel(item.eventType)}" đã được đặt lại trạng thái Đang chờ xử lý để hệ thống gửi lại.`,
      });
      setReloadTick((t) => t + 1);
    } catch (err) {
      const problem = extractProblemDetails(err);
      setBanner({
        variant: 'danger',
        title: 'Không thể thử gửi lại sự kiện',
        message: problem.detail || problem.title,
      });
    } finally {
      setRetryingId(null);
    }
  };

  const toggleStatusCard = (statusKey: OutboxEventStatus) => {
    setStatusFilter((prev) => (prev === statusKey ? '' : statusKey));
    setPage(1);
  };

  const hasFilters = Boolean(statusFilter || eventTypeFilter);
  const startItem = totalItems === 0 ? 0 : (page - 1) * PAGE_SIZE + 1;
  const endItem = Math.min(page * PAGE_SIZE, totalItems);

  const summaryCards: {
    key: OutboxEventStatus;
    label: string;
    count: number;
    icon: React.ReactNode;
    accentClass: string;
    activeRing: string;
  }[] = [
    {
      key: 'Pending',
      label: OUTBOX_STATUS_LABELS.Pending,
      count: summary.pendingCount,
      icon: <Clock className="h-4 w-4" strokeWidth={1.75} />,
      accentClass: 'bg-amber-50 text-[#D97706]',
      activeRing: 'ring-2 ring-amber-400 border-amber-300',
    },
    {
      key: 'Processing',
      label: OUTBOX_STATUS_LABELS.Processing,
      count: summary.processingCount,
      icon: <Activity className="h-4 w-4" strokeWidth={1.75} />,
      accentClass: 'bg-sky-50 text-[#0284C7]',
      activeRing: 'ring-2 ring-sky-400 border-sky-300',
    },
    {
      key: 'Processed',
      label: OUTBOX_STATUS_LABELS.Processed,
      count: summary.processedCount,
      icon: <CheckCircle2 className="h-4 w-4" strokeWidth={1.75} />,
      accentClass: 'bg-emerald-50 text-[#16A34A]',
      activeRing: 'ring-2 ring-emerald-400 border-emerald-300',
    },
    {
      key: 'Failed',
      label: OUTBOX_STATUS_LABELS.Failed,
      count: summary.failedCount,
      icon: <AlertCircle className="h-4 w-4" strokeWidth={1.75} />,
      accentClass: 'bg-red-50 text-[#DC2626]',
      activeRing: 'ring-2 ring-red-400 border-red-300',
    },
  ];

  return (
    <div className="space-y-4">
      {/* Page Header & Actions */}
      <div className="flex flex-col gap-3 lg:flex-row lg:items-center lg:justify-between">
        <div>
          <h1 className="text-xl font-semibold leading-snug text-slate-900">
            Giám sát sự kiện &amp; Tác vụ tự động
          </h1>
          <p className="mt-0.5 text-xs text-slate-500">
            Theo dõi hàng đợi gửi thông báo nội bộ, đối soát hiệu lực hợp đồng/bảng giá và cảnh báo sắp hết hạn
          </p>
        </div>

        <div className="flex flex-wrap items-center gap-2">
          <Button
            variant="secondary"
            size="sm"
            data-testid="btn-run-lifecycle-job"
            disabled={runningLifecycle}
            onClick={() => void handleRunLifecycleJob()}
          >
            {runningLifecycle ? (
              <Loader2 className="h-3.5 w-3.5 animate-spin" />
            ) : (
              <CalendarCheck2 className="h-3.5 w-3.5" />
            )}
            <span>Kiểm tra vòng đời &amp; cảnh báo hết hạn</span>
          </Button>

          <Button
            size="sm"
            data-testid="btn-process-outbox-now"
            disabled={processingBatch}
            onClick={() => void handleProcessNow()}
          >
            {processingBatch ? (
              <Loader2 className="h-3.5 w-3.5 animate-spin" />
            ) : (
              <Play className="h-3.5 w-3.5" />
            )}
            <span>Xử lý hàng đợi ngay</span>
          </Button>
        </div>
      </div>

      {banner && (
        <Alert variant={banner.variant} title={banner.title}>
          <div className="flex items-start justify-between gap-4">
            <span>{banner.message}</span>
            <button
              type="button"
              onClick={() => setBanner(null)}
              aria-label="Đóng thông báo"
              className="cursor-pointer rounded p-0.5 hover:bg-black/5"
            >
              <X className="h-4 w-4" />
            </button>
          </div>
        </Alert>
      )}

      {/* 4 Summary Cards */}
      <div className="grid grid-cols-2 gap-3 lg:grid-cols-4">
        {summaryCards.map((card) => {
          const isSelected = statusFilter === card.key;
          return (
            <button
              key={card.key}
              type="button"
              onClick={() => toggleStatusCard(card.key)}
              className={cn(
                'flex cursor-pointer items-center justify-between gap-3 rounded-xl border border-slate-200/90 bg-white px-4 py-3 text-left transition-all hover:border-slate-300',
                isSelected && card.activeRing
              )}
            >
              <div className="min-w-0">
                <div className="text-xs font-medium text-slate-500 whitespace-nowrap">
                  {card.label}
                </div>
                <div className="mt-1 text-2xl font-semibold leading-none text-slate-900 tabular-nums">
                  {card.count}
                </div>
              </div>
              <div
                className={cn(
                  'flex h-9 w-9 shrink-0 items-center justify-center rounded-lg',
                  card.accentClass
                )}
              >
                {card.icon}
              </div>
            </button>
          );
        })}
      </div>

      {/* Events Table Card */}
      <Card>
        <div className="flex flex-col gap-2.5 border-b border-slate-200/80 px-4 py-3 sm:flex-row sm:items-center sm:justify-between">
          <div className="flex flex-wrap items-center gap-2.5">
            <Select
              aria-label="Lọc theo trạng thái sự kiện"
              value={statusFilter}
              onChange={(e) => {
                setStatusFilter(e.target.value);
                setPage(1);
              }}
              wrapperClassName="w-full sm:w-44 shrink-0"
              className="h-9 text-xs"
            >
              <option value="">Tất cả trạng thái</option>
              {(
                Object.entries(OUTBOX_STATUS_LABELS) as [
                  OutboxEventStatus,
                  string,
                ][]
              ).map(([key, label]) => (
                <option key={key} value={key}>
                  {label}
                </option>
              ))}
            </Select>

            <Select
              aria-label="Lọc theo loại sự kiện"
              value={eventTypeFilter}
              onChange={(e) => {
                setEventTypeFilter(e.target.value);
                setPage(1);
              }}
              wrapperClassName="w-full sm:w-60 shrink-0"
              className="h-9 text-xs"
            >
              <option value="">Tất cả loại sự kiện</option>
              {Object.entries(OUTBOX_EVENT_TYPE_LABELS).map(([key, label]) => (
                <option key={key} value={key}>
                  {label}
                </option>
              ))}
            </Select>

            {hasFilters && (
              <Button
                variant="ghost"
                size="sm"
                onClick={() => {
                  setStatusFilter('');
                  setEventTypeFilter('');
                  setPage(1);
                }}
              >
                <X className="h-3.5 w-3.5" />
                <span>Xóa bộ lọc</span>
              </Button>
            )}
          </div>

          <Button
            variant="ghost"
            size="sm"
            disabled={loading}
            onClick={() => setReloadTick((t) => t + 1)}
          >
            <RefreshCw
              className={cn('h-3.5 w-3.5', loading && 'animate-spin')}
            />
            <span>Làm mới</span>
          </Button>
        </div>

        <CardContent className="p-0">
          {error ? (
            <div className="p-5">
              <Alert variant="danger" title="Không tải được danh sách sự kiện">
                {error}
              </Alert>
            </div>
          ) : loading ? (
            <div className="flex items-center justify-center gap-2 py-12 text-xs text-slate-500">
              <Loader2 className="h-4 w-4 animate-spin text-[#1D4ED8]" />
              <span>Đang tải danh sách sự kiện…</span>
            </div>
          ) : events.length === 0 ? (
            <div className="space-y-1.5 py-14 text-center">
              <Activity
                className="mx-auto h-8 w-8 text-slate-300"
                strokeWidth={1.5}
              />
              <div className="text-sm font-medium text-slate-700">
                Chưa có sự kiện phù hợp
              </div>
              <p className="text-xs text-slate-500">
                Các sự kiện gửi duyệt, phê duyệt hoặc cập nhật hiệu lực hợp đồng sẽ hiển thị tại đây.
              </p>
            </div>
          ) : (
            <>
              <div className="overflow-x-auto">
                <table className="w-full border-collapse text-left">
                  <thead>
                    <tr className="border-b border-slate-200/80 bg-[#F8FAFC] text-xs font-medium text-slate-500">
                      <th className="py-2.5 pl-5 pr-3">Loại sự kiện</th>
                      <th className="py-2.5 px-3 whitespace-nowrap">
                        Trạng thái
                      </th>
                      <th className="py-2.5 px-3 text-center whitespace-nowrap">
                        Lượt thử
                      </th>
                      <th className="py-2.5 px-3 whitespace-nowrap">
                        Thời điểm tạo / Xử lý
                      </th>
                      <th className="py-2.5 px-3">Ghi chú lỗi</th>
                      <th className="py-2.5 pl-3 pr-5 text-right whitespace-nowrap">
                        Thao tác
                      </th>
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-slate-200/70 text-xs">
                    {events.map((item) => {
                      const retryAllowed = canRetryOutboxEvent(
                        item.status,
                        item.retryCount
                      );
                      return (
                        <tr
                          key={item.id}
                          className="transition-colors hover:bg-slate-50/90"
                        >
                          <td className="py-2.5 pl-5 pr-3">
                            <div className="font-medium text-slate-900">
                              {getOutboxEventTypeLabel(item.eventType)}
                            </div>
                            <div className="mt-0.5 text-[11px] text-slate-500">
                              {getOutboxAggregateTypeLabel(item.aggregateType)}
                            </div>
                          </td>

                          <td className="py-2.5 px-3 whitespace-nowrap">
                            <span
                              className={cn(
                                'inline-flex items-center rounded-md px-2 py-0.5 text-[11px] font-medium whitespace-nowrap',
                                getStatusBadgeClasses(item.status)
                              )}
                            >
                              {getOutboxStatusLabel(item.status)}
                            </span>
                          </td>

                          <td className="py-2.5 px-3 text-center font-mono text-[11.5px] text-slate-700 tabular-nums whitespace-nowrap">
                            {item.retryCount} / {item.maxRetries}
                          </td>

                          <td className="py-2.5 px-3 whitespace-nowrap">
                            <div className="font-mono text-[11px] text-slate-700 tabular-nums">
                              {formatDateTimeVN(item.createdAt)}
                            </div>
                            <div className="mt-0.5 text-[11px] text-slate-500 tabular-nums">
                              {item.processedAt
                                ? `Xong: ${formatDateTimeVN(item.processedAt)}`
                                : item.status === 'Pending'
                                  ? `Thử tiếp: ${formatDateTimeVN(item.nextAttemptAt)}`
                                  : 'Chưa hoàn tất'}
                            </div>
                          </td>

                          <td className="py-2.5 px-3 max-w-[240px]">
                            {item.lastError ? (
                              <div className="flex items-center gap-1.5">
                                <span
                                  title={item.lastError}
                                  className="truncate text-red-700"
                                >
                                  {item.lastError}
                                </span>
                                <button
                                  type="button"
                                  onClick={() => setErrorModalEvent(item)}
                                  className="shrink-0 cursor-pointer text-[11px] font-medium text-[#1D4ED8] hover:underline whitespace-nowrap"
                                >
                                  Chi tiết
                                </button>
                              </div>
                            ) : (
                              <span className="text-slate-400">—</span>
                            )}
                          </td>

                          <td className="py-2.5 pl-3 pr-5 text-right whitespace-nowrap">
                            {retryAllowed ? (
                              <Button
                                variant="secondary"
                                size="sm"
                                disabled={retryingId === item.id}
                                onClick={() => void handleRetryEvent(item)}
                              >
                                {retryingId === item.id ? (
                                  <Loader2 className="h-3.5 w-3.5 animate-spin" />
                                ) : (
                                  <RotateCcw className="h-3.5 w-3.5" />
                                )}
                                <span>Thử gửi lại</span>
                              </Button>
                            ) : (
                              <span className="text-[11px] text-slate-400">
                                {item.status === 'Processed'
                                  ? 'Đã hoàn tất'
                                  : item.status === 'Pending'
                                    ? 'Chờ xử lý'
                                    : 'Đang xử lý'}
                              </span>
                            )}
                          </td>
                        </tr>
                      );
                    })}
                  </tbody>
                </table>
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
                  sự kiện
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

      {/* Modal Chi tiết lỗi sự kiện */}
      {errorModalEvent && (
        <div
          role="dialog"
          aria-modal="true"
          aria-labelledby="outbox-error-modal-title"
          className="fixed inset-0 z-50 flex items-center justify-center bg-slate-900/50 p-4 backdrop-blur-[1px]"
        >
          <div className="flex max-h-[85vh] w-full max-w-xl flex-col overflow-hidden rounded-xl border border-[#E2E8F0] bg-white shadow-xl">
            <div className="flex shrink-0 items-start justify-between gap-3 border-b border-[#E2E8F0] px-6 py-4">
              <div>
                <h2
                  id="outbox-error-modal-title"
                  className="text-base font-semibold text-slate-900"
                >
                  Chi tiết lỗi gửi sự kiện
                </h2>
                <p className="mt-0.5 text-xs text-slate-500">
                  {getOutboxEventTypeLabel(errorModalEvent.eventType)} ·{' '}
                  {getOutboxStatusLabel(errorModalEvent.status)} (
                  {errorModalEvent.retryCount}/{errorModalEvent.maxRetries} lượt thử)
                </p>
              </div>
              <button
                type="button"
                aria-label="Đóng"
                onClick={() => setErrorModalEvent(null)}
                className="cursor-pointer rounded-md p-1 text-slate-400 hover:bg-slate-100 hover:text-slate-700"
              >
                <X className="h-4 w-4" />
              </button>
            </div>

            <div className="flex-1 overflow-y-auto p-6 space-y-3 text-xs">
              <div className="rounded-lg border border-red-200 bg-red-50/70 p-3.5 text-red-900 leading-relaxed whitespace-pre-wrap break-words">
                {errorModalEvent.lastError}
              </div>
              <div className="grid grid-cols-2 gap-3 rounded-lg border border-slate-200 bg-[#F8FAFC] p-3.5">
                <div>
                  <div className="text-slate-500">Thời điểm tạo</div>
                  <div className="mt-0.5 font-medium text-slate-800 tabular-nums">
                    {formatDateTimeVN(errorModalEvent.createdAt)}
                  </div>
                </div>
                <div>
                  <div className="text-slate-500">Lần thử tiếp theo</div>
                  <div className="mt-0.5 font-medium text-slate-800 tabular-nums">
                    {formatDateTimeVN(errorModalEvent.nextAttemptAt)}
                  </div>
                </div>
              </div>
            </div>

            <div className="flex shrink-0 items-center justify-end gap-2 border-t border-[#E2E8F0] px-6 py-3.5">
              {canRetryOutboxEvent(
                errorModalEvent.status,
                errorModalEvent.retryCount
              ) && (
                <Button
                  variant="secondary"
                  size="sm"
                  disabled={retryingId === errorModalEvent.id}
                  onClick={() => {
                    const target = errorModalEvent;
                    setErrorModalEvent(null);
                    void handleRetryEvent(target);
                  }}
                >
                  <RotateCcw className="h-3.5 w-3.5" />
                  <span>Thử gửi lại</span>
                </Button>
              )}
              <Button size="sm" onClick={() => setErrorModalEvent(null)}>
                Đóng
              </Button>
            </div>
          </div>
        </div>
      )}
    </div>
  );
};
