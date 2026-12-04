import React, { useEffect, useState } from 'react';
import { Link, useNavigate, useSearchParams } from 'react-router-dom';
import axios from 'axios';
import {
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
  type ContractSummary,
  type Customer,
} from '@/types/contract';
import { formatCurrencyVND, formatDateVN } from '@/lib/utils';

export const ContractsListPage: React.FC = () => {
  const navigate = useNavigate();
  const [searchParams, setSearchParams] = useSearchParams();
  const { hasRole } = useAuth();
  const canEditContracts = hasRole('Sales', 'Admin');

  const urlSearch = searchParams.get('search') ?? '';
  const [searchInput, setSearchInput] = useState(urlSearch);
  const [debouncedSearch, setDebouncedSearch] = useState(urlSearch.trim());
  const [customerId, setCustomerId] = useState(
    searchParams.get('customerId') ?? ''
  );
  const [status, setStatus] = useState(searchParams.get('status') ?? '');
  const [page, setPage] = useState(1);
  const [pageSize, setPageSize] = useState(10);

  const [customers, setCustomers] = useState<Customer[]>([]);
  const [contracts, setContracts] = useState<ContractSummary[]>([]);
  const [totalItems, setTotalItems] = useState(0);
  const [totalPages, setTotalPages] = useState(1);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  // Đồng bộ khi người dùng tìm kiếm từ ô Search trên Header
  useEffect(() => {
    setSearchInput(urlSearch);
    setDebouncedSearch(urlSearch.trim());
    setPage(1);
  }, [urlSearch]);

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
        sortBy: 'createdAt',
        sortDir: 'desc',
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
  }, [debouncedSearch, customerId, status, page, pageSize]);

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
        <div>
          <h1 className="text-xl font-bold tracking-tight text-slate-900">
            Danh sách hợp đồng
          </h1>
          <p className="mt-0.5 text-xs text-slate-500">
            Tra cứu, lọc theo khách hàng hoặc trạng thái và quản lý toàn bộ hồ
            sơ hợp đồng dịch vụ.
          </p>
        </div>

        {canEditContracts && (
          <Button
            onClick={() => navigate('/contracts/new')}
            data-testid="btn-contracts-create"
            className="shrink-0 shadow-xs"
          >
            <Plus className="h-4 w-4" />
            <span>Tạo hợp đồng mới</span>
          </Button>
        )}
      </div>

      <Card>
        {/* Filter Toolbar */}
        <div className="flex flex-col gap-2.5 border-b border-[#E2E8F0] p-4 lg:flex-row lg:items-center lg:justify-between">
          <div className="relative flex-1 lg:max-w-sm">
            <Search className="pointer-events-none absolute left-3 top-1/2 h-4 w-4 -translate-y-1/2 text-slate-400" />
            <Input
              type="search"
              value={searchInput}
              onChange={(e) => setSearchInput(e.target.value)}
              placeholder="Tìm mã hợp đồng, tên hợp đồng, khách hàng..."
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
              className="h-9 w-56 text-xs"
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
              className="h-9 w-44 text-xs"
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
              <FileText className="mx-auto h-10 w-10 text-slate-300" />
              <div className="space-y-1">
                <div className="text-sm font-semibold text-slate-800">
                  {hasFilters
                    ? 'Không tìm thấy hợp đồng phù hợp với tiêu chí tìm kiếm.'
                    : 'Chưa có hợp đồng nào được khởi tạo.'}
                </div>
                <p className="text-xs text-slate-500">
                  {hasFilters
                    ? 'Hãy thử điều chỉnh từ khóa hoặc xóa bộ lọc đang áp dụng.'
                    : 'Bắt đầu tạo hồ sơ hợp đồng đầu tiên để quản lý và theo dõi tiến độ.'}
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
                    <tr className="border-b border-[#E2E8F0] bg-[#F8FAFC] text-xs font-semibold text-slate-600">
                      <th className="py-2.5 pl-5 pr-3 whitespace-nowrap">
                        Mã hợp đồng
                      </th>
                      <th className="py-2.5 px-3">
                        Tên hợp đồng &amp; Khách hàng
                      </th>
                      <th className="py-2.5 px-3 whitespace-nowrap">Hiệu lực</th>
                      <th className="py-2.5 px-3 text-right whitespace-nowrap">
                        Giá trị (VND)
                      </th>
                      <th className="py-2.5 px-3 whitespace-nowrap">Trạng thái</th>
                      <th className="py-2.5 px-3 text-center whitespace-nowrap">
                        Tệp
                      </th>
                      <th className="py-2.5 px-3 whitespace-nowrap">Cập nhật</th>
                      <th className="py-2.5 pl-3 pr-5 text-right whitespace-nowrap">
                        Thao tác
                      </th>
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-[#E2E8F0] text-xs">
                    {contracts.map((item) => {
                      const canEditThis =
                        canEditContracts &&
                        isContractEditableStatus(item.status);
                      return (
                        <tr
                          key={item.id}
                          className="transition-colors hover:bg-slate-50/80"
                        >
                          <td className="py-2.5 pl-5 pr-3 whitespace-nowrap">
                            <Link
                              to={`/contracts/${item.id}`}
                              className="font-semibold text-[#1D4ED8] hover:underline"
                            >
                              {item.contractCode}
                            </Link>
                          </td>
                          <td className="py-2.5 px-3 max-w-sm">
                            <Link
                              to={`/contracts/${item.id}`}
                              className="block truncate font-semibold text-slate-900 hover:text-[#1D4ED8]"
                              title={item.contractName}
                            >
                              {item.contractName}
                            </Link>
                            <div className="mt-0.5 truncate text-[11px] text-slate-500">
                              {item.customerCode} — {item.customerName}
                            </div>
                          </td>
                          <td className="py-2.5 px-3 text-slate-600 whitespace-nowrap tabular-nums">
                            {formatDateVN(item.effectiveFrom)} –{' '}
                            {formatDateVN(item.effectiveTo)}
                          </td>
                          <td className="py-2.5 px-3 text-right font-medium text-slate-900 tabular-nums whitespace-nowrap">
                            {formatCurrencyVND(item.contractValue)}
                          </td>
                          <td className="py-2.5 px-3 whitespace-nowrap">
                            <Badge variant={getContractBadgeVariant(item.status)}>
                              {getContractStatusLabel(item.status)}
                            </Badge>
                          </td>
                          <td className="py-2.5 px-3 text-center whitespace-nowrap">
                            <span className="inline-flex items-center gap-1 rounded bg-slate-100 px-2 py-0.5 text-[11px] font-medium text-slate-700">
                              <Paperclip className="h-3 w-3 text-slate-400" />
                              {item.attachmentCount}
                            </span>
                          </td>
                          <td className="py-2.5 px-3 text-slate-500 whitespace-nowrap">
                            {formatDateVN(item.updatedAt || item.createdAt)}
                          </td>
                          <td className="py-2.5 pl-3 pr-5 text-right whitespace-nowrap">
                            <div className="inline-flex items-center gap-1.5">
                              <Button
                                variant="ghost"
                                size="sm"
                                onClick={() => navigate(`/contracts/${item.id}`)}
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
                                >
                                  <Edit3 className="h-3.5 w-3.5" />
                                  <span>Chỉnh sửa</span>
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
              <div className="flex flex-col gap-3 border-t border-[#E2E8F0] px-5 py-3 text-xs text-slate-600 sm:flex-row sm:items-center sm:justify-between">
                <div className="whitespace-nowrap">
                  Hiển thị <strong className="text-slate-900">{startItem}–{endItem}</strong>{' '}
                  trong tổng số <strong className="text-slate-900">{totalItems}</strong>{' '}
                  hợp đồng
                </div>

                <div className="flex items-center gap-3">
                  <div className="flex items-center gap-1.5 whitespace-nowrap">
                    <span>Số dòng:</span>
                    <Select
                      aria-label="Số hợp đồng mỗi trang"
                      value={String(pageSize)}
                      onChange={(e) => {
                        setPageSize(Number(e.target.value));
                        setPage(1);
                      }}
                      className="h-8 w-16 text-xs"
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
                    <span className="px-2 font-medium text-slate-700 whitespace-nowrap">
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
