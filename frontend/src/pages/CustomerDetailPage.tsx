import React, { useEffect, useState } from 'react';
import { Link, useNavigate, useParams } from 'react-router-dom';
import axios from 'axios';
import {
  ArrowUpRight,
  Building2,
  CalendarClock,
  ChevronLeft,
  ChevronRight,
  FileText,
  Loader2,
  Mail,
  MapPin,
  PackageCheck,
  Phone,
  Plus,
  ReceiptText,
  User as UserIcon,
} from 'lucide-react';
import { Button } from '@/components/ui/button';
import { Card, CardContent } from '@/components/ui/card';
import { Badge, type BadgeProps } from '@/components/ui/badge';
import { Alert } from '@/components/ui/alert';
import { Select } from '@/components/ui/select';
import { useAuth } from '@/context/AuthContext';
import {
  getCustomerById,
  getCustomerOverview,
} from '@/services/customerService';
import { getContracts } from '@/services/contractService';
import { getPriceLists } from '@/services/priceListService';
import { getActualVolumes } from '@/services/actualVolumeService';
import { extractProblemDetails } from '@/services/apiClient';
import type { ContractStatus, ContractSummary } from '@/types/contract';
import type {
  CustomerOverviewMetrics,
  CustomerOverviewResponse,
} from '@/types/customer';
import {
  PRICE_LIST_SCOPE_LABELS,
  PRICE_LIST_STATUS_LABELS,
  getPriceListBadgeVariant,
  getPriceListStatusLabel,
  type PriceListSummary,
} from '@/types/priceList';
import {
  ACTUAL_VOLUME_STATUS_LABELS,
  getActualVolumeBadgeVariant,
  getActualVolumeStatusLabel,
  type ActualVolumeSummary,
} from '@/types/actualVolume';
import { resolveExpiryAlertLevel } from '@/types/outbox';
import {
  cn,
  daysUntilVietnamDate,
  formatCurrencyVND,
  formatDateVN,
} from '@/lib/utils';

type CustomerDetailTab = 'contracts' | 'price-lists' | 'actual-volumes';

const CONTRACT_STATUS_LABELS: Record<ContractStatus, string> = {
  Draft: 'Bản nháp',
  Submitted: 'Đã gửi duyệt',
  UnderReview: 'Đang thẩm định',
  RevisionRequested: 'Yêu cầu chỉnh sửa',
  Approved: 'Đã phê duyệt',
  Active: 'Đang hiệu lực',
  Rejected: 'Từ chối',
  Expired: 'Hết hạn',
  Cancelled: 'Đã hủy',
};

const PAGE_SIZE = 10;

const EMPTY_METRICS: CustomerOverviewMetrics = {
  totalContracts: 0,
  activeContracts: 0,
  expiringSoonContracts: 0,
  totalActiveContractValue: 0,
  totalPriceLists: 0,
  effectivePriceLists: 0,
  totalActualVolumeRecords: 0,
  lockedVolumeRecords: 0,
};

function getContractBadgeVariant(status: string): BadgeProps['variant'] {
  switch (status) {
    case 'Draft':
    case 'Submitted':
    case 'UnderReview':
    case 'RevisionRequested':
    case 'Approved':
    case 'Active':
    case 'Rejected':
    case 'Expired':
    case 'Cancelled':
      return status;
    default:
      return 'default';
  }
}

