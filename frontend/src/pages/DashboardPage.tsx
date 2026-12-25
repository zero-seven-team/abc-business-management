import React, { useEffect, useMemo, useState } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import axios from 'axios';
import {
  Plus,
  Calendar,
  Clock,
  FileText,
  Loader2,
  ArrowUpRight,
} from 'lucide-react';
import { Button } from '@/components/ui/button';
import {
  Card,
  CardHeader,
  CardTitle,
  CardContent,
} from '@/components/ui/card';
import {
  Badge,
  getContractBadgeVariant,
  getContractStatusLabel,
} from '@/components/ui/badge';
import { Alert } from '@/components/ui/alert';
import { useAuth } from '@/context/AuthContext';
import { getContracts } from '@/services/contractService';
import { getPendingApprovals } from '@/services/approvalService';
import { extractProblemDetails } from '@/services/apiClient';
import {
  daysUntilVietnamDate,
  formatCurrencyVND,
  formatDateVN,
} from '@/lib/utils';
import type { ContractSummary } from '@/types/contract';
import {
  resolveDocumentActionUrl,
  type PendingApprovalItem,
} from '@/types/workflow';

const VIETNAMESE_WEEKDAYS = [
  'Chủ Nhật',
  'Thứ Hai',
  'Thứ Ba',
  'Thứ Tư',
  'Thứ Năm',
  'Thứ Sáu',
  'Thứ Bảy',
] as const;

function formatVietnameseCurrentDate(date: Date): string {
  const weekday = VIETNAMESE_WEEKDAYS[date.getDay()];
  const day = String(date.getDate()).padStart(2, '0');
  const month = String(date.getMonth() + 1).padStart(2, '0');
  const year = date.getFullYear();
  return `${weekday}, ${day} tháng ${month} năm ${year}`;
}

type QuickStatusFilter = 'ALL' | 'Draft' | 'Pending' | 'Active';

const STATUS_FILTER_OPTIONS: { key: QuickStatusFilter; label: string }[] = [
  { key: 'ALL', label: 'Tất cả' },
  { key: 'Draft', label: 'Bản nháp' },
  { key: 'Pending', label: 'Đang duyệt' },
  { key: 'Active', label: 'Đã duyệt' },
];

