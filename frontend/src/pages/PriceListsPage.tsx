import React, { useEffect, useState } from 'react';
import { Link, useNavigate, useSearchParams } from 'react-router-dom';
import axios from 'axios';
import {
  ChevronLeft,
  ChevronRight,
  Edit3,
  Eye,
  Loader2,
  Plus,
  ReceiptText,
  Search,
  X,
} from 'lucide-react';
import { Button } from '@/components/ui/button';
import { Card, CardContent } from '@/components/ui/card';
import { Badge } from '@/components/ui/badge';
import { Alert } from '@/components/ui/alert';
import { Input } from '@/components/ui/input';
import { Select } from '@/components/ui/select';
import { useAuth } from '@/context/AuthContext';
import { getPriceLists } from '@/services/priceListService';
import { extractProblemDetails } from '@/services/apiClient';
import {
  getPriceListBadgeVariant,
  getPriceListStatusLabel,
  PRICE_LIST_STATUS_LABELS,
  SERVICE_CATEGORY_LABELS,
  type PriceListSummary,
} from '@/types/priceList';
import { formatDateVN, stripEmployeeCodePrefix } from '@/lib/utils';

export const PriceListsPage: React.FC = () => {
  const navigate = useNavigate();
  const [searchParams, setSearchParams] = useSearchParams();
  const { hasRole } = useAuth();
  const canManage = hasRole('Sales', 'Admin');

  const initialSearch = searchParams.get('search') ?? '';
  const initialStatus = searchParams.get('status') ?? '';
  const initialCategory = searchParams.get('serviceCategory') ?? '';
  const initialScope = searchParams.get('scopeType') ?? '';
  const customerIdFilter = searchParams.get('customerId') ?? '';
  const contractIdFilter = searchParams.get('contractId') ?? '';

  const [items, setItems] = useState<PriceListSummary[]>([]);
  const [page, setPage] = useState(1);
  const [pageSize] = useState(10);
  const [totalItems, setTotalItems] = useState(0);
  const [totalPages, setTotalPages] = useState(1);

  const [searchInput, setSearchInput] = useState(initialSearch);
  const [debouncedSearch, setDebouncedSearch] = useState(initialSearch.trim());
  const [statusFilter, setStatusFilter] = useState(initialStatus);
  const [categoryFilter, setCategoryFilter] = useState(initialCategory);
  const [scopeFilter, setScopeFilter] = useState(initialScope);

  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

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

    getPriceLists(
      {
        search: debouncedSearch || undefined,
        status: statusFilter || undefined,
        serviceCategory: categoryFilter || undefined,
        scopeType: scopeFilter || undefined,
        customerId: customerIdFilter || undefined,
        contractId: contractIdFilter || undefined,
        page,
        pageSize,
      },
      controller.signal
    )
      .then((res) => {
        setItems(res.items);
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
  }, [
    debouncedSearch,
    statusFilter,
    categoryFilter,
    scopeFilter,
    customerIdFilter,
    contractIdFilter,
    page,
    pageSize,
  ]);

  const hasFilters = Boolean(
    searchInput.trim() ||
      statusFilter ||
      categoryFilter ||
      scopeFilter ||
      customerIdFilter ||
      contractIdFilter
  );

  const resetFilters = () => {
    setSearchInput('');
    setDebouncedSearch('');
    setStatusFilter('');
    setCategoryFilter('');
    setScopeFilter('');
    setPage(1);
    if (customerIdFilter || contractIdFilter) {
      setSearchParams({});
    }
  };

  const startItem = totalItems === 0 ? 0 : (page - 1) * pageSize + 1;
  const endItem = Math.min(page * pageSize, totalItems);

  return (
    <div className="space-y-4">
      <div className="flex flex-col gap-3 sm:flex-row sm:items-center sm:justify-between">
        <div className="flex flex-wrap items-baseline gap-2.5">
          <h1 className="text-xl font-semibold leading-snug text-slate-900 whitespace-nowrap">
            Bảng giá dịch vụ
          </h1>
          {!loading && (
            <span className="text-xs text-slate-500 whitespace-nowrap">
              <span className="font-mono font-medium tabular-nums text-slate-700">
                {totalItems}
              </span>{' '}
              bảng giá
            </span>
          )}
        </div>

        {canManage && (
          <Button
            onClick={() => navigate('/price-lists/new')}
            className="shrink-0 whitespace-nowrap"
            data-testid="btn-create-price-list"
          >
            <Plus className="h-4 w-4" />
            <span>Tạo bảng giá</span>
          </Button>
        )}
      </div>

      {error && (
        <Alert variant="danger" title="Không tải được danh sách bảng giá">
          {error}
        </Alert>
      )}

      <Card>
        <div className="flex flex-col gap-2.5 border-b border-slate-200/80 px-4 py-3 lg:flex-row lg:items-center lg:justify-between">
          <div className="relative flex-1 lg:max-w-xs">
            <Search
              className="pointer-events-none absolute left-3 top-1/2 h-4 w-4 -translate-y-1/2 text-slate-400"
              strokeWidth={1.65}
            />
            <Input
              type="search"
              value={searchInput}
              onChange={(e) => setSearchInput(e.target.value)}
              placeholder="Tìm mã, tên bảng giá, khách hàng..."
              className="h-9 pl-9 text-xs"
            />
          </div>

          <div className="flex flex-wrap items-center gap-2">
            <Select
              aria-label="Lọc theo nhóm dịch vụ"
              value={categoryFilter}
              onChange={(e) => {
                setCategoryFilter(e.target.value);
                setPage(1);
              }}
              wrapperClassName="w-full sm:w-44"
              className="h-9 py-1.5 text-xs"
            >
              <option value="">Tất cả nhóm dịch vụ</option>
              {Object.entries(SERVICE_CATEGORY_LABELS).map(([code, label]) => (
                <option key={code} value={code}>
                  {label}
                </option>
              ))}
            </Select>

            <Select
              aria-label="Lọc theo phạm vi áp dụng"
              value={scopeFilter}
              onChange={(e) => {
                setScopeFilter(e.target.value);
                setPage(1);
              }}
              wrapperClassName="w-full sm:w-36"
              className="h-9 py-1.5 text-xs"
            >
              <option value="">Mọi phạm vi</option>
              <option value="Contract">Theo hợp đồng</option>
              <option value="Customer">Theo khách hàng</option>
            </Select>

            <Select
              aria-label="Lọc theo trạng thái"
              value={statusFilter}
              onChange={(e) => {
                setStatusFilter(e.target.value);
                setPage(1);
              }}
              wrapperClassName="w-full sm:w-40"
              className="h-9 py-1.5 text-xs"
            >
              <option value="">Tất cả trạng thái</option>
              {Object.entries(PRICE_LIST_STATUS_LABELS).map(([code, label]) => (
                <option key={code} value={code}>
                  {label}
                </option>
              ))}
            </Select>

            {hasFilters && (
              <Button variant="ghost" size="sm" onClick={resetFilters}>
                <X className="h-3.5 w-3.5" />
                <span>Xóa lọc</span>
              </Button>
            )}
          </div>
        </div>

        <CardContent className="p-0">
          {loading ? (
            <div className="flex items-center justify-center gap-2 py-14 text-xs text-slate-500">
              <Loader2 className="h-4 w-4 animate-spin text-[#1D4ED8]" />
              <span>Đang tải danh sách bảng giá…</span>
            </div>
          ) : items.length === 0 ? (
            <div className="space-y-2 py-14 text-center">
              <ReceiptText
                className="mx-auto h-8 w-8 text-slate-300"
                strokeWidth={1.5}
              />
              <div className="text-sm font-medium text-slate-700">
                Chưa có bảng giá dịch vụ phù hợp
              </div>
              <p className="text-xs text-slate-500">
                {hasFilters
                  ? 'Thử thay đổi bộ lọc hoặc từ khóa tìm kiếm.'
                  : 'Khởi tạo bảng giá mới để thiết lập đơn giá dịch vụ theo hợp đồng hoặc khách hàng.'}
              </p>
            </div>
          ) : (
            <div className="overflow-x-auto">
              <table className="w-full border-collapse text-left">
                <thead>
                  <tr className="border-b border-slate-200/80 bg-[#F8FAFC] text-xs font-medium text-slate-500">
                    <th className="py-2.5 pl-4 pr-2 whitespace-nowrap">
                      Mã bảng giá
                    </th>
                    <th className="py-2.5 px-2">Tên bảng giá &amp; Phạm vi</th>
                    <th className="py-2.5 px-2 whitespace-nowrap">
                      Nhóm dịch vụ
                    </th>
                    <th className="py-2.5 px-2 whitespace-nowrap">Hiệu lực</th>
                    <th className="py-2.5 px-2 text-right whitespace-nowrap">
                      Hạng mục
                    </th>
                    <th className="py-2.5 px-2 whitespace-nowrap">Trạng thái</th>
                    <th className="py-2.5 pl-2 pr-4 text-right whitespace-nowrap">
                      Thao tác
                    </th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-slate-200/70 text-xs">
                  {items.map((item) => {
                    const canQuickEdit =
                      canManage &&
                      !item.isReferencedByBilling &&
                      (item.status === 'Draft' ||
                        item.status === 'RevisionRequested' ||
                        item.status === 'Rejected');
                    const holderShortName = stripEmployeeCodePrefix(
                      item.currentAssigneeName
                    );

                    return (
                      <tr
                        key={item.id}
                        data-testid={`price-list-row-${item.priceListCode}`}
                        className="transition-colors hover:bg-slate-50/90"
                      >
                        <td className="py-3 pl-4 pr-2 align-top whitespace-nowrap">
                          <div className="flex items-center gap-1.5">
                            <Link
                              to={`/price-lists/${item.id}`}
                              className="font-mono text-xs font-medium text-[#1D4ED8] hover:underline"
                            >
                              {item.priceListCode}
                            </Link>
                            <span className="rounded bg-slate-100 px-1.5 py-0.5 font-mono text-[10px] font-medium text-slate-600">
                              v{item.versionNumber}
                            </span>
                          </div>
                        </td>

                        <td className="max-w-[230px] py-3 px-2 align-top">
                          <Link
                            to={`/price-lists/${item.id}`}
                            className="block truncate font-medium text-slate-900 hover:text-[#1D4ED8]"
                            title={item.name}
                          >
                            {item.name}
                          </Link>
                          <div
                            className="mt-0.5 truncate text-[11px] text-slate-500"
                            title={`${item.customerName}${
                              item.contractCode ? ` · ${item.contractCode}` : ''
                            }`}
                          >
                            {item.customerName}
                            {item.contractCode ? (
                              <span className="ml-1 font-mono text-[10.5px] text-slate-600">
                                · {item.contractCode}
                              </span>
                            ) : (
                              <span className="ml-1 text-slate-400">
                                · Chung KH
                              </span>
                            )}
                          </div>
                        </td>

                        <td className="max-w-[140px] py-3 px-2 align-top">
                          <div
                            className="truncate text-xs text-slate-700"
                            title={item.serviceCategoryName}
                          >
                            {item.serviceCategoryName}
                          </div>
                        </td>

                        <td className="py-3 px-2 align-top font-mono text-[11px] text-slate-600 tabular-nums whitespace-nowrap">
                          <div>{formatDateVN(item.validFrom)}</div>
                          <div className="text-slate-400">
                            → {formatDateVN(item.validTo)}
                          </div>
                        </td>

                        <td className="py-3 px-2 text-right align-top font-mono text-xs font-medium text-slate-800 tabular-nums whitespace-nowrap">
                          {item.itemCount} dịch vụ
                        </td>

                        <td className="py-3 px-2 align-top whitespace-nowrap">
                          <Badge
                            variant={getPriceListBadgeVariant(item.status)}
                          >
                            {getPriceListStatusLabel(item.status)}
                          </Badge>
                          {holderShortName &&
                            item.currentStepOrder &&
                            item.totalSteps && (
                              <div
                                className="mt-1 max-w-[155px] truncate text-[10.5px] text-slate-500"
                                title={`Đang chờ: ${item.currentAssigneeName} (Bước ${item.currentStepOrder}/${item.totalSteps})`}
                              >
                                Chờ: {holderShortName} ({item.currentStepOrder}/
                                {item.totalSteps})
                              </div>
                            )}
                        </td>

                        <td className="py-3 pl-2 pr-4 text-right align-top whitespace-nowrap">
                          <div className="flex items-center justify-end gap-1">
                            <Button
                              variant="ghost"
                              size="sm"
                              className="px-2"
                              onClick={() => navigate(`/price-lists/${item.id}`)}
                              title="Xem chi tiết bảng giá"
                            >
                              <Eye className="h-3.5 w-3.5" />
                            </Button>
                            {canQuickEdit && (
                              <Button
                                variant="ghost"
                                size="sm"
                                className="px-2 text-slate-600 hover:text-[#1D4ED8]"
                                onClick={() =>
                                  navigate(`/price-lists/${item.id}/edit`)
                                }
                                title="Chỉnh sửa bảng giá"
                              >
                                <Edit3 className="h-3.5 w-3.5" />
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
          )}

          {totalItems > 0 && (
            <div className="flex flex-col gap-2 border-t border-slate-200/80 px-4 py-3 text-xs text-slate-500 sm:flex-row sm:items-center sm:justify-between">
              <div className="tabular-nums">
                Hiển thị <strong className="text-slate-800">{startItem}</strong>
                –<strong className="text-slate-800">{endItem}</strong> trong{' '}
                <strong className="text-slate-800">{totalItems}</strong> bảng
                giá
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
    </div>
  );
};
