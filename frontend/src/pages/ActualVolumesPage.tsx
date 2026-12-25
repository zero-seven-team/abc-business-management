import React, { useEffect, useState } from 'react';
import { Link, useNavigate, useSearchParams } from 'react-router-dom';
import axios from 'axios';
import {
  ChevronLeft,
  ChevronRight,
  Edit3,
  Eye,
  Loader2,
  PackageCheck,
  Plus,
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
import { getActualVolumes } from '@/services/actualVolumeService';
import { extractProblemDetails } from '@/services/apiClient';
import {
  ACTUAL_VOLUME_STATUS_LABELS,
  getActualVolumeBadgeVariant,
  getActualVolumeStatusLabel,
  type ActualVolumeSummary,
} from '@/types/actualVolume';
import { formatDateVN } from '@/lib/utils';

export const ActualVolumesPage: React.FC = () => {
  const navigate = useNavigate();
  const [searchParams, setSearchParams] = useSearchParams();
  const { hasRole } = useAuth();
  const canCreate = hasRole('Operations', 'Admin');

  const initialSearch = searchParams.get('search') ?? '';
  const initialStatus = searchParams.get('status') ?? '';
  const initialPeriod = searchParams.get('billingPeriod') ?? '';
  const customerIdFilter = searchParams.get('customerId') ?? '';
  const contractIdFilter = searchParams.get('contractId') ?? '';

  const [items, setItems] = useState<ActualVolumeSummary[]>([]);
  const [page, setPage] = useState(1);
  const [pageSize] = useState(10);
  const [totalItems, setTotalItems] = useState(0);
  const [totalPages, setTotalPages] = useState(1);

  const [searchInput, setSearchInput] = useState(initialSearch);
  const [debouncedSearch, setDebouncedSearch] = useState(initialSearch.trim());
  const [periodFilter, setPeriodFilter] = useState(initialPeriod);
  const [statusFilter, setStatusFilter] = useState(initialStatus);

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

    getActualVolumes(
      {
        search: debouncedSearch || undefined,
        billingPeriod: periodFilter || undefined,
        status: statusFilter || undefined,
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
        if (!controller.signal.aborted) setLoading(false);
      });

    return () => controller.abort();
  }, [
    debouncedSearch,
    periodFilter,
    statusFilter,
    customerIdFilter,
    contractIdFilter,
    page,
    pageSize,
  ]);

  const hasFilters = Boolean(
    searchInput.trim() ||
      periodFilter ||
      statusFilter ||
      customerIdFilter ||
      contractIdFilter
  );

  const resetFilters = () => {
    setSearchInput('');
    setDebouncedSearch('');
    setPeriodFilter('');
    setStatusFilter('');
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
            Sản lượng thực tế
          </h1>
          {!loading && (
            <span className="text-xs text-slate-500 whitespace-nowrap">
              <span className="font-mono font-medium tabular-nums text-slate-700">
                {totalItems}
              </span>{' '}
              kỳ ghi nhận
            </span>
          )}
        </div>

        {canCreate && (
          <Button
            onClick={() => navigate('/actual-volumes/new')}
            className="shrink-0 whitespace-nowrap"
            data-testid="btn-create-actual-volume"
          >
            <Plus className="h-4 w-4" />
            <span>Ghi nhận sản lượng</span>
          </Button>
        )}
      </div>

      {error && (
        <Alert variant="danger" title="Không tải được danh sách sản lượng">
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
              placeholder="Tìm mã sản lượng, hợp đồng, khách hàng..."
              className="h-9 pl-9 text-xs"
            />
          </div>

          <div className="flex flex-wrap items-center gap-2">
            <Input
              type="month"
              aria-label="Lọc theo kỳ vận hành"
              value={periodFilter}
              onChange={(e) => {
                setPeriodFilter(e.target.value);
                setPage(1);
              }}
              className="h-9 w-40 text-xs"
            />

            <Select
              aria-label="Lọc theo trạng thái kỳ"
              value={statusFilter}
              onChange={(e) => {
                setStatusFilter(e.target.value);
                setPage(1);
              }}
              wrapperClassName="w-full sm:w-40"
              className="h-9 py-1.5 text-xs"
            >
              <option value="">Tất cả trạng thái</option>
              {Object.entries(ACTUAL_VOLUME_STATUS_LABELS).map(
                ([code, label]) => (
                  <option key={code} value={code}>
                    {label}
                  </option>
                )
              )}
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
              <span>Đang tải danh sách kỳ sản lượng…</span>
            </div>
          ) : items.length === 0 ? (
            <div className="space-y-2 py-14 text-center">
              <PackageCheck
                className="mx-auto h-8 w-8 text-slate-300"
                strokeWidth={1.5}
              />
              <div className="text-sm font-medium text-slate-700">
                Chưa có bản ghi sản lượng thực tế phù hợp
              </div>
              <p className="text-xs text-slate-500">
                {hasFilters
                  ? 'Thử thay đổi kỳ vận hành, trạng thái hoặc từ khóa tìm kiếm.'
                  : 'Ghi nhận sản lượng vận hành thực tế theo hợp đồng đang hiệu lực để đối soát và khóa kỳ.'}
              </p>
            </div>
          ) : (
            <div className="overflow-x-auto">
              <table className="w-full border-collapse text-left">
                <thead>
                  <tr className="border-b border-slate-200/80 bg-[#F8FAFC] text-xs font-medium text-slate-500">
                    <th className="py-2.5 pl-4 pr-2 whitespace-nowrap">
                      Mã sản lượng
                    </th>
                    <th className="py-2.5 px-2">Hợp đồng &amp; Khách hàng</th>
                    <th className="py-2.5 px-2 whitespace-nowrap">
                      Kỳ vận hành
                    </th>
                    <th className="py-2.5 px-2 whitespace-nowrap">
                      Khoảng ngày
                    </th>
                    <th className="py-2.5 px-2">Tổng hợp sản lượng</th>
                    <th className="py-2.5 px-2 whitespace-nowrap">Trạng thái</th>
                    <th className="py-2.5 pl-2 pr-4 text-right whitespace-nowrap">
                      Thao tác
                    </th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-slate-200/70 text-xs">
                  {items.map((item) => (
                    <tr
                      key={item.id}
                      data-testid={`actual-volume-row-${item.volumeCode}`}
                      className="transition-colors hover:bg-slate-50/90"
                    >
                      <td className="py-3 pl-4 pr-2 align-top whitespace-nowrap">
                        <Link
                          to={`/actual-volumes/${item.id}`}
                          className="font-mono text-xs font-medium text-[#1D4ED8] hover:underline"
                        >
                          {item.volumeCode}
                        </Link>
                      </td>

                      <td className="max-w-[225px] py-3 px-2 align-top">
                        <Link
                          to={`/contracts/${item.contractId}`}
                          className="font-mono text-xs font-medium text-slate-900 hover:text-[#1D4ED8]"
                        >
                          {item.contractCode}
                        </Link>
                        <div
                          className="mt-0.5 truncate text-[11px] text-slate-500"
                          title={item.customerName}
                        >
                          {item.customerName}
                        </div>
                      </td>

                      <td className="py-3 px-2 align-top font-mono text-xs font-medium text-slate-800 tabular-nums whitespace-nowrap">
                        {item.billingPeriod}
                      </td>

                      <td className="py-3 px-2 align-top font-mono text-[11px] text-slate-600 tabular-nums whitespace-nowrap">
                        <div>{formatDateVN(item.periodFrom)}</div>
                        <div className="text-slate-400">
                          → {formatDateVN(item.periodTo)}
                        </div>
                      </td>

                      <td className="max-w-[180px] py-3 px-2 align-top">
                        <div
                          className="truncate text-xs font-medium text-slate-800"
                          title={item.totalQuantitySummary}
                        >
                          {item.totalQuantitySummary}
                        </div>
                        <div className="mt-0.5 text-[11px] text-slate-500 tabular-nums">
                          {item.itemCount} dòng dịch vụ
                        </div>
                      </td>

                      <td className="py-3 px-2 align-top whitespace-nowrap">
                        <Badge
                          variant={getActualVolumeBadgeVariant(item.status)}
                        >
                          {getActualVolumeStatusLabel(item.status)}
                        </Badge>
                        {item.unlockCount > 0 && (
                          <div className="mt-1 text-[10.5px] text-amber-700">
                            Đã mở khóa {item.unlockCount} lần
                          </div>
                        )}
                      </td>

                      <td className="py-3 pl-2 pr-4 text-right align-top whitespace-nowrap">
                        <div className="flex items-center justify-end gap-1">
                          <Button
                            variant="ghost"
                            size="sm"
                            className="px-2"
                            onClick={() =>
                              navigate(`/actual-volumes/${item.id}`)
                            }
                            title="Xem chi tiết kỳ sản lượng"
                          >
                            <Eye className="h-3.5 w-3.5" />
                          </Button>
                          {canCreate && item.status === 'Draft' && (
                            <Button
                              variant="ghost"
                              size="sm"
                              className="px-2 text-slate-600 hover:text-[#1D4ED8]"
                              onClick={() =>
                                navigate(`/actual-volumes/${item.id}/edit`)
                              }
                              title="Chỉnh sửa sản lượng"
                            >
                              <Edit3 className="h-3.5 w-3.5" />
                            </Button>
                          )}
                        </div>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}

          {totalItems > 0 && (
            <div className="flex flex-col gap-2 border-t border-slate-200/80 px-4 py-3 text-xs text-slate-500 sm:flex-row sm:items-center sm:justify-between">
              <div className="tabular-nums">
                Hiển thị <strong className="text-slate-800">{startItem}</strong>
                –<strong className="text-slate-800">{endItem}</strong> trong{' '}
                <strong className="text-slate-800">{totalItems}</strong> kỳ sản
                lượng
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
