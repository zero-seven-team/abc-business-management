import React, { useCallback, useEffect, useState } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import axios from 'axios';
import {
  CheckCircle2,
  ChevronLeft,
  ChevronRight,
  ClipboardCheck,
  ExternalLink,
  Loader2,
  RefreshCw,
  RotateCcw,
  Search,
  XCircle,
} from 'lucide-react';
import { Button } from '@/components/ui/button';
import { Card, CardContent } from '@/components/ui/card';
import { Badge } from '@/components/ui/badge';
import { Alert } from '@/components/ui/alert';
import { Input } from '@/components/ui/input';
import { Select } from '@/components/ui/select';
import { ApprovalDecisionModal } from '@/components/approvals/ApprovalDecisionModal';
import { getPendingApprovals } from '@/services/approvalService';
import { extractProblemDetails } from '@/services/apiClient';
import {
  DOCUMENT_TYPE_LABELS,
  getDocumentTypeLabel,
  resolveDocumentActionUrl,
  type PendingApprovalItem,
  type WorkflowDecision,
} from '@/types/workflow';
import {
  formatCurrencyVND,
  formatDateTimeVN,
  stripEmployeeCodePrefix,
} from '@/lib/utils';

export const ApprovalsInboxPage: React.FC = () => {
  const navigate = useNavigate();

  const [items, setItems] = useState<PendingApprovalItem[]>([]);
  const [page, setPage] = useState(1);
  const [pageSize] = useState(10);
  const [totalItems, setTotalItems] = useState(0);
  const [totalPages, setTotalPages] = useState(1);

  const [searchInput, setSearchInput] = useState('');
  const [debouncedSearch, setDebouncedSearch] = useState('');
  const [documentTypeCode, setDocumentTypeCode] = useState('');

  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [reloadTick, setReloadTick] = useState(0);

  const [toast, setToast] = useState<{
    variant: 'success' | 'danger';
    message: string;
  } | null>(null);

  const [activeDecision, setActiveDecision] = useState<{
    item: PendingApprovalItem;
    decision: WorkflowDecision;
  } | null>(null);

  useEffect(() => {
    const timer = window.setTimeout(() => {
      setDebouncedSearch(searchInput.trim());
      setPage(1);
    }, 300);
    return () => window.clearTimeout(timer);
  }, [searchInput]);

  const fetchPending = useCallback(
    async (signal?: AbortSignal) => {
      setLoading(true);
      setError(null);
      try {
        const res = await getPendingApprovals(
          {
            documentTypeCode: documentTypeCode || undefined,
            search: debouncedSearch || undefined,
            page,
            pageSize,
          },
          signal
        );
        setItems(res.items);
        setTotalItems(res.totalItems);
        setTotalPages(Math.max(1, res.totalPages));
      } catch (err) {
        if (axios.isCancel(err)) return;
        const problem = extractProblemDetails(err);
        setError(problem.detail || problem.title);
      } finally {
        if (!signal?.aborted) {
          setLoading(false);
        }
      }
    },
    [documentTypeCode, debouncedSearch, page, pageSize]
  );

  useEffect(() => {
    const controller = new AbortController();
    void fetchPending(controller.signal);
    return () => controller.abort();
  }, [fetchPending, reloadTick]);

  const showToast = (variant: 'success' | 'danger', message: string) => {
    setToast({ variant, message });
    window.setTimeout(() => {
      setToast((current) => (current?.message === message ? null : current));
    }, 5000);
  };

  const resolveDetailPath = (item: PendingApprovalItem): string =>
    resolveDocumentActionUrl(item.documentTypeCode, item.documentId);

  const startItem = totalItems === 0 ? 0 : (page - 1) * pageSize + 1;
  const endItem = Math.min(page * pageSize, totalItems);

  return (
    <div className="space-y-4">
      {/* Header */}
      <div className="flex flex-col gap-3 sm:flex-row sm:items-center sm:justify-between">
        <div className="flex flex-wrap items-baseline gap-2.5">
          <h1 className="text-xl font-semibold leading-snug text-slate-900 whitespace-nowrap">
            Chờ tôi duyệt
          </h1>
          {!loading && (
            <span
              className="text-xs text-slate-500 whitespace-nowrap"
              data-testid="approvals-pending-count"
            >
              <span className="font-mono font-medium tabular-nums text-slate-700">
                {totalItems}
              </span>{' '}
              hồ sơ
            </span>
          )}
        </div>

        <Button
          variant="secondary"
          size="sm"
          onClick={() => setReloadTick((prev) => prev + 1)}
          disabled={loading}
          className="shrink-0"
        >
          <RefreshCw
            className={`h-3.5 w-3.5 ${loading ? 'animate-spin' : ''}`}
          />
          <span>Làm mới</span>
        </Button>
      </div>

      {toast && <Alert variant={toast.variant}>{toast.message}</Alert>}

      {error && (
        <Alert variant="danger" title="Không tải được danh sách chờ duyệt">
          {error}
        </Alert>
      )}

      <Card>
        {/* Filter Toolbar */}
        <div className="flex flex-col gap-2.5 border-b border-slate-200/80 px-4 py-3 sm:flex-row sm:items-center sm:justify-between">
          <div className="relative flex-1 sm:max-w-sm">
            <Search
              className="pointer-events-none absolute left-3 top-1/2 h-4 w-4 -translate-y-1/2 text-slate-400"
              strokeWidth={1.65}
            />
            <Input
              type="search"
              value={searchInput}
              onChange={(e) => setSearchInput(e.target.value)}
              placeholder="Tìm mã hoặc tên hồ sơ, người gửi..."
              className="h-9 pl-9 text-xs"
            />
          </div>

          <div className="flex items-center gap-2.5">
            <Select
              value={documentTypeCode}
              onChange={(e) => {
                setDocumentTypeCode(e.target.value);
                setPage(1);
              }}
              aria-label="Lọc theo loại hồ sơ"
              wrapperClassName="w-48"
              className="h-9 py-1.5 text-xs"
            >
              <option value="">Tất cả loại hồ sơ</option>
              {Object.entries(DOCUMENT_TYPE_LABELS).map(([code, label]) => (
                <option key={code} value={code}>
                  {label}
                </option>
              ))}
            </Select>
          </div>
        </div>

        {/* Table */}
        <CardContent className="p-0">
          {loading ? (
            <div className="flex items-center justify-center gap-2 py-14 text-xs text-slate-500">
              <Loader2 className="h-4 w-4 animate-spin text-[#1D4ED8]" />
              <span>Đang tải hồ sơ chờ phê duyệt…</span>
            </div>
          ) : items.length === 0 ? (
            <div className="space-y-2 py-14 text-center">
              <ClipboardCheck
                className="mx-auto h-8 w-8 text-slate-300"
                strokeWidth={1.5}
              />
              <div className="text-xs font-medium text-slate-700">
                Hiện không có hồ sơ nào đang chờ bạn phê duyệt.
              </div>
              <div className="text-[11px] text-slate-500">
                Các hồ sơ được phân công đúng lượt cho tài khoản của bạn sẽ xuất
                hiện tại đây.
              </div>
            </div>
          ) : (
            <div className="overflow-x-auto">
              <table className="w-full border-collapse text-left">
                <thead>
                  <tr className="border-b border-slate-200/80 bg-[#F8FAFC] text-xs font-medium text-slate-500">
                    <th className="py-2.5 pl-4 pr-2 whitespace-nowrap">
                      Mã hồ sơ
                    </th>
                    <th className="py-2.5 px-2">Tên hồ sơ &amp; Khách hàng</th>
                    <th className="py-2.5 px-2 whitespace-nowrap">
                      Bước hiện tại
                    </th>
                    <th className="py-2.5 px-2 whitespace-nowrap">
                      Người gửi &amp; Thời gian
                    </th>
                    <th className="py-2.5 px-2 text-right whitespace-nowrap">
                      Giá trị / Quy mô
                    </th>
                    <th className="py-2.5 pl-2 pr-4 text-right whitespace-nowrap">
                      Thao tác
                    </th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-slate-200/70 text-xs">
                  {items.map((item) => {
                    const detailPath = resolveDetailPath(item);
                    return (
                      <tr
                        key={item.stepInstanceId}
                        data-testid={`pending-approval-row-${item.documentCode}`}
                        className="transition-colors hover:bg-slate-50/90"
                      >
                        <td className="py-3 pl-4 pr-2 align-top whitespace-nowrap">
                          <Link
                            to={detailPath}
                            className="font-mono text-xs font-medium text-[#1D4ED8] hover:underline"
                          >
                            {item.documentCode}
                          </Link>
                          <div className="mt-1 text-[10.5px] text-slate-500">
                            {getDocumentTypeLabel(item.documentTypeCode)}
                          </div>
                        </td>

                        <td className="max-w-[230px] py-3 px-2 align-top">
                          <Link
                            to={detailPath}
                            className="block truncate font-medium text-slate-900 hover:text-[#1D4ED8]"
                            title={item.documentTitle}
                          >
                            {item.documentTitle}
                          </Link>
                          {item.customerName && (
                            <div
                              className="mt-0.5 truncate text-[11px] text-slate-500"
                              title={item.customerName}
                            >
                              {item.customerName}
                            </div>
                          )}
                        </td>

                        <td className="max-w-[145px] py-3 px-2 align-top">
                          <Badge variant="Submitted">
                            Bước {item.stepOrder}/{item.totalSteps}
                          </Badge>
                          <div
                            className="mt-1 text-[11px] leading-snug text-slate-600"
                            title={item.stepName}
                          >
                            {item.stepName}
                          </div>
                        </td>

                        <td className="py-3 px-2 align-top whitespace-nowrap">
                          <div
                            className="max-w-[145px] truncate text-xs text-slate-800"
                            title={item.submittedByName}
                          >
                            {stripEmployeeCodePrefix(item.submittedByName)}
                          </div>
                          <div className="mt-0.5 font-mono text-[10.5px] text-slate-500 tabular-nums">
                            {formatDateTimeVN(item.submittedAt)}
                          </div>
                        </td>

                        <td className="py-3 px-2 text-right align-top text-xs font-medium text-slate-900 tabular-nums whitespace-nowrap">
                          {item.contractValue != null ? (
                            <span className="font-mono">
                              {formatCurrencyVND(item.contractValue)}
                            </span>
                          ) : item.valueSummaryLabel ? (
                            <span className="text-slate-700">
                              {item.valueSummaryLabel}
                            </span>
                          ) : (
                            '—'
                          )}
                        </td>

                        <td className="py-3 pl-2 pr-4 align-top whitespace-nowrap">
                          <div className="flex items-center justify-end gap-1">
                            <Button
                              variant="secondary"
                              size="sm"
                              className="px-2"
                              onClick={() => navigate(detailPath)}
                              title="Xem chi tiết hồ sơ"
                            >
                              <ExternalLink className="h-3.5 w-3.5" />
                              <span>Xem</span>
                            </Button>
                            <Button
                              size="sm"
                              className="bg-[#16A34A] px-2 hover:bg-emerald-700"
                              onClick={() =>
                                setActiveDecision({
                                  item,
                                  decision: 'Approve',
                                })
                              }
                              title="Phê duyệt bước này"
                              data-testid={`btn-quick-approve-${item.documentCode}`}
                            >
                              <CheckCircle2 className="h-3.5 w-3.5" />
                              <span>Duyệt</span>
                            </Button>
                            <Button
                              variant="secondary"
                              size="sm"
                              className="border-amber-200 px-2 text-amber-700 hover:bg-amber-50 hover:text-amber-800"
                              onClick={() =>
                                setActiveDecision({
                                  item,
                                  decision: 'RequestRevision',
                                })
                              }
                              title="Yêu cầu chỉnh sửa"
                            >
                              <RotateCcw className="h-3.5 w-3.5" />
                            </Button>
                            <Button
                              variant="secondary"
                              size="sm"
                              className="border-red-200 px-2 text-[#DC2626] hover:bg-red-50 hover:text-red-700"
                              onClick={() =>
                                setActiveDecision({
                                  item,
                                  decision: 'Reject',
                                })
                              }
                              title="Từ chối"
                            >
                              <XCircle className="h-3.5 w-3.5" />
                            </Button>
                          </div>
                        </td>
                      </tr>
                    );
                  })}
                </tbody>
              </table>
            </div>
          )}

          {/* Pagination */}
          {totalItems > 0 && (
            <div className="flex flex-col gap-2 border-t border-slate-200/80 px-4 py-3 text-xs text-slate-500 sm:flex-row sm:items-center sm:justify-between">
              <div className="tabular-nums">
                Hiển thị <strong className="text-slate-800">{startItem}</strong>
                –<strong className="text-slate-800">{endItem}</strong> trong{' '}
                <strong className="text-slate-800">{totalItems}</strong> hồ sơ
              </div>

              <div className="flex items-center gap-1.5">
                <Button
                  variant="secondary"
                  size="sm"
                  disabled={page <= 1}
                  onClick={() => setPage((p) => Math.max(1, p - 1))}
                >
                  <ChevronLeft className="h-3.5 w-3.5" />
                  <span>Trước</span>
                </Button>
                <span className="px-2 font-mono text-xs text-slate-700 tabular-nums">
                  {page}/{totalPages}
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
          )}
        </CardContent>
      </Card>

      {activeDecision && (
        <ApprovalDecisionModal
          open={Boolean(activeDecision)}
          decision={activeDecision.decision}
          instanceId={activeDecision.item.workflowInstanceId}
          stepInstanceId={activeDecision.item.stepInstanceId}
          stepOrder={activeDecision.item.stepOrder}
          stepName={activeDecision.item.stepName}
          documentTypeCode={activeDecision.item.documentTypeCode}
          documentCode={activeDecision.item.documentCode}
          documentTitle={activeDecision.item.documentTitle}
          customerName={activeDecision.item.customerName}
          documentValue={activeDecision.item.contractValue}
          valueSummaryLabel={activeDecision.item.valueSummaryLabel}
          expectedVersion={activeDecision.item.instanceVersion}
          onClose={() => setActiveDecision(null)}
          onConflictReload={() => setReloadTick((prev) => prev + 1)}
          onSuccess={() => {
            const actionLabel =
              activeDecision.decision === 'Approve'
                ? 'phê duyệt'
                : activeDecision.decision === 'Reject'
                ? 'từ chối'
                : 'yêu cầu chỉnh sửa';
            showToast(
              'success',
              `Đã ${actionLabel} hồ sơ ${activeDecision.item.documentCode} tại Bước ${activeDecision.item.stepOrder}.`
            );
            setActiveDecision(null);
            setReloadTick((prev) => prev + 1);
          }}
        />
      )}
    </div>
  );
};