export const CustomerDetailPage: React.FC = () => {
  const { id } = useParams<{ id: string }>();
  const navigate = useNavigate();
  const { hasRole } = useAuth();
  const canCreateCommercialDocs = hasRole('Sales', 'Admin');

  const [overview, setOverview] = useState<CustomerOverviewResponse | null>(
    null
  );
  const [loadingOverview, setLoadingOverview] = useState(true);
  const [overviewError, setOverviewError] = useState<string | null>(null);

  const [activeTab, setActiveTab] = useState<CustomerDetailTab>('contracts');
  const [statusFilter, setStatusFilter] = useState('');
  const [page, setPage] = useState(1);

  const [tabLoading, setTabLoading] = useState(true);
  const [tabError, setTabError] = useState<string | null>(null);
  const [totalItems, setTotalItems] = useState(0);
  const [totalPages, setTotalPages] = useState(1);

  const [contracts, setContracts] = useState<ContractSummary[]>([]);
  const [priceLists, setPriceLists] = useState<PriceListSummary[]>([]);
  const [actualVolumes, setActualVolumes] = useState<ActualVolumeSummary[]>([]);

  // Nạp hồ sơ & KPI 360° của khách hàng
  useEffect(() => {
    if (!id) return;
    const controller = new AbortController();
    setLoadingOverview(true);
    setOverviewError(null);

    getCustomerOverview(id, controller.signal)
      .then((res) => {
        setOverview(res);
      })
      .catch(async (err) => {
        if (axios.isCancel(err)) return;
        const problem = extractProblemDetails(err);
        // Nếu endpoint /overview chưa bật trên backend cũ, tự fallback lấy thông tin khách hàng cơ bản
        if (problem.status === 404 && !problem.errorCode) {
          try {
            const customer = await getCustomerById(id, controller.signal);
            setOverview({ customer, metrics: EMPTY_METRICS });
            return;
          } catch (fallbackErr) {
            if (axios.isCancel(fallbackErr)) return;
            const fallbackProblem = extractProblemDetails(fallbackErr);
            setOverviewError(fallbackProblem.detail || fallbackProblem.title);
            return;
          }
        }
        setOverviewError(problem.detail || problem.title);
      })
      .finally(() => {
        if (!controller.signal.aborted) {
          setLoadingOverview(false);
        }
      });

    return () => controller.abort();
  }, [id]);

  // Nạp dữ liệu theo Tab đang chọn
  useEffect(() => {
    if (!id) return;
    const controller = new AbortController();
    setTabLoading(true);
    setTabError(null);

    const run = async () => {
      if (activeTab === 'contracts') {
        const res = await getContracts(
          {
            customerId: id,
            status: statusFilter || undefined,
            page,
            pageSize: PAGE_SIZE,
            sortBy: 'createdAt',
            sortDir: 'desc',
          },
          controller.signal
        );
        setContracts(res.items);
        setTotalItems(res.totalItems);
        setTotalPages(Math.max(1, res.totalPages));
      } else if (activeTab === 'price-lists') {
        const res = await getPriceLists(
          {
            customerId: id,
            status: statusFilter || undefined,
            page,
            pageSize: PAGE_SIZE,
            sortBy: 'createdAt',
            sortDir: 'desc',
          },
          controller.signal
        );
        setPriceLists(res.items);
        setTotalItems(res.totalItems);
        setTotalPages(Math.max(1, res.totalPages));
      } else {
        const res = await getActualVolumes(
          {
            customerId: id,
            status: statusFilter || undefined,
            page,
            pageSize: PAGE_SIZE,
          },
          controller.signal
        );
        setActualVolumes(res.items);
        setTotalItems(res.totalItems);
        setTotalPages(Math.max(1, res.totalPages));
      }
    };

    run()
      .catch((err) => {
        if (axios.isCancel(err)) return;
        const problem = extractProblemDetails(err);
        setTabError(problem.detail || problem.title);
      })
      .finally(() => {
        if (!controller.signal.aborted) {
          setTabLoading(false);
        }
      });

    return () => controller.abort();
  }, [id, activeTab, statusFilter, page]);

  const handleSelectTab = (nextTab: CustomerDetailTab) => {
    if (nextTab === activeTab) return;
    setActiveTab(nextTab);
    setStatusFilter('');
    setPage(1);
  };

  if (loadingOverview) {
    return (
      <div className="flex items-center justify-center gap-2 py-16 text-xs text-slate-500">
        <Loader2 className="h-4 w-4 animate-spin text-[#1D4ED8]" />
        <span>Đang tải hồ sơ khách hàng…</span>
      </div>
    );
  }

  if (overviewError || !overview) {
    return (
      <div className="space-y-4">
        <Alert variant="danger" title="Không tải được hồ sơ khách hàng">
          {overviewError || 'Không tìm thấy khách hàng theo mã định danh này.'}
        </Alert>
        <Button variant="secondary" size="sm" onClick={() => navigate('/customers')}>
          Quay về danh mục khách hàng
        </Button>
      </div>
    );
  }

  const { customer, metrics } = overview;
  const isActiveCustomer = customer.status === 'Active';
  const startItem = totalItems === 0 ? 0 : (page - 1) * PAGE_SIZE + 1;
  const endItem = Math.min(page * PAGE_SIZE, totalItems);

  return (
    <div className="space-y-4">
      {/* Thẻ thông tin chung khách hàng & thao tác nhanh */}
      <Card>
        <CardContent className="p-4 sm:p-5">
          <div className="flex flex-col gap-3 lg:flex-row lg:items-start lg:justify-between">
            <div className="min-w-0 space-y-1.5">
              <div className="flex flex-wrap items-center gap-2">
                <span className="rounded bg-blue-50 px-2 py-0.5 font-mono text-xs font-semibold text-[#1D4ED8]">
                  {customer.customerCode}
                </span>
                <Badge variant={isActiveCustomer ? 'Active' : 'Inactive'}>
                  {isActiveCustomer ? 'Đang hoạt động' : 'Tạm ngưng'}
                </Badge>
                <span className="font-mono text-xs text-slate-500 tabular-nums">
                  MST: {customer.taxCode}
                </span>
              </div>

              <h1 className="text-lg font-semibold leading-snug text-slate-900">
                {customer.companyName}
              </h1>

              <div className="flex flex-wrap items-center gap-x-4 gap-y-1.5 pt-0.5 text-xs text-slate-600">
                {customer.legalRepresentative && (
                  <span className="inline-flex items-center gap-1.5">
                    <Building2 className="h-3.5 w-3.5 shrink-0 text-slate-400" />
                    <span>Đại diện: {customer.legalRepresentative}</span>
                  </span>
                )}
                {customer.contactPerson && (
                  <span className="inline-flex items-center gap-1.5">
                    <UserIcon className="h-3.5 w-3.5 shrink-0 text-slate-400" />
                    <span>Liên hệ: {customer.contactPerson}</span>
                  </span>
                )}
                {customer.contactPhone && (
                  <span className="inline-flex items-center gap-1.5 tabular-nums">
                    <Phone className="h-3.5 w-3.5 shrink-0 text-slate-400" />
                    <span>{customer.contactPhone}</span>
                  </span>
                )}
                {customer.contactEmail && (
                  <span className="inline-flex items-center gap-1.5">
                    <Mail className="h-3.5 w-3.5 shrink-0 text-slate-400" />
                    <span>{customer.contactEmail}</span>
                  </span>
                )}
              </div>

              {customer.address && (
                <div className="flex items-start gap-1.5 text-xs text-slate-500">
                  <MapPin className="mt-0.5 h-3.5 w-3.5 shrink-0 text-slate-400" />
                  <span>{customer.address}</span>
                </div>
              )}
            </div>

            {canCreateCommercialDocs && isActiveCustomer && (
              <div className="flex shrink-0 flex-wrap items-center gap-2">
                <Button
                  variant="secondary"
                  size="sm"
                  data-testid="btn-customer-create-price-list"
                  onClick={() => navigate(`/price-lists/new?customerId=${customer.id}`)}
                >
                  <Plus className="h-3.5 w-3.5" />
                  <span>Tạo bảng giá</span>
                </Button>
                <Button
                  size="sm"
                  data-testid="btn-customer-create-contract"
                  onClick={() => navigate(`/contracts/new?customerId=${customer.id}`)}
                >
                  <Plus className="h-3.5 w-3.5" />
                  <span>Tạo hợp đồng</span>
                </Button>
              </div>
            )}
          </div>
        </CardContent>
      </Card>

      {/* Dải 4 thẻ KPI tổng hợp trực tiếp từ CSDL */}
      <div className="grid grid-cols-2 gap-3 lg:grid-cols-4">
        <Card>
          <CardContent className="p-3.5">
            <div className="flex items-center justify-between gap-2">
              <span className="text-xs font-medium text-slate-500 whitespace-nowrap">
                Hợp đồng hiệu lực
              </span>
              <FileText className="h-4 w-4 text-[#1D4ED8]" strokeWidth={1.75} />
            </div>
            <div
              data-testid="kpi-active-contracts"
              className="mt-1.5 text-2xl font-semibold leading-none text-slate-900 tabular-nums"
            >
              {metrics.activeContracts}
            </div>
            <div className="mt-1.5 text-[11px] text-slate-500 whitespace-nowrap tabular-nums">
              {metrics.expiringSoonContracts > 0 ? (
                <span className="font-medium text-[#D97706]">
                  {metrics.expiringSoonContracts} sắp hết hạn
                </span>
              ) : (
                <span>0 sắp hết hạn</span>
              )}
              {' · '}Tổng {metrics.totalContracts}
            </div>
          </CardContent>
        </Card>

        <Card>
          <CardContent className="p-3.5">
            <div className="flex items-center justify-between gap-2">
              <span className="text-xs font-medium text-slate-500 whitespace-nowrap">
                Giá trị đang hiệu lực
              </span>
              <CalendarClock className="h-4 w-4 text-[#16A34A]" strokeWidth={1.75} />
            </div>
            <div
              data-testid="kpi-active-value"
              className="mt-1.5 truncate text-xl font-semibold leading-none text-slate-900 tabular-nums"
              title={formatCurrencyVND(metrics.totalActiveContractValue)}
            >
              {formatCurrencyVND(metrics.totalActiveContractValue)}
            </div>
            <div className="mt-1.5 text-[11px] text-slate-500 whitespace-nowrap">
              Tổng giá trị hợp đồng hiệu lực
            </div>
          </CardContent>
        </Card>

        <Card>
          <CardContent className="p-3.5">
            <div className="flex items-center justify-between gap-2">
              <span className="text-xs font-medium text-slate-500 whitespace-nowrap">
                Bảng giá hiệu lực
              </span>
              <ReceiptText className="h-4 w-4 text-[#0284C7]" strokeWidth={1.75} />
            </div>
            <div
              data-testid="kpi-effective-pricelists"
              className="mt-1.5 text-2xl font-semibold leading-none text-slate-900 tabular-nums"
            >
              {metrics.effectivePriceLists}
            </div>
            <div className="mt-1.5 text-[11px] text-slate-500 whitespace-nowrap tabular-nums">
              Tổng {metrics.totalPriceLists} bảng giá
            </div>
          </CardContent>
        </Card>

        <Card>
          <CardContent className="p-3.5">
            <div className="flex items-center justify-between gap-2">
              <span className="text-xs font-medium text-slate-500 whitespace-nowrap">
                Kỳ sản lượng đã khóa
              </span>
              <PackageCheck className="h-4 w-4 text-[#4338CA]" strokeWidth={1.75} />
            </div>
            <div
              data-testid="kpi-locked-volumes"
              className="mt-1.5 text-2xl font-semibold leading-none text-slate-900 tabular-nums"
            >
              {metrics.lockedVolumeRecords}
            </div>
            <div className="mt-1.5 text-[11px] text-slate-500 whitespace-nowrap tabular-nums">
              Tổng {metrics.totalActualVolumeRecords} kỳ ghi nhận
            </div>
          </CardContent>
        </Card>
      </div>

      {/* 3 Tab tra cứu trực tiếp: Hợp đồng, Bảng giá, Sản lượng thực tế */}
      <Card>
        <div className="flex flex-col gap-2.5 border-b border-slate-200/80 px-4 py-3 sm:flex-row sm:items-center sm:justify-between">
          <div
            role="tablist"
            aria-label="Hồ sơ liên quan của khách hàng"
            className="inline-flex shrink-0 items-center rounded-lg border border-slate-200/70 bg-slate-100/80 p-0.5"
          >
            {(
              [
                {
                  key: 'contracts',
                  label: 'Hợp đồng',
                  count: metrics.totalContracts,
                },
                {
                  key: 'price-lists',
                  label: 'Bảng giá',
                  count: metrics.totalPriceLists,
                },
                {
                  key: 'actual-volumes',
                  label: 'Sản lượng thực tế',
                  count: metrics.totalActualVolumeRecords,
                },
              ] as const
            ).map((tab) => (
              <button
                key={tab.key}
                type="button"
                role="tab"
                aria-selected={activeTab === tab.key}
                data-testid={`customer-tab-${tab.key}`}
                onClick={() => handleSelectTab(tab.key)}
                className={cn(
                  'flex cursor-pointer items-center gap-1.5 rounded-md px-3 py-1.5 text-xs font-medium whitespace-nowrap transition-colors',
                  activeTab === tab.key
                    ? 'bg-white text-slate-900 shadow-[0_1px_2px_rgba(15,23,42,0.06)]'
                    : 'text-slate-600 hover:text-slate-900'
                )}
              >
                <span>{tab.label}</span>
                <span className="font-mono text-[11px] text-slate-400 tabular-nums">
                  {tab.count}
                </span>
              </button>
            ))}
          </div>

          <Select
            aria-label="Lọc theo trạng thái"
            value={statusFilter}
            onChange={(e) => {
              setStatusFilter(e.target.value);
              setPage(1);
            }}
            wrapperClassName="w-full sm:w-48 shrink-0"
            className="h-9 text-xs"
          >
            <option value="">Tất cả trạng thái</option>
            {activeTab === 'contracts' &&
              Object.entries(CONTRACT_STATUS_LABELS).map(([k, label]) => (
                <option key={k} value={k}>
                  {label}
                </option>
              ))}
            {activeTab === 'price-lists' &&
              Object.entries(PRICE_LIST_STATUS_LABELS).map(([k, label]) => (
                <option key={k} value={k}>
                  {label}
                </option>
              ))}
            {activeTab === 'actual-volumes' &&
              Object.entries(ACTUAL_VOLUME_STATUS_LABELS).map(([k, label]) => (
                <option key={k} value={k}>
                  {label}
                </option>
              ))}
          </Select>
        </div>

        <CardContent className="p-0">
          {tabError ? (
            <div className="p-5">
              <Alert variant="danger">{tabError}</Alert>
            </div>
          ) : tabLoading ? (
            <div className="flex items-center justify-center gap-2 py-12 text-xs text-slate-500">
              <Loader2 className="h-4 w-4 animate-spin text-[#1D4ED8]" />
              <span>Đang tải dữ liệu…</span>
            </div>
          ) : activeTab === 'contracts' ? (
            contracts.length === 0 ? (
              <div className="py-12 text-center text-xs text-slate-500">
                Chưa có hợp đồng nào thuộc khách hàng này theo bộ lọc hiện tại.
              </div>
            ) : (
              <div className="overflow-x-auto">
                <table className="w-full border-collapse text-left">
                  <thead>
                    <tr className="border-b border-slate-200/80 bg-[#F8FAFC] text-xs font-medium text-slate-500">
                      <th className="py-2.5 pl-4 pr-2 whitespace-nowrap">
                        Mã hợp đồng
                      </th>
                      <th className="py-2.5 px-2">Tên hợp đồng</th>
                      <th className="py-2.5 px-2 whitespace-nowrap">Hiệu lực</th>
                      <th className="py-2.5 px-2 text-right whitespace-nowrap">
                        Giá trị
                      </th>
                      <th className="py-2.5 px-2 whitespace-nowrap">
                        Trạng thái
                      </th>
                      <th className="py-2.5 pl-2 pr-4 text-right whitespace-nowrap">
                        Thao tác
                      </th>
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-slate-200/70 text-xs">
                    {contracts.map((item) => {
                      const expiryAlert =
                        item.status === 'Active'
                          ? resolveExpiryAlertLevel(
                              daysUntilVietnamDate(item.effectiveTo)
                            )
                          : null;
                      return (
                        <tr
                          key={item.id}
                          className="transition-colors hover:bg-slate-50/90"
                        >
                          <td className="py-2.5 pl-4 pr-2 font-mono font-medium text-[#1D4ED8] whitespace-nowrap">
                            <Link
                              to={`/contracts/${item.id}`}
                              className="hover:underline"
                            >
                              {item.contractCode}
                            </Link>
                          </td>
                          <td className="py-2.5 px-2 max-w-[260px]">
                            <div
                              className="truncate font-medium text-slate-900"
                              title={item.contractName}
                            >
                              {item.contractName}
                            </div>
                          </td>
                          <td className="py-2.5 px-2 whitespace-nowrap tabular-nums text-slate-700">
                            <div>
                              {formatDateVN(item.effectiveFrom)} –{' '}
                              {formatDateVN(item.effectiveTo)}
                            </div>
                            {expiryAlert && (
                              <div
                                className={cn(
                                  'mt-0.5 text-[11px] font-medium',
                                  expiryAlert.severity === 'Danger'
                                    ? 'text-[#DC2626]'
                                    : expiryAlert.severity === 'Warning'
                                      ? 'text-[#D97706]'
                                      : 'text-[#0284C7]'
                                )}
                              >
                                Sắp hết hạn ({expiryAlert.label})
                              </div>
                            )}
                          </td>
                          <td className="py-2.5 px-2 text-right font-mono font-medium text-slate-900 tabular-nums whitespace-nowrap">
                            {formatCurrencyVND(item.contractValue)}
                          </td>
                          <td className="py-2.5 px-2 whitespace-nowrap">
                            <Badge variant={getContractBadgeVariant(item.status)}>
                              {CONTRACT_STATUS_LABELS[item.status] ?? item.status}
                            </Badge>
                          </td>
                          <td className="py-2.5 pl-2 pr-4 text-right whitespace-nowrap">
                            <Link
                              to={`/contracts/${item.id}`}
                              className="inline-flex items-center gap-1 font-medium text-[#1D4ED8] hover:underline"
                            >
                              <span>Chi tiết</span>
                              <ArrowUpRight className="h-3.5 w-3.5" />
                            </Link>
                          </td>
                        </tr>
                      );
                    })}
                  </tbody>
                </table>
              </div>
            )
          ) : activeTab === 'price-lists' ? (
            priceLists.length === 0 ? (
              <div className="py-12 text-center text-xs text-slate-500">
                Chưa có bảng giá dịch vụ nào thuộc khách hàng này theo bộ lọc hiện tại.
              </div>
            ) : (
              <div className="overflow-x-auto">
                <table className="w-full border-collapse text-left">
                  <thead>
                    <tr className="border-b border-slate-200/80 bg-[#F8FAFC] text-xs font-medium text-slate-500">
                      <th className="py-2.5 pl-4 pr-2 whitespace-nowrap">
                        Mã bảng giá
                      </th>
                      <th className="py-2.5 px-2">Tên &amp; Phạm vi</th>
                      <th className="py-2.5 px-2 whitespace-nowrap">
                        Nhóm dịch vụ
                      </th>
                      <th className="py-2.5 px-2 whitespace-nowrap">Hiệu lực</th>
                      <th className="py-2.5 px-2 whitespace-nowrap">
                        Trạng thái
                      </th>
                      <th className="py-2.5 pl-2 pr-4 text-right whitespace-nowrap">
                        Thao tác
                      </th>
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-slate-200/70 text-xs">
                    {priceLists.map((pl) => {
                      const expiryAlert =
                        pl.status === 'Effective'
                          ? resolveExpiryAlertLevel(
                              daysUntilVietnamDate(pl.validTo)
                            )
                          : null;
                      return (
                        <tr
                          key={pl.id}
                          className="transition-colors hover:bg-slate-50/90"
                        >
                          <td className="py-2.5 pl-4 pr-2 font-mono font-medium text-[#1D4ED8] whitespace-nowrap">
                            <Link
                              to={`/price-lists/${pl.id}`}
                              className="hover:underline"
                            >
                              {pl.priceListCode}
                            </Link>
                            <span className="ml-1.5 rounded bg-slate-100 px-1.5 py-0.5 text-[10px] text-slate-600">
                              v{pl.versionNumber}
                            </span>
                          </td>
                          <td className="py-2.5 px-2 max-w-[230px]">
                            <div
                              className="truncate font-medium text-slate-900"
                              title={pl.name}
                            >
                              {pl.name}
                            </div>
                            <div className="mt-0.5 truncate text-[11px] text-slate-500">
                              {PRICE_LIST_SCOPE_LABELS[pl.scopeType]}
                              {pl.contractCode ? ` · ${pl.contractCode}` : ''}
                            </div>
                          </td>
                          <td className="py-2.5 px-2 whitespace-nowrap text-slate-700">
                            {pl.serviceCategoryName}
                          </td>
                          <td className="py-2.5 px-2 whitespace-nowrap tabular-nums text-slate-700">
                            <div>
                              {formatDateVN(pl.validFrom)} –{' '}
                              {formatDateVN(pl.validTo)}
                            </div>
                            {expiryAlert && (
                              <div
                                className={cn(
                                  'mt-0.5 text-[11px] font-medium',
                                  expiryAlert.severity === 'Danger'
                                    ? 'text-[#DC2626]'
                                    : expiryAlert.severity === 'Warning'
                                      ? 'text-[#D97706]'
                                      : 'text-[#0284C7]'
                                )}
                              >
                                Sắp hết hạn ({expiryAlert.label})
                              </div>
                            )}
                          </td>
                          <td className="py-2.5 px-2 whitespace-nowrap">
                            <Badge variant={getPriceListBadgeVariant(pl.status)}>
                              {getPriceListStatusLabel(pl.status)}
                            </Badge>
                          </td>
                          <td className="py-2.5 pl-2 pr-4 text-right whitespace-nowrap">
                            <Link
                              to={`/price-lists/${pl.id}`}
                              className="inline-flex items-center gap-1 font-medium text-[#1D4ED8] hover:underline"
                            >
                              <span>Chi tiết</span>
                              <ArrowUpRight className="h-3.5 w-3.5" />
                            </Link>
                          </td>
                        </tr>
                      );
                    })}
                  </tbody>
                </table>
              </div>
            )
          ) : actualVolumes.length === 0 ? (
            <div className="py-12 text-center text-xs text-slate-500">
              Chưa có kỳ sản lượng thực tế nào thuộc khách hàng này theo bộ lọc hiện tại.
            </div>
          ) : (
            <div className="overflow-x-auto">
              <table className="w-full border-collapse text-left">
                <thead>
                  <tr className="border-b border-slate-200/80 bg-[#F8FAFC] text-xs font-medium text-slate-500">
                    <th className="py-2.5 pl-4 pr-2 whitespace-nowrap">
                      Mã sản lượng
                    </th>
                    <th className="py-2.5 px-2">Hợp đồng</th>
                    <th className="py-2.5 px-2 whitespace-nowrap">
                      Kỳ vận hành
                    </th>
                    <th className="py-2.5 px-2">Tổng sản lượng</th>
                    <th className="py-2.5 px-2 whitespace-nowrap">Trạng thái</th>
                    <th className="py-2.5 pl-2 pr-4 text-right whitespace-nowrap">
                      Thao tác
                    </th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-slate-200/70 text-xs">
                  {actualVolumes.map((vol) => (
                    <tr
                      key={vol.id}
                      className="transition-colors hover:bg-slate-50/90"
                    >
                      <td className="py-2.5 pl-4 pr-2 font-mono font-medium text-[#1D4ED8] whitespace-nowrap">
                        <Link
                          to={`/actual-volumes/${vol.id}`}
                          className="hover:underline"
                        >
                          {vol.volumeCode}
                        </Link>
                      </td>
                      <td className="py-2.5 px-2 max-w-[210px]">
                        <div className="font-mono text-xs font-medium text-slate-800">
                          {vol.contractCode}
                        </div>
                        <div
                          className="truncate text-[11px] text-slate-500"
                          title={vol.contractName}
                        >
                          {vol.contractName}
                        </div>
                      </td>
                      <td className="py-2.5 px-2 whitespace-nowrap tabular-nums text-slate-700">
                        <div className="font-mono font-medium">
                          {vol.billingPeriod}
                        </div>
                        <div className="text-[11px] text-slate-500">
                          {formatDateVN(vol.periodFrom)} –{' '}
                          {formatDateVN(vol.periodTo)}
                        </div>
                      </td>
                      <td className="py-2.5 px-2 max-w-[200px]">
                        <div
                          className="truncate font-medium text-slate-800 tabular-nums"
                          title={vol.totalQuantitySummary}
                        >
                          {vol.totalQuantitySummary}
                        </div>
                        <div className="text-[11px] text-slate-500 tabular-nums">
                          {vol.itemCount} dòng dịch vụ
                        </div>
                      </td>
                      <td className="py-2.5 px-2 whitespace-nowrap">
                        <Badge variant={getActualVolumeBadgeVariant(vol.status)}>
                          {getActualVolumeStatusLabel(vol.status)}
                        </Badge>
                      </td>
                      <td className="py-2.5 pl-2 pr-4 text-right whitespace-nowrap">
                        <Link
                          to={`/actual-volumes/${vol.id}`}
                          className="inline-flex items-center gap-1 font-medium text-[#1D4ED8] hover:underline"
                        >
                          <span>Chi tiết</span>
                          <ArrowUpRight className="h-3.5 w-3.5" />
                        </Link>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}

          {totalItems > PAGE_SIZE && (
            <div className="flex items-center justify-between border-t border-slate-200/80 px-4 py-3 text-xs text-slate-600">
              <div className="whitespace-nowrap">
                Hiển thị{' '}
                <strong className="font-medium text-slate-900 tabular-nums">
                  {startItem}–{endItem}
                </strong>{' '}
                / <strong className="font-medium text-slate-900 tabular-nums">{totalItems}</strong>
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
                <span className="px-2 font-medium text-slate-700 whitespace-nowrap tabular-nums">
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
          )}
        </CardContent>
      </Card>
    </div>
  );
};