export const DashboardPage: React.FC = () => {
  const navigate = useNavigate();
  const { hasRole } = useAuth();
  const canCreateContract = hasRole('Sales', 'Admin');
  const isApproverRole = hasRole('Legal', 'Management', 'Admin');

  const [rightTab, setRightTab] = useState<'priority' | 'reminders'>('priority');
  const [statusFilter, setStatusFilter] = useState<QuickStatusFilter>('ALL');
  const [currentDate, setCurrentDate] = useState<Date>(() => new Date());

  const [contracts, setContracts] = useState<ContractSummary[]>([]);
  const [totalContracts, setTotalContracts] = useState(0);
  const [pendingApprovals, setPendingApprovals] = useState<PendingApprovalItem[]>([]);
  const [totalPendingApprovals, setTotalPendingApprovals] = useState(0);
  const [loading, setLoading] = useState(true);
  const [loadError, setLoadError] = useState<string | null>(null);

  useEffect(() => {
    const timer = window.setInterval(() => {
      setCurrentDate(new Date());
    }, 30_000);
    return () => window.clearInterval(timer);
  }, []);

  useEffect(() => {
    const controller = new AbortController();
    setLoading(true);
    setLoadError(null);

    Promise.all([
      getContracts(
        { page: 1, pageSize: 50, sortBy: 'createdAt', sortDir: 'desc' },
        controller.signal
      ),
      getPendingApprovals({ page: 1, pageSize: 10 }, controller.signal).catch(
        () => ({
          items: [] as PendingApprovalItem[],
          page: 1,
          pageSize: 10,
          totalItems: 0,
          totalPages: 1,
        })
      ),
    ])
      .then(([contractsRes, pendingRes]) => {
        setContracts(contractsRes.items);
        setTotalContracts(contractsRes.totalItems);
        setPendingApprovals(pendingRes.items);
        setTotalPendingApprovals(pendingRes.totalItems);
      })
      .catch((err) => {
        if (axios.isCancel(err)) return;
        const problem = extractProblemDetails(err);
        setLoadError(problem.detail || problem.title);
      })
      .finally(() => {
        if (!controller.signal.aborted) setLoading(false);
      });

    return () => controller.abort();
  }, []);

  const editableContracts = useMemo(
    () =>
      contracts.filter(
        (c) => c.status === 'Draft' || c.status === 'RevisionRequested'
      ),
    [contracts]
  );

  const inReviewContracts = useMemo(
    () =>
      contracts.filter(
        (c) => c.status === 'Submitted' || c.status === 'UnderReview'
      ),
    [contracts]
  );

  const activeContracts = useMemo(
    () =>
      contracts.filter(
        (c) => c.status === 'Active' || c.status === 'Approved'
      ),
    [contracts]
  );

  const expiringContracts = useMemo(
    () =>
      contracts
        .filter((c) => c.status === 'Active' || c.status === 'Approved')
        .map((c) => ({
          contract: c,
          daysLeft: daysUntilVietnamDate(c.effectiveTo, currentDate),
        }))
        .filter((item) => item.daysLeft >= 0 && item.daysLeft <= 30)
        .sort((a, b) => a.daysLeft - b.daysLeft),
    [contracts, currentDate]
  );

  const priorityItems = useMemo(() => {
    const items: Array<{
      key: string;
      code: string;
      title: string;
      statusLabel: string;
      badgeVariant: 'Submitted' | 'Draft' | 'RevisionRequested';
      meta: string;
      to: string;
    }> = [];

    for (const pending of pendingApprovals) {
      items.push({
        key: `pending-${pending.stepInstanceId}`,
        code: pending.documentCode,
        title: pending.documentTitle,
        statusLabel: `Bước ${pending.stepOrder}/${pending.totalSteps} · Chờ duyệt`,
        badgeVariant: 'Submitted',
        meta: `${pending.stepName} · ${formatDateVN(pending.submittedAt)}`,
        to: resolveDocumentActionUrl(pending.documentTypeCode, pending.documentId),
      });
    }

    if (canCreateContract) {
      for (const draft of editableContracts) {
        items.push({
          key: `edit-${draft.id}`,
          code: draft.contractCode,
          title: draft.contractName,
          statusLabel: getContractStatusLabel(draft.status),
          badgeVariant:
            draft.status === 'RevisionRequested' ? 'RevisionRequested' : 'Draft',
          meta: formatDateVN(draft.updatedAt || draft.createdAt),
          to: `/contracts/${draft.id}`,
        });
      }
    }

    return items;
  }, [pendingApprovals, canCreateContract, editableContracts]);

  const filteredRecords = useMemo(() => {
    return contracts
      .filter((record) => {
        if (statusFilter === 'ALL') return true;
        if (statusFilter === 'Draft') return record.status === 'Draft';
        if (statusFilter === 'Pending') {
          return (
            record.status === 'Submitted' ||
            record.status === 'UnderReview' ||
            record.status === 'RevisionRequested'
          );
        }
        return record.status === 'Active' || record.status === 'Approved';
      })
      .slice(0, 8);
  }, [contracts, statusFilter]);

  return (
    <div className="space-y-4">
      {/* Top Date Row & Primary CTA */}
      <div className="flex flex-col gap-3 sm:flex-row sm:items-center sm:justify-between">
        <div className="flex flex-wrap items-baseline gap-x-3 gap-y-1">
          <h1 className="text-xl font-semibold leading-snug text-slate-900 whitespace-nowrap">
            Tổng quan công việc
          </h1>
          <div className="inline-flex items-center gap-1.5 text-xs text-slate-500 whitespace-nowrap">
            <Calendar
              className="h-3.5 w-3.5 text-slate-400"
              strokeWidth={1.65}
            />
            <span data-testid="dashboard-current-date">
              {formatVietnameseCurrentDate(currentDate)}
            </span>
          </div>
        </div>

        {canCreateContract && (
          <Button
            onClick={() => navigate('/contracts/new')}
            data-testid="btn-create-contract-cta"
            className="shrink-0"
          >
            <Plus className="h-4 w-4" strokeWidth={1.75} />
            <span>Tạo hợp đồng mới</span>
          </Button>
        )}
      </div>

      {/* Unified KPI Ledger Strip — cả 4 thẻ đều điều hướng và khớp tổng theo vai trò */}
      <div className="grid grid-cols-2 divide-y divide-slate-200/80 rounded-xl border border-slate-200/90 bg-white shadow-[0_1px_2px_rgba(15,23,42,0.03)] sm:divide-y-0 sm:divide-x xl:grid-cols-4">
        <Link
          to="/contracts"
          className="group px-5 py-3.5 transition-colors hover:bg-slate-50/90"
        >
          <div className="flex items-center justify-between gap-1.5 text-xs font-medium text-slate-500 whitespace-nowrap">
            <span>Tổng số hợp đồng</span>
            <ArrowUpRight className="h-3.5 w-3.5 text-slate-400 transition-colors group-hover:text-[#1D4ED8]" />
          </div>
          <div className="mt-1.5 flex items-baseline justify-between gap-2">
            <span className="text-[26px] font-semibold leading-tight tracking-tight text-slate-900 tabular-nums">
              {totalContracts}
            </span>
            <span className="text-[11px] text-slate-500 whitespace-nowrap tabular-nums">
              {inReviewContracts.length > 0
                ? `Đang duyệt: ${inReviewContracts.length}`
                : 'Đang quản lý'}
            </span>
          </div>
        </Link>

        <Link
          to="/contracts?status=Draft"
          className="group px-5 py-3.5 transition-colors hover:bg-slate-50/90"
        >
          <div className="flex items-center justify-between gap-1.5 text-xs font-medium text-slate-500 whitespace-nowrap">
            <span>Bản nháp &amp; cần sửa</span>
            <ArrowUpRight className="h-3.5 w-3.5 text-slate-400 transition-colors group-hover:text-[#1D4ED8]" />
          </div>
          <div className="mt-1.5 flex items-baseline justify-between gap-2">
            <span className="text-[26px] font-semibold leading-tight tracking-tight text-slate-900 tabular-nums">
              {editableContracts.length}
            </span>
            <span className="text-[11px] text-slate-500 whitespace-nowrap">
              Đang soạn thảo
            </span>
          </div>
        </Link>

        {isApproverRole || totalPendingApprovals > 0 ? (
          <Link
            to="/approvals"
            data-testid="kpi-pending-approvals-link"
            className="group border-t border-slate-200/80 px-5 py-3.5 transition-colors hover:bg-slate-50/90 xl:border-t-0"
          >
            <div className="flex items-center justify-between gap-1.5 text-xs font-medium text-slate-500 whitespace-nowrap">
              <span className="flex items-center gap-1.5">
                {totalPendingApprovals > 0 && (
                  <span
                    aria-hidden="true"
                    className="h-1.5 w-1.5 shrink-0 rounded-full bg-[#D97706]"
                  />
                )}
                <span>Chờ tôi duyệt</span>
              </span>
              <ArrowUpRight className="h-3.5 w-3.5 text-slate-400 transition-colors group-hover:text-[#1D4ED8]" />
            </div>
            <div className="mt-1.5 flex items-baseline justify-between gap-2">
              <span className="text-[26px] font-semibold leading-tight tracking-tight text-slate-900 tabular-nums">
                {totalPendingApprovals}
              </span>
              <span className="text-[11px] text-slate-500 whitespace-nowrap">
                Hồ sơ đến lượt
              </span>
            </div>
          </Link>
        ) : (
          <Link
            to="/contracts?status=Submitted"
            data-testid="kpi-in-review-contracts-link"
            className="group border-t border-slate-200/80 px-5 py-3.5 transition-colors hover:bg-slate-50/90 xl:border-t-0"
          >
            <div className="flex items-center justify-between gap-1.5 text-xs font-medium text-slate-500 whitespace-nowrap">
              <span className="flex items-center gap-1.5">
                {inReviewContracts.length > 0 && (
                  <span
                    aria-hidden="true"
                    className="h-1.5 w-1.5 shrink-0 rounded-full bg-[#D97706]"
                  />
                )}
                <span>Đang trình duyệt</span>
              </span>
              <ArrowUpRight className="h-3.5 w-3.5 text-slate-400 transition-colors group-hover:text-[#1D4ED8]" />
            </div>
            <div className="mt-1.5 flex items-baseline justify-between gap-2">
              <span className="text-[26px] font-semibold leading-tight tracking-tight text-slate-900 tabular-nums">
                {inReviewContracts.length}
              </span>
              <span className="text-[11px] text-slate-500 whitespace-nowrap">
                Chờ thẩm định
              </span>
            </div>
          </Link>
        )}

        <Link
          to="/contracts?status=Approved"
          className="group border-t border-slate-200/80 px-5 py-3.5 transition-colors hover:bg-slate-50/90 xl:border-t-0"
        >
          <div className="flex items-center justify-between gap-1.5 text-xs font-medium text-slate-500 whitespace-nowrap">
            <span className="flex items-center gap-1.5">
              <span
                aria-hidden="true"
                className="h-1.5 w-1.5 shrink-0 rounded-full bg-[#16A34A]"
              />
              <span>Đã duyệt &amp; hiệu lực</span>
            </span>
            <ArrowUpRight className="h-3.5 w-3.5 text-slate-400 transition-colors group-hover:text-[#1D4ED8]" />
          </div>
          <div className="mt-1.5 flex items-baseline justify-between gap-2">
            <span className="text-[26px] font-semibold leading-tight tracking-tight text-slate-900 tabular-nums">
              {activeContracts.length}
            </span>
            <span className="text-[11px] text-slate-500 whitespace-nowrap">
              Đang triển khai
            </span>
          </div>
        </Link>
      </div>

      {loadError && (
        <Alert variant="danger" title="Không tải được dữ liệu tổng quan">
          {loadError}
        </Alert>
      )}

      {/* Main 2-Column Content Grid (Above the fold at 100% zoom) */}
      <div className="grid grid-cols-1 items-start gap-5 lg:grid-cols-12">
        {/* Left Column (8 cols): Recent Contracts Table */}
        <Card className="lg:col-span-8">
          <CardHeader className="flex flex-col gap-3 border-b border-slate-200/80 px-5 py-3 sm:flex-row sm:items-center sm:justify-between">
            <div className="flex min-w-0 items-center gap-2">
              <CardTitle className="text-[15px] whitespace-nowrap">
                Hồ sơ hợp đồng gần đây
              </CardTitle>
              <span className="font-mono text-xs text-slate-400 tabular-nums">
                {filteredRecords.length}
              </span>
            </div>
            <div className="inline-flex shrink-0 items-center rounded-lg border border-slate-200/70 bg-slate-100/80 p-0.5">
              {STATUS_FILTER_OPTIONS.map((option) => (
                <button
                  key={option.key}
                  type="button"
                  onClick={() => setStatusFilter(option.key)}
                  className={`cursor-pointer rounded-md px-2.5 py-1 text-xs font-medium whitespace-nowrap transition-colors ${
                    statusFilter === option.key
                      ? 'bg-white text-slate-900 shadow-[0_1px_2px_rgba(15,23,42,0.06)]'
                      : 'text-slate-600 hover:text-slate-900'
                  }`}
                >
                  {option.label}
                </button>
              ))}
            </div>
          </CardHeader>

          <CardContent className="p-0">
            {loading ? (
              <div className="flex items-center justify-center gap-2 py-12 text-xs text-slate-500">
                <Loader2 className="h-4 w-4 animate-spin text-[#1D4ED8]" />
                <span>Đang tải dữ liệu hợp đồng…</span>
              </div>
            ) : filteredRecords.length === 0 ? (
              <div className="space-y-2 py-12 text-center">
                <FileText
                  className="mx-auto h-7 w-7 text-slate-300"
                  strokeWidth={1.5}
                />
                <div className="text-xs font-medium text-slate-600">
                  Chưa có hồ sơ hợp đồng trong nhóm trạng thái này
                </div>
              </div>
            ) : (
              <div className="overflow-x-auto">
                <table className="w-full border-collapse text-left">
                  <thead>
                    <tr className="border-b border-slate-200/80 bg-[#F8FAFC] text-xs font-medium text-slate-500">
                      <th className="py-2.5 pl-5 pr-3 whitespace-nowrap">
                        Mã hợp đồng
                      </th>
                      <th className="py-2.5 px-3">
                        Tên hợp đồng &amp; Khách hàng
                      </th>
                      <th className="py-2.5 px-3 text-right whitespace-nowrap">
                        Giá trị
                      </th>
                      <th className="py-2.5 px-3 whitespace-nowrap">
                        Trạng thái
                      </th>
                      <th className="py-2.5 pl-3 pr-5 whitespace-nowrap">
                        Cập nhật
                      </th>
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-slate-200/70 text-xs">
                    {filteredRecords.map((record) => (
                      <tr
                        key={record.id}
                        onClick={() => navigate(`/contracts/${record.id}`)}
                        className="cursor-pointer transition-colors hover:bg-slate-50/90 focus-within:bg-blue-50/40"
                      >
                        <td className="py-3 pl-5 pr-3 font-mono text-xs font-medium text-[#1D4ED8] whitespace-nowrap">
                          <Link
                            to={`/contracts/${record.id}`}
                            onClick={(e) => e.stopPropagation()}
                            className="hover:underline focus-visible:outline-none focus-visible:underline"
                          >
                            {record.contractCode}
                          </Link>
                        </td>
                        <td className="py-3 px-3">
                          <div className="text-xs font-medium text-slate-900">
                            {record.contractName}
                          </div>
                          <div className="mt-0.5 text-[11px] text-slate-500">
                            {record.customerName}
                          </div>
                        </td>
                        <td className="py-3 px-3 text-right font-mono text-xs font-medium text-slate-900 tabular-nums whitespace-nowrap">
                          {formatCurrencyVND(record.contractValue)}
                        </td>
                        <td className="py-3 px-3 whitespace-nowrap">
                          <Badge variant={getContractBadgeVariant(record.status)}>
                            {getContractStatusLabel(record.status)}
                          </Badge>
                        </td>
                        <td className="py-3 pl-3 pr-5 font-mono text-[11px] text-slate-500 tabular-nums whitespace-nowrap">
                          {formatDateVN(record.updatedAt || record.createdAt)}
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
          </CardContent>
        </Card>

        {/* Right Column (4 cols): Priority Action Items & Expiring Contracts */}
        <Card className="flex flex-col lg:sticky lg:top-20 lg:col-span-4">
          <div className="border-b border-slate-200/80 px-3.5 py-2.5">
            <div className="grid grid-cols-2 gap-1 rounded-lg border border-slate-200/70 bg-slate-100/80 p-0.5">
              <button
                type="button"
                onClick={() => setRightTab('priority')}
                className={`flex cursor-pointer items-center justify-center gap-1.5 rounded-md px-2.5 py-1.5 text-xs font-medium whitespace-nowrap transition-colors ${
                  rightTab === 'priority'
                    ? 'bg-white text-slate-900 shadow-[0_1px_2px_rgba(15,23,42,0.06)]'
                    : 'text-slate-600 hover:text-slate-900'
                }`}
              >
                <span>Cần xử lý</span>
                <span className="font-mono text-[11px] text-slate-500 tabular-nums">
                  {priorityItems.length}
                </span>
              </button>
              <button
                type="button"
                onClick={() => setRightTab('reminders')}
                className={`flex cursor-pointer items-center justify-center gap-1.5 rounded-md px-2.5 py-1.5 text-xs font-medium whitespace-nowrap transition-colors ${
                  rightTab === 'reminders'
                    ? 'bg-white text-slate-900 shadow-[0_1px_2px_rgba(15,23,42,0.06)]'
                    : 'text-slate-600 hover:text-slate-900'
                }`}
              >
                <span>Sắp hết hạn</span>
                <span className="font-mono text-[11px] text-slate-500 tabular-nums">
                  {expiringContracts.length}
                </span>
              </button>
            </div>
          </div>

          {rightTab === 'priority' ? (
            <div className="divide-y divide-slate-200/70">
              {priorityItems.length === 0 ? (
                <div className="px-4 py-8 text-center text-xs text-slate-500">
                  Hiện không có hồ sơ nào cần xử lý hoặc phê duyệt
                </div>
              ) : (
                priorityItems.slice(0, 5).map((item) => (
                  <button
                    key={item.key}
                    type="button"
                    onClick={() => navigate(item.to)}
                    className="w-full cursor-pointer space-y-1.5 px-4 py-3 text-left transition-colors hover:bg-slate-50/90 focus-visible:bg-blue-50/40 focus-visible:outline-none"
                  >
                    <div className="flex items-center justify-between gap-2">
                      <span className="font-mono text-xs font-medium text-[#1D4ED8] whitespace-nowrap">
                        {item.code}
                      </span>
                      <Badge variant={item.badgeVariant} className="shrink-0">
                        {item.statusLabel}
                      </Badge>
                    </div>
                    <div className="text-xs font-medium leading-snug text-slate-800">
                      {item.title}
                    </div>
                    <div className="flex items-center gap-1.5 font-mono text-[11px] text-slate-500 tabular-nums">
                      <Clock
                        className="h-3 w-3 shrink-0 text-slate-400"
                        strokeWidth={1.65}
                      />
                      <span className="truncate">{item.meta}</span>
                    </div>
                  </button>
                ))
              )}
            </div>
          ) : (
            <div className="divide-y divide-slate-200/70">
              {expiringContracts.length === 0 ? (
                <div className="px-4 py-8 text-center text-xs text-slate-500">
                  Không có hợp đồng nào hết hiệu lực trong 30 ngày tới
                </div>
              ) : (
                expiringContracts
                  .slice(0, 5)
                  .map(({ contract: item, daysLeft }) => (
                    <button
                      key={item.id}
                      type="button"
                      onClick={() => navigate(`/contracts/${item.id}`)}
                      className="w-full cursor-pointer space-y-1.5 px-4 py-3 text-left transition-colors hover:bg-slate-50/90 focus-visible:bg-blue-50/40 focus-visible:outline-none"
                    >
                      <div className="flex items-center justify-between gap-2">
                        <span className="font-mono text-xs font-medium text-[#1D4ED8] whitespace-nowrap">
                          {item.contractCode}
                        </span>
                        <Badge variant="Submitted" className="shrink-0">
                          {daysLeft === 0
                            ? 'Hết hạn hôm nay'
                            : `Còn ${daysLeft} ngày`}
                        </Badge>
                      </div>
                      <div className="text-xs font-medium leading-snug text-slate-800">
                        {item.customerName} — {item.contractName}
                      </div>
                      <div className="font-mono text-[11px] text-slate-500 tabular-nums">
                        Hết hiệu lực: {formatDateVN(item.effectiveTo)}
                      </div>
                    </button>
                  ))
              )}
            </div>
          )}
        </Card>
      </div>
    </div>
  );
};
