import React, { useEffect, useState } from 'react';
import axios from 'axios';
import { Link } from 'react-router-dom';
import {
  ArrowRight,
  ChevronDown,
  ChevronLeft,
  ChevronRight,
  ChevronUp,
  Code2,
  Eye,
  History,
  Loader2,
  Search,
  X,
} from 'lucide-react';
import { Button } from '@/components/ui/button';
import { Card, CardContent } from '@/components/ui/card';
import { Alert } from '@/components/ui/alert';
import { Input } from '@/components/ui/input';
import { Select } from '@/components/ui/select';
import { getAuditLogs } from '@/services/auditLogService';
import { extractProblemDetails } from '@/services/apiClient';
import {
  AUDIT_ACTION_LABELS,
  AUDIT_ENTITY_TYPE_LABELS,
  getAuditActionLabel,
  getAuditEntityLabel,
  getAuditStatusLabel,
  parseAuditDiffRows,
  type AuditLogItem,
} from '@/types/auditLog';
import { getRoleMetadata } from '@/types/auth';
import { cn, formatDateTimeVN, stripEmployeeCodePrefix } from '@/lib/utils';

function formatJsonPretty(raw?: string | null): string {
  if (!raw) return '— Không có dữ liệu —';
  try {
    return JSON.stringify(JSON.parse(raw), null, 2);
  } catch {
    return raw;
  }
}

function getActionBadgeStyle(action: string): string {
  switch (action) {
    case 'CREATE':
    case 'APPROVE':
    case 'ACTIVATE':
    case 'AUTO_ACTIVATE':
    case 'LOCK_PERIOD':
      return 'bg-emerald-50 text-emerald-800';
    case 'UPDATE':
    case 'CLONE':
    case 'CREATE_VERSION':
      return 'bg-blue-50 text-blue-700';
    case 'UPLOAD_ATTACHMENT':
    case 'APPROVE_STEP':
    case 'RETRY_OUTBOX':
    case 'RECONCILE':
      return 'bg-sky-50 text-sky-800';
    case 'DELETE':
    case 'DELETE_ATTACHMENT':
    case 'REJECT':
      return 'bg-red-50 text-red-700';
    case 'REQUEST_REVISION':
    case 'UNLOCK_PERIOD':
      return 'bg-rose-50 text-rose-700';
    case 'STATUS_CHANGE':
    case 'SUBMIT':
    case 'AUTO_EXPIRE':
    case 'REOPEN_DRAFT':
    case 'SUPERSEDE':
      return 'bg-amber-50 text-amber-800';
    case 'LOGIN':
      return 'bg-violet-50 text-violet-800';
    default:
      return 'bg-slate-100 text-slate-700';
  }
}

function renderStatusTransition(log: AuditLogItem) {
  if (log.action === 'LOGIN') {
    return (
      <span className="inline-flex items-center rounded-md bg-emerald-50 px-2 py-0.5 text-[11px] font-medium text-emerald-700">
        Thành công
      </span>
    );
  }

  const prev = log.previousStatus?.trim() || null;
  const next = log.newStatus?.trim() || null;

  if (!prev && !next) {
    return <span className="text-slate-400">—</span>;
  }

  if (prev && next && prev !== next) {
    return (
      <span className="inline-flex items-center gap-1 text-[11px]">
        <span className="text-slate-500">
          {getAuditStatusLabel(prev, log.entityType)}
        </span>
        <ArrowRight className="h-3 w-3 shrink-0 text-slate-400" />
        <span className="font-medium text-slate-900">
          {getAuditStatusLabel(next, log.entityType)}
        </span>
      </span>
    );
  }

  return (
    <span className="text-[11px] font-medium text-slate-800">
      {getAuditStatusLabel(next ?? prev, log.entityType)}
    </span>
  );
}

