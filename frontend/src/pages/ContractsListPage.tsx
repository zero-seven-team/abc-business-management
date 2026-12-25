import React, { useEffect, useState } from 'react';
import { Link, useLocation, useNavigate, useSearchParams } from 'react-router-dom';
import axios from 'axios';
import {
  ArrowDown,
  ArrowUp,
  ArrowUpDown,
  ChevronLeft,
  ChevronRight,
  Edit3,
  Eye,
  FileText,
  Loader2,
  Paperclip,
  Plus,
  Search,
  X,
} from 'lucide-react';
import { Button } from '@/components/ui/button';
import { Card, CardContent } from '@/components/ui/card';
import {
  Badge,
  CONTRACT_STATUS_LABELS,
  getContractBadgeVariant,
  getContractStatusLabel,
} from '@/components/ui/badge';
import { Alert } from '@/components/ui/alert';
import { Input } from '@/components/ui/input';
import { Select } from '@/components/ui/select';
import { useAuth } from '@/context/AuthContext';
import { getContracts } from '@/services/contractService';
import { getCustomers } from '@/services/customerService';
import { extractProblemDetails } from '@/services/apiClient';
import {
  CONTRACT_STATUS_LIST,
  isContractEditableStatus,
  type ContractQueryParams,
  type ContractSummary,
  type Customer,
} from '@/types/contract';
import {
  formatCurrencyVND,
  formatDateVN,
  stripEmployeeCodePrefix,
} from '@/lib/utils';

type SortField = NonNullable<ContractQueryParams['sortBy']>;