export const AuditLogsPage: React.FC = () => {
  const [logs, setLogs] = useState<AuditLogItem[]>([]);
  const [page, setPage] = useState(1);
  const [pageSize, setPageSize] = useState(20);
  const [totalItems, setTotalItems] = useState(0);
  const [totalPages, setTotalPages] = useState(1);

  const [entityType, setEntityType] = useState('');
  const [action, setAction] = useState('');
  const [fromDate, setFromDate] = useState('');
  const [toDate, setToDate] = useState('');
  const [searchInput, setSearchInput] = useState('');
  const [debouncedSearch, setDebouncedSearch] = useState('');

  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [selectedLog, setSelectedLog] = useState<AuditLogItem | null>(null);
  const [showRawJson, setShowRawJson] = useState(false);

  useEffect(() => {
    const timer = window.setTimeout(() => {
      setDebouncedSearch(searchInput.trim());
      setPage(1);
    }, 300);
    return () => window.clearTimeout(timer);
  }, [searchInput]);

  useEffect(() => {
    const controller = new AbortController();
    setLoading(true);
    setError(null);

    getAuditLogs(
      {
        entityType: entityType || undefined,
        action: action || undefined,
        fromDate: fromDate || undefined,
        toDate: toDate || undefined,
        search: debouncedSearch || undefined,
        page,
        pageSize,
      },
      controller.signal
    )
      .then((data) => {
        setLogs(data.items);
        setTotalItems(data.totalItems);
        setTotalPages(Math.max(1, data.totalPages));
      })
      .catch((err) => {
        if (axios.isCancel(err)) return;
        const problem = extractProblemDetails(err);
        setError(problem.detail || problem.title);
      })
      .finally(() => {
        if (!controller.signal.aborted) setLoading(false);
      });

    return () => controller.abort();
  }, [entityType, action, fromDate, toDate, debouncedSearch, page, pageSize]);

  const handleOpenDetail = (log: AuditLogItem) => {
    setSelectedLog(log);
    setShowRawJson(false);
  };

  const hasFilters = Boolean(
    entityType || action || fromDate || toDate || searchInput.trim()
  );
  const startItem = totalItems === 0 ? 0 : (page - 1) * pageSize + 1;
  const endItem = Math.min(page * pageSize, totalItems);
  const deletedEntityKeys = new Set(
    logs
      .filter((l) => l.action === 'DELETE')
      .map((l) => `${l.entityType}:${l.entityId}`)
  );

  const resolveAuditEntityPath = (log: AuditLogItem): string | null => {
    if (!log.entityId || log.action === 'DELETE') return null;
    if (deletedEntityKeys.has(`${log.entityType}:${log.entityId}`)) return null;
    if (log.entityType === 'Contract') return `/contracts/${log.entityId}`;
    if (log.entityType === 'PriceList') return `/price-lists/${log.entityId}`;
    if (log.entityType === 'ActualVolume') {
      return `/actual-volumes/${log.entityId}`;
    }
    return null;
  };
  const selectedDiffRows = selectedLog
    ? parseAuditDiffRows(
        selectedLog.oldValuesJson,
        selectedLog.newValuesJson,
        selectedLog.entityType
      )
    : [];

  return (
    <div className="space-y-4">
      {/* Header */}
      <div className="flex flex-col gap-2 sm:flex-row sm:items-center sm:justify-between">
        <div className="flex flex-wrap items-baseline gap-2.5">
          <h1 className="text-xl font-semibold leading-snug text-slate-900">
            Nhật ký hệ thống
          </h1>
          {!loading && (
            <span className="text-xs text-slate-500">
              <span className="font-medium text-slate-700 tabular-nums">
                {totalItems}
              </span>{' '}
              bản ghi
            </span>
          )}
        </div>

        <span className="inline-flex shrink-0 items-center gap-1.5 rounded-md border border-slate-200/90 bg-white px-2.5 py-1 text-xs font-medium text-slate-600 whitespace-nowrap">
          <span
            aria-hidden="true"
            className="h-1.5 w-1.5 rounded-full bg-[#16A34A]"
          />
          <span>Dữ liệu đối soát · Chỉ đọc</span>
        </span>
      </div>

      <Card>
        {/* Filter Toolbar */}
        <div className="flex flex-col gap-2.5 border-b border-slate-200/80 px-4 py-3 xl:flex-row xl:items-center xl:justify-between">
          <div className="relative flex-1 xl:max-w-xs">
            <Search
              className="pointer-events-none absolute left-3 top-1/2 h-4 w-4 -translate-y-1/2 text-slate-400"
              strokeWidth={1.65}
            />
            <Input
              type="search"
              value={searchInput}
              onChange={(e) => setSearchInput(e.target.value)}
              placeholder="Tìm mã hồ sơ, người thao tác..."
              className="h-9 pl-9 text-xs"
            />
          </div>

          <div className="flex flex-wrap items-center gap-2">
            <Select
              aria-label="Lọc theo loại đối tượng"
              value={entityType}
              onChange={(e) => {
                setEntityType(e.target.value);
                setPage(1);
              }}
              wrapperClassName="w-full sm:w-40 shrink-0"
              className="h-9 text-xs"
            >
              <option value="">Tất cả đối tượng</option>
              {Object.entries(AUDIT_ENTITY_TYPE_LABELS).map(([key, label]) => (
                <option key={key} value={key}>
                  {label}
                </option>
              ))}
            </Select>

            <Select
              aria-label="Lọc theo hành động"
              value={action}
              onChange={(e) => {
                setAction(e.target.value);
                setPage(1);
              }}
              wrapperClassName="w-full sm:w-44 shrink-0"
              className="h-9 text-xs"
            >
              <option value="">Tất cả hành động</option>
              {Object.entries(AUDIT_ACTION_LABELS).map(([key, label]) => (
                <option key={key} value={key}>
                  {label}
                </option>
              ))}
            </Select>

            <div className="flex items-center gap-1.5">
              <Input
                type="date"
                aria-label="Từ ngày"
                title="Từ ngày"
                value={fromDate}
                onChange={(e) => {
                  setFromDate(e.target.value);
                  setPage(1);
                }}
                className="h-9 w-[132px] text-xs"
              />
              <span className="text-xs text-slate-400">–</span>
              <Input
                type="date"
                aria-label="Đến ngày"
                title="Đến ngày"
                value={toDate}
                onChange={(e) => {
                  setToDate(e.target.value);
                  setPage(1);
                }}
                className="h-9 w-[132px] text-xs"
              />
            </div>

            {hasFilters && (
              <Button
                variant="ghost"
                size="sm"
                onClick={() => {
                  setEntityType('');
                  setAction('');
                  setFromDate('');
                  setToDate('');
                  setSearchInput('');
                  setDebouncedSearch('');
                  setPage(1);
                }}
              >
                <X className="h-3.5 w-3.5" />
                <span>Xóa bộ lọc</span>
              </Button>
            )}
          </div>
        </div>

        <CardContent className="p-0">
          {error ? (
            <div className="p-5">
              <Alert variant="danger" title="Không tải được nhật ký hệ thống">
                {error}
              </Alert>
            </div>
          ) : loading ? (
            <div className="flex items-center justify-center gap-2 py-12 text-xs text-slate-500">
              <Loader2 className="h-4 w-4 animate-spin text-[#1D4ED8]" />
              <span>Đang tải dữ liệu nhật ký…</span>
            </div>
          ) : logs.length === 0 ? (
            <div className="space-y-1.5 py-14 text-center">
              <History
                className="mx-auto h-8 w-8 text-slate-300"
                strokeWidth={1.5}
              />
              <div className="text-sm font-medium text-slate-700">
                Chưa có bản ghi nhật ký phù hợp
              </div>
              <p className="text-xs text-slate-500">
                Thử đổi bộ lọc đối tượng, hành động, khoảng thời gian hoặc từ khóa tra cứu
              </p>
            </div>
          ) : (
            <>
              <div className="overflow-x-auto">
                <table className="w-full border-collapse text-left">
                  <thead>
                    <tr className="border-b border-slate-200/80 bg-[#F8FAFC] text-xs font-medium text-slate-500">
                      <th className="py-2.5 pl-3.5 pr-2 whitespace-nowrap">
                        Thời điểm
                      </th>
                      <th className="min-w-[144px] py-2.5 px-2 whitespace-nowrap">
                        Người thực hiện &amp; Vai trò
                      </th>
                      <th className="py-2.5 px-2 whitespace-nowrap">
                        Đối tượng &amp; Mã hồ sơ
                      </th>
                      <th className="py-2.5 px-2 whitespace-nowrap">
                        Hành động
                      </th>
                      <th className="py-2.5 px-2 whitespace-nowrap">
                        Trạng thái
                      </th>
                      <th className="py-2.5 px-2">Ghi chú</th>
                      <th className="py-2.5 pl-2 pr-3.5 text-right whitespace-nowrap">
                        Chi tiết
                      </th>
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-slate-200/70 text-xs">
                    {logs.map((log) => {
                      const roleMeta = getRoleMetadata(log.actorRole);
                      const cleanActorName =
                        stripEmployeeCodePrefix(log.actorName) || log.actorName;
                      const entityPath = resolveAuditEntityPath(log);

                      return (
                        <tr
                          key={log.id}
                          className="transition-colors hover:bg-slate-50/90"
                        >
                          <td className="py-2.5 pl-3.5 pr-2 font-mono text-[11px] text-slate-600 tabular-nums whitespace-nowrap">
                            {formatDateTimeVN(log.occurredAt)}
                          </td>
                          <td className="min-w-[144px] py-2.5 px-2">
                            <div
                              title={log.actorName}
                              className="font-medium text-slate-900 whitespace-nowrap"
                            >
                              {cleanActorName}
                            </div>
                            <div className="mt-0.5 text-[11px] text-slate-500 whitespace-nowrap">
                              {roleMeta.label}
                            </div>
                          </td>
                          <td className="py-2.5 px-2 whitespace-nowrap">
                            {entityPath ? (
                              <Link
                                to={entityPath}
                                className="font-mono text-xs font-medium text-[#1D4ED8] hover:underline"
                              >
                                {log.entityCode || '—'}
                              </Link>
                            ) : (
                              <div className="font-mono text-xs font-medium text-slate-800">
                                {log.entityCode || '—'}
                              </div>
                            )}
                            <div className="mt-0.5 text-[11px] text-slate-500">
                              {getAuditEntityLabel(log.entityType)}
                            </div>
                          </td>
                          <td className="py-2.5 px-2 whitespace-nowrap">
                            <span
                              className={cn(
                                'inline-flex items-center rounded-md px-2 py-0.5 text-[11px] font-medium',
                                getActionBadgeStyle(log.action)
                              )}
                            >
                              {getAuditActionLabel(log.action)}
                            </span>
                          </td>
                          <td className="py-2.5 px-2 whitespace-nowrap text-slate-600">
                            {renderStatusTransition(log)}
                          </td>
                          <td
                            title={log.note || undefined}
                            className="max-w-[156px] xl:max-w-[220px] truncate py-2.5 px-2 text-slate-600"
                          >
                            {log.note || '—'}
                          </td>
                          <td className="py-2.5 pl-2 pr-3.5 text-right whitespace-nowrap">
                            <Button
                              variant="ghost"
                              size="sm"
                              onClick={() => handleOpenDetail(log)}
                              className="px-2"
                            >
                              <Eye className="h-3.5 w-3.5" />
                              <span>Xem</span>
                            </Button>
                          </td>
                        </tr>
                      );
                    })}
                  </tbody>
                </table>
              </div>

              {/* Pagination */}
              <div className="flex flex-col gap-3 border-t border-slate-200/80 px-5 py-3 text-xs text-slate-600 md:flex-row md:items-center md:justify-between">
                <div className="whitespace-nowrap">
                  Hiển thị{' '}
                  <strong className="font-medium text-slate-900 tabular-nums">
                    {startItem}–{endItem}
                  </strong>{' '}
                  trong tổng số{' '}
                  <strong className="font-medium text-slate-900 tabular-nums">
                    {totalItems}
                  </strong>{' '}
                  bản ghi
                </div>

                <div className="flex flex-wrap items-center gap-x-4 gap-y-2">
                  <div className="flex items-center gap-1.5 whitespace-nowrap">
                    <span>Số dòng:</span>
                    <Select
                      aria-label="Số bản ghi mỗi trang"
                      value={String(pageSize)}
                      onChange={(e) => {
                        setPageSize(Number(e.target.value));
                        setPage(1);
                      }}
                      wrapperClassName="w-[70px] shrink-0"
                      className="h-8 py-1.5 text-xs tabular-nums"
                    >
                      <option value="10">10</option>
                      <option value="20">20</option>
                      <option value="50">50</option>
                    </Select>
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
              </div>
            </>
          )}
        </CardContent>
      </Card>

      {/* Modal Chi tiết Trước / Sau thay đổi */}
      {selectedLog && (
        <div
          role="dialog"
          aria-modal="true"
          aria-labelledby="audit-detail-title"
          className="fixed inset-0 z-50 flex items-center justify-center bg-slate-900/50 p-4 backdrop-blur-[1px]"
        >
          <div className="flex max-h-[90vh] w-full max-w-3xl flex-col overflow-hidden rounded-xl border border-[#E2E8F0] bg-white shadow-xl">
            <div className="flex shrink-0 items-start justify-between gap-3 border-b border-[#E2E8F0] px-6 py-4">
              <div>
                <div className="flex flex-wrap items-center gap-2">
                  <span className="font-mono text-xs font-medium text-slate-800">
                    {selectedLog.entityCode || selectedLog.entityId}
                  </span>
                  <span
                    className={cn(
                      'rounded-md px-2 py-0.5 text-[11px] font-medium',
                      getActionBadgeStyle(selectedLog.action)
                    )}
                  >
                    {getAuditActionLabel(selectedLog.action)}
                  </span>
                </div>
                <h2
                  id="audit-detail-title"
                  className="mt-1 text-base font-semibold leading-snug text-slate-900"
                >
                  Chi tiết bản ghi nhật ký —{' '}
                  {getAuditEntityLabel(selectedLog.entityType)}
                </h2>
              </div>
              <button
                type="button"
                aria-label="Đóng"
                onClick={() => setSelectedLog(null)}
                className="cursor-pointer rounded-md p-1 text-slate-400 hover:bg-slate-100 hover:text-slate-700"
              >
                <X className="h-4 w-4" />
              </button>
            </div>

            <div className="flex-1 overflow-y-auto space-y-4 p-6 text-xs">
              <div className="grid grid-cols-1 gap-3 rounded-lg border border-[#E2E8F0] bg-[#F8FAFC] p-4 sm:grid-cols-3">
                <div>
                  <div className="text-slate-500">Người thực hiện</div>
                  <div className="mt-0.5 font-semibold text-slate-900">
                    {stripEmployeeCodePrefix(selectedLog.actorName) ||
                      selectedLog.actorName}
                  </div>
                  <div className="text-[11px] text-slate-500">
                    {getRoleMetadata(selectedLog.actorRole).label}
                  </div>
                </div>
                <div>
                  <div className="text-slate-500">Thời điểm ghi nhận</div>
                  <div className="mt-0.5 font-semibold text-slate-900 tabular-nums">
                    {formatDateTimeVN(selectedLog.occurredAt)}
                  </div>
                </div>
                <div>
                  <div className="text-slate-500">Trạng thái</div>
                  <div className="mt-0.5">
                    {renderStatusTransition(selectedLog)}
                  </div>
                </div>
                {selectedLog.note && (
                  <div className="sm:col-span-3 border-t border-[#E2E8F0] pt-2.5">
                    <div className="text-slate-500">Ghi chú</div>
                    <div className="mt-0.5 text-slate-800">
                      {selectedLog.note}
                    </div>
                  </div>
                )}
              </div>

              {/* Human-readable Comparison Table */}
              <div>
                <div className="mb-2 flex items-center justify-between gap-2">
                  <span className="font-semibold text-slate-800">
                    So sánh nội dung thay đổi
                  </span>
                  {selectedDiffRows.length > 0 && (
                    <span className="text-[11px] text-slate-500">
                      {selectedDiffRows.length} trường thông tin
                    </span>
                  )}
                </div>

                {selectedDiffRows.length > 0 ? (
                  <div className="overflow-hidden rounded-lg border border-slate-200/90">
                    <table className="w-full border-collapse text-left">
                      <thead>
                        <tr className="border-b border-slate-200/80 bg-[#F8FAFC] text-[11px] font-medium text-slate-500">
                          <th className="w-[30%] px-3.5 py-2">
                            Trường thông tin
                          </th>
                          <th className="w-[35%] px-3.5 py-2">
                            Trước thay đổi
                          </th>
                          <th className="w-[35%] px-3.5 py-2">Sau thay đổi</th>
                        </tr>
                      </thead>
                      <tbody className="divide-y divide-slate-200/70 text-xs">
                        {selectedDiffRows.map((row) => (
                          <tr
                            key={row.fieldKey}
                            className={cn(
                              row.changed ? 'bg-blue-50/25' : 'bg-white'
                            )}
                          >
                            <td className="px-3.5 py-2 font-medium text-slate-700 align-top">
                              {row.fieldLabel}
                            </td>
                            <td className="px-3.5 py-2 text-slate-500 align-top break-words">
                              {row.oldValue}
                            </td>
                            <td
                              className={cn(
                                'px-3.5 py-2 align-top break-words',
                                row.changed
                                  ? 'font-medium text-slate-900'
                                  : 'text-slate-600'
                              )}
                            >
                              {row.newValue}
                            </td>
                          </tr>
                        ))}
                      </tbody>
                    </table>
                  </div>
                ) : (
                  <div className="rounded-lg border border-dashed border-slate-200 bg-slate-50/70 px-4 py-5 text-center text-slate-500">
                    Bản ghi này không lưu kèm chi tiết trường dữ liệu thay đổi.
                  </div>
                )}
              </div>

              {/* Collapsible Raw JSON Inspection for Technical Verification */}
              {(selectedLog.oldValuesJson || selectedLog.newValuesJson) && (
                <div className="border-t border-slate-200/80 pt-3">
                  <button
                    type="button"
                    onClick={() => setShowRawJson((prev) => !prev)}
                    className="inline-flex cursor-pointer items-center gap-1.5 text-xs font-medium text-slate-500 transition-colors hover:text-slate-800"
                  >
                    <Code2 className="h-3.5 w-3.5" />
                    <span>Xem dữ liệu kỹ thuật (JSON)</span>
                    {showRawJson ? (
                      <ChevronUp className="h-3.5 w-3.5" />
                    ) : (
                      <ChevronDown className="h-3.5 w-3.5" />
                    )}
                  </button>

                  {showRawJson && (
                    <div className="mt-3 grid grid-cols-1 gap-3 md:grid-cols-2">
                      <div>
                        <div className="mb-1 text-[11px] font-medium text-slate-600">
                          Dữ liệu trước thay đổi
                        </div>
                        <pre className="max-h-56 overflow-auto rounded-lg border border-slate-200 bg-slate-50 p-3 font-mono text-[11px] leading-relaxed text-slate-700">
                          {formatJsonPretty(selectedLog.oldValuesJson)}
                        </pre>
                      </div>
                      <div>
                        <div className="mb-1 text-[11px] font-medium text-slate-600">
                          Dữ liệu sau thay đổi
                        </div>
                        <pre className="max-h-56 overflow-auto rounded-lg border border-slate-200 bg-slate-50 p-3 font-mono text-[11px] leading-relaxed text-slate-800">
                          {formatJsonPretty(selectedLog.newValuesJson)}
                        </pre>
                      </div>
                    </div>
                  )}
                </div>
              )}
            </div>

            <div className="flex shrink-0 items-center justify-between gap-2 border-t border-[#E2E8F0] px-6 py-3.5">
              <div>
                {(() => {
                  const detailLink = resolveAuditEntityPath(selectedLog);
                  if (!detailLink) return null;
                  const linkLabel =
                    selectedLog.entityType === 'PriceList'
                      ? 'Mở chi tiết bảng giá →'
                      : selectedLog.entityType === 'ActualVolume'
                      ? 'Mở chi tiết kỳ sản lượng →'
                      : 'Mở chi tiết hợp đồng →';
                  return (
                    <Link
                      to={detailLink}
                      onClick={() => setSelectedLog(null)}
                      className="text-xs font-medium text-[#1D4ED8] hover:underline"
                    >
                      {linkLabel}
                    </Link>
                  );
                })()}
              </div>
              <Button size="sm" onClick={() => setSelectedLog(null)}>
                Đóng
              </Button>
            </div>
          </div>
        </div>
      )}
    </div>
  );
};