export const ContractsListPage: React.FC = () => {
  const navigate = useNavigate();
  const location = useLocation();
  const [searchParams, setSearchParams] = useSearchParams();
  const { hasRole } = useAuth();
  const canEditContracts = hasRole('Sales', 'Admin');

  const urlSearch = searchParams.get('search') ?? '';
  const urlCustomerId = searchParams.get('customerId') ?? '';
  const urlStatus = searchParams.get('status') ?? '';

  const [searchInput, setSearchInput] = useState(urlSearch);
  const [debouncedSearch, setDebouncedSearch] = useState(urlSearch.trim());
  const [customerId, setCustomerId] = useState(urlCustomerId);
  const [status, setStatus] = useState(urlStatus);
  const [sortBy, setSortBy] = useState<SortField>('createdAt');
  const [sortDir, setSortDir] = useState<'asc' | 'desc'>('desc');
  const [page, setPage] = useState(1);
  const [pageSize, setPageSize] = useState(10);
  const [flashToast, setFlashToast] = useState<string | null>(
    (location.state as { toastMessage?: string } | null)?.toastMessage ?? null
  );

  const [customers, setCustomers] = useState<Customer[]>([]);
  const [contracts, setContracts] = useState<ContractSummary[]>([]);
  const [totalItems, setTotalItems] = useState(0);
  const [totalPages, setTotalPages] = useState(1);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  // Đồng bộ khi chuyển hướng từ Header Search, CustomersPage hoặc KPI Dashboard
  useEffect(() => {
    setSearchInput(urlSearch);
    setDebouncedSearch(urlSearch.trim());
    setCustomerId(urlCustomerId);
    setStatus(urlStatus);
    setPage(1);
  }, [urlSearch, urlCustomerId, urlStatus]);

  useEffect(() => {
    if (!flashToast) return;
    const timer = window.setTimeout(() => setFlashToast(null), 5000);
    return () => window.clearTimeout(timer);
  }, [flashToast]);

  useEffect(() => {
    const timer = window.setTimeout(() => {
      setDebouncedSearch(searchInput.trim());
      setPage(1);
    }, 300);
    return () => window.clearTimeout(timer);
  }, [searchInput]);

  useEffect(() => {
    const controller = new AbortController();
    getCustomers({ activeOnly: false }, controller.signal)
      .then((data) => setCustomers(data))
      .catch(() => {
        // Không chặn tải danh sách hợp đồng nếu dropdown khách hàng lỗi tạm thời
      });
    return () => controller.abort();
  }, []);

  useEffect(() => {
    const controller = new AbortController();
    setLoading(true);
    setError(null);

    getContracts(
      {
        search: debouncedSearch || undefined,
        customerId: customerId || undefined,
        status: status || undefined,
        page,
        pageSize,
        sortBy,
        sortDir,
      },
      controller.signal
    )
      .then((data) => {
        setContracts(data.items);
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
  }, [debouncedSearch, customerId, status, page, pageSize, sortBy, sortDir]);

  const toggleSort = (field: SortField) => {
    if (sortBy === field) {
      setSortDir((prev) => (prev === 'asc' ? 'desc' : 'asc'));
    } else {
      setSortBy(field);
      setSortDir(field === 'contractCode' ? 'asc' : 'desc');
    }
    setPage(1);
  };

  const renderSortIcon = (field: SortField) => {
    if (sortBy !== field) {
      return <ArrowUpDown className="h-3 w-3 text-slate-400" />;
    }
    return sortDir === 'asc' ? (
      <ArrowUp className="h-3 w-3 text-[#1D4ED8]" />
    ) : (
      <ArrowDown className="h-3 w-3 text-[#1D4ED8]" />
    );
  };

  const hasFilters = Boolean(searchInput.trim() || customerId || status);

  const handleClearFilters = () => {
    setSearchInput('');
    setDebouncedSearch('');
    setCustomerId('');
    setStatus('');
    setPage(1);
    setSearchParams({}, { replace: true });
  };

  const startItem = totalItems === 0 ? 0 : (page - 1) * pageSize + 1;
  const endItem = Math.min(page * pageSize, totalItems);

  return (
    <div className="space-y-4">
      {/* Page Header */}
      <div className="flex flex-col gap-3 sm:flex-row sm:items-center sm:justify-between">
        <div className="flex flex-wrap items-baseline gap-2.5">
          <h1 className="text-xl font-semibold leading-snug text-slate-900">
            Danh sách hợp đồng
          </h1>
          {!loading && (
            <span className="text-xs text-slate-500 whitespace-nowrap">
              <span className="font-mono font-medium tabular-nums text-slate-700">
                {totalItems}
              </span>{' '}
              hồ sơ
            </span>
          )}
        </div>

        {canEditContracts && (
          <Button
            onClick={() => navigate('/contracts/new')}
            data-testid="btn-contracts-create"
            className="shrink-0"
          >
            <Plus className="h-4 w-4" strokeWidth={1.75} />
            <span>Tạo hợp đồng mới</span>
          </Button>
        )}
      </div>

      {flashToast && <Alert variant="success">{flashToast}</Alert>}

      <Card>
        {/* Filter Toolbar */}
        <div className="flex flex-col gap-2.5 border-b border-slate-200/80 px-4 py-3 lg:flex-row lg:items-center lg:justify-between">
          <div className="relative flex-1 lg:max-w-sm">
            <Search
              className="pointer-events-none absolute left-3 top-1/2 h-4 w-4 -translate-y-1/2 text-slate-400"
              strokeWidth={1.65}
            />
            <Input
              type="search"
              value={searchInput}
              onChange={(e) => setSearchInput(e.target.value)}
              placeholder="Tìm mã hợp đồng, tên, khách hàng..."
              className="h-9 pl-9 text-xs"
            />
          </div>

          <div className="flex flex-wrap items-center gap-2.5">
            <Select
              aria-label="Lọc theo khách hàng"
              value={customerId}
              onChange={(e) => {
                setCustomerId(e.target.value);
                setPage(1);
              }}
              wrapperClassName="w-full sm:w-56 shrink-0"
              className="h-9 text-xs"
            >
              <option value="">Tất cả khách hàng</option>
              {customers.map((c) => (
                <option key={c.id} value={c.id}>
                  {c.customerCode} — {c.companyName}
                </option>
              ))}
            </Select>

            <Select
              aria-label="Lọc theo trạng thái hợp đồng"
              value={status}
              onChange={(e) => {
                setStatus(e.target.value);
                setPage(1);
              }}
              wrapperClassName="w-full sm:w-44 shrink-0"
              className="h-9 text-xs"
            >
              <option value="">Tất cả trạng thái</option>
              {CONTRACT_STATUS_LIST.map((st) => (
                <option key={st} value={st}>
                  {CONTRACT_STATUS_LABELS[st]}
                </option>
              ))}
            </Select>

            {hasFilters && (
              <Button variant="ghost" size="sm" onClick={handleClearFilters}>
                <X className="h-3.5 w-3.5" />
                <span>Xóa bộ lọc</span>
              </Button>
            )}
          </div>
        </div>

        <CardContent className="p-0">
          {error ? (
            <div className="p-5">
              <Alert variant="danger" title="Không tải được danh sách hợp đồng">
                {error}
              </Alert>
            </div>
          ) : loading ? (
            <div className="flex items-center justify-center gap-2 py-12 text-xs text-slate-500">
              <Loader2 className="h-4 w-4 animate-spin text-[#1D4ED8]" />
              <span>Đang tải danh sách hợp đồng…</span>
            </div>
          ) : contracts.length === 0 ? (
            <div className="space-y-3 py-14 text-center">
              <FileText className="mx-auto h-9 w-9 text-slate-300" strokeWidth={1.5} />
              <div className="space-y-1">
                <div className="text-sm font-medium text-slate-800">
                  {hasFilters
                    ? 'Không tìm thấy hợp đồng phù hợp'
                    : 'Chưa có hợp đồng nào được khởi tạo'}
                </div>
                <p className="text-xs text-slate-500">
                  {hasFilters
                    ? 'Thử đổi từ khóa hoặc xóa bộ lọc đang áp dụng'
                    : 'Khởi tạo hồ sơ hợp đồng đầu tiên để bắt đầu quản lý'}
                </p>
              </div>
              <div>
                {hasFilters ? (
                  <Button variant="secondary" size="sm" onClick={handleClearFilters}>
                    Xóa bộ lọc
                  </Button>
                ) : (
                  canEditContracts && (
                    <Button size="sm" onClick={() => navigate('/contracts/new')}>
                      <Plus className="h-3.5 w-3.5" />
                      Tạo hợp đồng mới
                    </Button>
                  )
                )}
              </div>
            </div>
          ) : (
            <>
              <div className="overflow-x-auto">
                <table className="w-full border-collapse text-left">
                  <thead>
                    <tr className="border-b border-slate-200/80 bg-[#F8FAFC] text-xs font-medium text-slate-500">
                      <th className="py-2.5 pl-4 pr-2.5 whitespace-nowrap">
                        <button
                          type="button"
                          onClick={() => toggleSort('contractCode')}
                          className="inline-flex cursor-pointer items-center gap-1 hover:text-slate-900"
                        >
                          <span>Mã hợp đồng</span>
                          {renderSortIcon('contractCode')}
                        </button>
                      </th>
                      <th className="py-2.5 px-2.5">
                        Tên hợp đồng &amp; Khách hàng
                      </th>
                      <th className="py-2.5 px-2.5 whitespace-nowrap">
                        <button
                          type="button"
                          onClick={() => toggleSort('effectiveFrom')}
                          className="inline-flex cursor-pointer items-center gap-1 hover:text-slate-900"
                        >
                          <span>Hiệu lực</span>
                          {renderSortIcon('effectiveFrom')}
                        </button>
                      </th>
                      <th className="py-2.5 px-2.5 text-right whitespace-nowrap">
                        <button
                          type="button"
                          onClick={() => toggleSort('contractValue')}
                          className="ml-auto inline-flex cursor-pointer items-center gap-1 hover:text-slate-900"
                        >
                          <span>Giá trị</span>
                          {renderSortIcon('contractValue')}
                        </button>
                      </th>
                      <th className="py-2.5 px-2.5 whitespace-nowrap">Trạng thái</th>
                      <th className="py-2.5 px-2 text-center whitespace-nowrap">
                        Tệp
                      </th>
                      <th className="py-2.5 px-2.5 whitespace-nowrap">
                        <button
                          type="button"
                          onClick={() => toggleSort('createdAt')}
                          className="inline-flex cursor-pointer items-center gap-1 hover:text-slate-900"
                        >
                          <span>Cập nhật</span>
                          {renderSortIcon('createdAt')}
                        </button>
                      </th>
                      <th className="py-2.5 pl-2.5 pr-4 text-right whitespace-nowrap">
                        Thao tác
                      </th>
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-slate-200/70 text-xs">
                    {contracts.map((item) => {
                      const canEditThis =
                        canEditContracts &&
                        isContractEditableStatus(item.status);
                      return (
                        <tr
                          key={item.id}
                          className="transition-colors hover:bg-slate-50/90"
                        >
                          <td className="py-2.5 pl-4 pr-2.5 font-mono whitespace-nowrap">
                            <Link
                              to={`/contracts/${item.id}`}
                              className="font-medium text-[#1D4ED8] hover:underline"
                            >
                              {item.contractCode}
                            </Link>
                          </td>
                          <td className="py-2.5 px-2.5 max-w-[220px] xl:max-w-[290px]">
                            <Link
                              to={`/contracts/${item.id}`}
                              className="block truncate font-medium text-slate-900 hover:text-[#1D4ED8]"
                              title={item.contractName}
                            >
                              {item.contractName}
                            </Link>
                            <div
                              className="mt-0.5 truncate text-[11px] text-slate-500"
                              title={`${item.customerCode} — ${item.customerName}`}
                            >
                              <span className="font-mono text-slate-600">
                                {item.customerCode}
                              </span>{' '}
                              — {item.customerName}
                            </div>
                          </td>
                          <td className="py-2.5 px-2.5 font-mono text-[11px] text-slate-600 whitespace-nowrap tabular-nums">
                            {formatDateVN(item.effectiveFrom)} –{' '}
                            {formatDateVN(item.effectiveTo)}
                          </td>
                          <td className="py-2.5 px-2.5 text-right font-mono font-medium text-slate-900 tabular-nums whitespace-nowrap">
                            {formatCurrencyVND(item.contractValue)}
                          </td>
                          <td className="py-2.5 px-2.5 whitespace-nowrap">
                            <Badge variant={getContractBadgeVariant(item.status)}>
                              {getContractStatusLabel(item.status)}
                            </Badge>
                            {(item.status === 'Submitted' ||
                              item.status === 'UnderReview') &&
                              item.currentAssigneeName && (
                                <div
                                  className="mt-1 max-w-[180px] truncate text-[11px] text-slate-500"
                                  title={`${item.currentStepName ? `${item.currentStepName} — ` : ''}${item.currentAssigneeName}`}
                                  data-testid={`contract-holder-${item.contractCode}`}
                                >
                                  Chờ:{' '}
                                  {stripEmployeeCodePrefix(
                                    item.currentAssigneeName
                                  )}
                                  {item.currentStepOrder && item.totalSteps
                                    ? ` (${item.currentStepOrder}/${item.totalSteps})`
                                    : ''}
                                </div>
                              )}
                          </td>
                          <td className="py-2.5 px-2 text-center whitespace-nowrap">
                            <span className="inline-flex items-center gap-1 rounded bg-slate-100 px-1.5 py-0.5 font-mono text-[11px] font-medium text-slate-600 tabular-nums">
                              <Paperclip className="h-3 w-3 text-slate-400" strokeWidth={1.65} />
                              {item.attachmentCount}
                            </span>
                          </td>
                          <td className="py-2.5 px-2.5 font-mono text-[11px] text-slate-500 tabular-nums whitespace-nowrap">
                            {formatDateVN(item.updatedAt || item.createdAt)}
                          </td>
                          <td className="py-2.5 pl-2.5 pr-4 text-right whitespace-nowrap">
                            <div className="inline-flex items-center gap-1">
                              <Button
                                variant="ghost"
                                size="sm"
                                onClick={() => navigate(`/contracts/${item.id}`)}
                                className="px-2"
                              >
                                <Eye className="h-3.5 w-3.5" />
                                <span>Xem</span>
                              </Button>

                              {canEditThis && (
                                <Button
                                  variant="secondary"
                                  size="sm"
                                  onClick={() =>
                                    navigate(`/contracts/${item.id}/edit`)
                                  }
                                  className="px-2"
                                >
                                  <Edit3 className="h-3.5 w-3.5" />
                                  <span>Sửa</span>
                                </Button>
                              )}
                            </div>
                          </td>
                        </tr>
                      );
                    })}
                  </tbody>
                </table>
              </div>

              {/* Pagination Footer */}
              <div className="flex flex-col gap-3 border-t border-slate-200/80 px-5 py-3 text-xs text-slate-600 md:flex-row md:items-center md:justify-between">
                <div className="whitespace-nowrap">
                  Hiển thị <strong className="font-mono font-medium text-slate-900">{startItem}–{endItem}</strong>{' '}
                  trong tổng số <strong className="font-mono font-medium text-slate-900">{totalItems}</strong>{' '}
                  hợp đồng
                </div>

                <div className="flex flex-wrap items-center gap-x-4 gap-y-2">
                  <div className="flex items-center gap-1.5 whitespace-nowrap">
                    <span>Số dòng:</span>
                    <Select
                      aria-label="Số hợp đồng mỗi trang"
                      value={String(pageSize)}
                      onChange={(e) => {
                        setPageSize(Number(e.target.value));
                        setPage(1);
                      }}
                      wrapperClassName="w-[70px] shrink-0"
                      className="h-8 py-1.5 text-xs font-mono"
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
                    <span className="px-2 font-mono text-xs font-medium text-slate-700 whitespace-nowrap tabular-nums">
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
    </div>
  );
};
