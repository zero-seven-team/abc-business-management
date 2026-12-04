import React, { useEffect, useMemo, useState } from 'react';
import axios from 'axios';
import {
  AlertTriangle,
  Building2,
  CheckCircle2,
  Edit3,
  Eye,
  Loader2,
  PauseCircle,
  PlayCircle,
  Plus,
  Search,
  UserCheck,
  UserMinus,
  X,
} from 'lucide-react';
import { Button } from '@/components/ui/button';
import { Card, CardContent } from '@/components/ui/card';
import { Badge } from '@/components/ui/badge';
import { Alert } from '@/components/ui/alert';
import { Input } from '@/components/ui/input';
import { Label } from '@/components/ui/label';
import { Textarea } from '@/components/ui/textarea';
import { useAuth } from '@/context/AuthContext';
import {
  createCustomer,
  getCustomers,
  updateCustomer,
  updateCustomerStatus,
} from '@/services/customerService';
import { extractProblemDetails } from '@/services/apiClient';
import type { Customer } from '@/types/contract';
import { cn, formatDateVN } from '@/lib/utils';

type CustomerStatusTab = 'ALL' | 'Active' | 'Inactive';

interface CustomerFormState {
  customerCode: string;
  companyName: string;
  taxCode: string;
  legalRepresentative: string;
  contactPerson: string;
  contactEmail: string;
  contactPhone: string;
  address: string;
}

const INITIAL_CUSTOMER_FORM: CustomerFormState = {
  customerCode: '',
  companyName: '',
  taxCode: '',
  legalRepresentative: '',
  contactPerson: '',
  contactEmail: '',
  contactPhone: '',
  address: '',
};

const CUSTOMER_CODE_PATTERN = /^[A-Z0-9-]{3,50}$/;
const TAX_CODE_PATTERN = /^[0-9-]{10,14}$/;
const EMAIL_PATTERN = /^[^@\s]+@[^@\s]+\.[^@\s]+$/;
const PHONE_PATTERN = /^[0-9+\-\s().]{8,20}$/;

export const CustomersPage: React.FC = () => {
  const { hasRole } = useAuth();
  const canManageCustomers = hasRole('Sales', 'Admin');

  const [customers, setCustomers] = useState<Customer[]>([]);
  const [loading, setLoading] = useState(true);
  const [listError, setListError] = useState<string | null>(null);
  const [searchInput, setSearchInput] = useState('');
  const [statusTab, setStatusTab] = useState<CustomerStatusTab>('ALL');
  const [reloadTick, setReloadTick] = useState(0);

  const [toast, setToast] = useState<{
    variant: 'success' | 'danger';
    message: string;
  } | null>(null);

  // Modal Xem chi tiết
  const [viewingCustomer, setViewingCustomer] = useState<Customer | null>(null);

  // Modal Tạo / Sửa
  const [formOpen, setFormOpen] = useState(false);
  const [editingCustomer, setEditingCustomer] = useState<Customer | null>(null);
  const [formValues, setFormValues] =
    useState<CustomerFormState>(INITIAL_CUSTOMER_FORM);
  const [formErrors, setFormErrors] = useState<Record<string, string>>({});
  const [formServerError, setFormServerError] = useState<string | null>(null);
  const [formSaving, setFormSaving] = useState(false);

  // Modal Tạm ngưng / Kích hoạt
  const [statusTarget, setStatusTarget] = useState<Customer | null>(null);
  const [statusNote, setStatusNote] = useState('');
  const [statusSaving, setStatusSaving] = useState(false);
  const [statusError, setStatusError] = useState<string | null>(null);

  useEffect(() => {
    const controller = new AbortController();
    setLoading(true);
    setListError(null);

    getCustomers({ activeOnly: false }, controller.signal)
      .then((data) => setCustomers(data))
      .catch((error) => {
        if (axios.isCancel(error)) return;
        const problem = extractProblemDetails(error);
        setListError(problem.detail || problem.title);
      })
      .finally(() => {
        if (!controller.signal.aborted) setLoading(false);
      });

    return () => controller.abort();
  }, [reloadTick]);

  const kpi = useMemo(() => {
    const active = customers.filter((c) => c.status === 'Active').length;
    const inactive = customers.length - active;
    return { total: customers.length, active, inactive };
  }, [customers]);

  const filteredCustomers = useMemo(() => {
    const kw = searchInput.trim().toLowerCase();
    return customers.filter((c) => {
      if (statusTab !== 'ALL' && c.status !== statusTab) return false;
      if (!kw) return true;
      return (
        c.customerCode.toLowerCase().includes(kw) ||
        c.companyName.toLowerCase().includes(kw) ||
        c.taxCode.toLowerCase().includes(kw) ||
        (c.legalRepresentative ?? '').toLowerCase().includes(kw) ||
        (c.contactPerson ?? '').toLowerCase().includes(kw)
      );
    });
  }, [customers, searchInput, statusTab]);

  const openCreateModal = () => {
    setEditingCustomer(null);
    setFormValues(INITIAL_CUSTOMER_FORM);
    setFormErrors({});
    setFormServerError(null);
    setFormOpen(true);
  };

  const openEditModal = (target: Customer) => {
    setEditingCustomer(target);
    setFormValues({
      customerCode: target.customerCode,
      companyName: target.companyName,
      taxCode: target.taxCode,
      legalRepresentative: target.legalRepresentative ?? '',
      contactPerson: target.contactPerson ?? '',
      contactEmail: target.contactEmail ?? '',
      contactPhone: target.contactPhone ?? '',
      address: target.address ?? '',
    });
    setFormErrors({});
    setFormServerError(null);
    setFormOpen(true);
  };

  const validateForm = (): boolean => {
    const nextErrors: Record<string, string> = {};
    const code = formValues.customerCode.trim().toUpperCase();
    if (!CUSTOMER_CODE_PATTERN.test(code)) {
      nextErrors.customerCode =
        'Mã khách hàng gồm 3–50 ký tự chữ in hoa, chữ số hoặc dấu gạch ngang (VD: KH-ABC-010).';
    }
    if (
      formValues.companyName.trim().length < 3 ||
      formValues.companyName.trim().length > 255
    ) {
      nextErrors.companyName = 'Tên doanh nghiệp phải có từ 3 đến 255 ký tự.';
    }
    if (!TAX_CODE_PATTERN.test(formValues.taxCode.trim())) {
      nextErrors.taxCode =
        'Mã số thuế phải gồm 10–14 chữ số (có thể kèm dấu gạch ngang).';
    }
    if (
      formValues.legalRepresentative.trim().length < 2 ||
      formValues.legalRepresentative.trim().length > 150
    ) {
      nextErrors.legalRepresentative =
        'Tên người đại diện pháp luật phải có từ 2 đến 150 ký tự.';
    }
    if (
      formValues.contactPerson.trim().length < 2 ||
      formValues.contactPerson.trim().length > 150
    ) {
      nextErrors.contactPerson =
        'Tên người liên hệ phải có từ 2 đến 150 ký tự.';
    }
    if (
      !EMAIL_PATTERN.test(formValues.contactEmail.trim()) ||
      formValues.contactEmail.trim().length > 150
    ) {
      nextErrors.contactEmail = 'Địa chỉ email liên hệ không hợp lệ.';
    }
    if (!PHONE_PATTERN.test(formValues.contactPhone.trim())) {
      nextErrors.contactPhone =
        'Số điện thoại liên hệ phải gồm 8–20 ký tự số hợp lệ.';
    }
    if (
      formValues.address.trim().length < 5 ||
      formValues.address.trim().length > 500
    ) {
      nextErrors.address = 'Địa chỉ trụ sở phải có từ 5 đến 500 ký tự.';
    }

    setFormErrors(nextErrors);
    return Object.keys(nextErrors).length === 0;
  };

  const handleSaveCustomer = async (event: React.FormEvent) => {
    event.preventDefault();
    setFormServerError(null);
    if (!validateForm()) return;

    const payload = {
      customerCode: formValues.customerCode.trim().toUpperCase(),
      companyName: formValues.companyName.trim(),
      taxCode: formValues.taxCode.trim(),
      legalRepresentative: formValues.legalRepresentative.trim(),
      contactPerson: formValues.contactPerson.trim(),
      contactEmail: formValues.contactEmail.trim().toLowerCase(),
      contactPhone: formValues.contactPhone.trim(),
      address: formValues.address.trim(),
    };

    setFormSaving(true);
    try {
      if (editingCustomer) {
        const updated = await updateCustomer(editingCustomer.id, payload);
        setToast({
          variant: 'success',
          message: `Đã cập nhật hồ sơ khách hàng ${updated.customerCode} — ${updated.companyName}.`,
        });
      } else {
        const created = await createCustomer(payload);
        setToast({
          variant: 'success',
          message: `Đã thêm khách hàng mới ${created.customerCode} — ${created.companyName}.`,
        });
      }
      setFormOpen(false);
      setReloadTick((t) => t + 1);
    } catch (error) {
      const problem = extractProblemDetails(error);
      if (problem.errorCode === 'CUSTOMER_CODE_EXISTS') {
        setFormErrors((prev) => ({
          ...prev,
          customerCode:
            problem.detail || 'Mã khách hàng này đã tồn tại trong hệ thống.',
        }));
      }
      if (problem.errors) {
        const mapped: Record<string, string> = {};
        for (const [k, msgs] of Object.entries(problem.errors)) {
          const normalized = k.charAt(0).toLowerCase() + k.slice(1);
          if (msgs.length > 0) mapped[normalized] = msgs[0];
        }
        setFormErrors((prev) => ({ ...prev, ...mapped }));
      }
      setFormServerError(problem.detail || problem.title);
    } finally {
      setFormSaving(false);
    }
  };

  const handleConfirmStatusChange = async () => {
    if (!statusTarget) return;
    setStatusError(null);
    setStatusSaving(true);

    const nextStatus = statusTarget.status === 'Active' ? 'Inactive' : 'Active';
    try {
      await updateCustomerStatus(statusTarget.id, {
        status: nextStatus,
        note: statusNote.trim() || undefined,
      });
      setToast({
        variant: 'success',
        message:
          nextStatus === 'Inactive'
            ? `Đã tạm ngưng khách hàng ${statusTarget.customerCode}.`
            : `Đã kích hoạt lại khách hàng ${statusTarget.customerCode}.`,
      });
      setStatusTarget(null);
      setStatusNote('');
      setReloadTick((t) => t + 1);
    } catch (error) {
      const problem = extractProblemDetails(error);
      setStatusError(problem.detail || problem.title);
    } finally {
      setStatusSaving(false);
    }
  };

  return (
    <div className="space-y-4">
      {/* Header & Primary Action */}
      <div className="flex flex-col gap-3 sm:flex-row sm:items-center sm:justify-between">
        <div>
          <h1 className="text-xl font-bold tracking-tight text-slate-900">
            Khách hàng &amp; Đối tác
          </h1>
          <p className="mt-0.5 text-xs text-slate-500">
            Quản lý danh mục doanh nghiệp đối tác, thông tin pháp lý và trạng
            thái giao dịch.
          </p>
        </div>

        {canManageCustomers && (
          <Button
            onClick={openCreateModal}
            data-testid="btn-add-customer"
            className="shrink-0 shadow-xs"
          >
            <Plus className="h-4 w-4" />
            <span>Thêm khách hàng</span>
          </Button>
        )}
      </div>

      {/* 3 KPI Summary Cards */}
      <div className="grid grid-cols-1 gap-3.5 sm:grid-cols-3">
        <Card className="p-4">
          <div className="flex items-center justify-between gap-2">
            <span className="text-xs font-semibold text-slate-600 whitespace-nowrap">
              Tổng khách hàng
            </span>
            <div className="flex h-8 w-8 shrink-0 items-center justify-center rounded-lg bg-blue-50 text-[#1D4ED8]">
              <Building2 className="h-4 w-4" />
            </div>
          </div>
          <div className="mt-2 flex items-baseline justify-between gap-2">
            <span className="text-2xl font-bold tracking-tight text-slate-900 tabular-nums">
              {String(kpi.total).padStart(2, '0')}
            </span>
            <span className="text-xs text-slate-500 whitespace-nowrap">
              Doanh nghiệp đối tác
            </span>
          </div>
        </Card>

        <Card className="p-4">
          <div className="flex items-center justify-between gap-2">
            <span className="text-xs font-semibold text-slate-600 whitespace-nowrap">
              Đang hoạt động
            </span>
            <div className="flex h-8 w-8 shrink-0 items-center justify-center rounded-lg bg-emerald-50 text-[#16A34A]">
              <UserCheck className="h-4 w-4" />
            </div>
          </div>
          <div className="mt-2 flex items-baseline justify-between gap-2">
            <span className="text-2xl font-bold tracking-tight text-slate-900 tabular-nums">
              {String(kpi.active).padStart(2, '0')}
            </span>
            <span className="text-xs text-slate-500 whitespace-nowrap">
              Đủ điều kiện ký HĐ
            </span>
          </div>
        </Card>

        <Card className="p-4">
          <div className="flex items-center justify-between gap-2">
            <span className="text-xs font-semibold text-slate-600 whitespace-nowrap">
              Tạm ngưng
            </span>
            <div className="flex h-8 w-8 shrink-0 items-center justify-center rounded-lg bg-slate-100 text-slate-600">
              <UserMinus className="h-4 w-4" />
            </div>
          </div>
          <div className="mt-2 flex items-baseline justify-between gap-2">
            <span className="text-2xl font-bold tracking-tight text-slate-900 tabular-nums">
              {String(kpi.inactive).padStart(2, '0')}
            </span>
            <span className="text-xs text-slate-500 whitespace-nowrap">
              Ngưng lập hợp đồng mới
            </span>
          </div>
        </Card>
      </div>

      {toast && (
        <Alert variant={toast.variant}>
          <div className="flex items-center justify-between gap-4">
            <span>{toast.message}</span>
            <button
              type="button"
              onClick={() => setToast(null)}
              aria-label="Đóng thông báo"
              className="cursor-pointer rounded p-0.5 hover:bg-black/5"
            >
              <X className="h-4 w-4" />
            </button>
          </div>
        </Alert>
      )}

      {/* Search + Status Tabs + Table */}
      <Card>
        <div className="flex flex-col gap-3 border-b border-[#E2E8F0] p-4 sm:flex-row sm:items-center sm:justify-between">
          <div className="relative flex-1 sm:max-w-sm">
            <Search className="pointer-events-none absolute left-3 top-1/2 h-4 w-4 -translate-y-1/2 text-slate-400" />
            <Input
              type="search"
              value={searchInput}
              onChange={(e) => setSearchInput(e.target.value)}
              placeholder="Tìm mã khách hàng, tên công ty, MST, người đại diện..."
              className="h-9 pl-9 text-xs"
            />
          </div>

          <div className="inline-flex shrink-0 items-center rounded-lg bg-slate-100 p-0.5">
            {(
              [
                { key: 'ALL', label: `Tất cả (${kpi.total})` },
                { key: 'Active', label: `Đang hoạt động (${kpi.active})` },
                { key: 'Inactive', label: `Tạm ngưng (${kpi.inactive})` },
              ] as const
            ).map((tab) => (
              <button
                key={tab.key}
                type="button"
                onClick={() => setStatusTab(tab.key)}
                className={cn(
                  'cursor-pointer rounded-md px-3 py-1.5 text-xs font-medium whitespace-nowrap transition-all',
                  statusTab === tab.key
                    ? 'bg-white font-semibold text-slate-900 shadow-xs'
                    : 'text-slate-600 hover:text-slate-900'
                )}
              >
                {tab.label}
              </button>
            ))}
          </div>
        </div>

        <CardContent className="p-0">
          {listError ? (
            <div className="p-5">
              <Alert variant="danger" title="Không tải được danh mục khách hàng">
                {listError}
              </Alert>
            </div>
          ) : loading ? (
            <div className="flex items-center justify-center gap-2 py-12 text-xs text-slate-500">
              <Loader2 className="h-4 w-4 animate-spin text-[#1D4ED8]" />
              <span>Đang tải danh sách khách hàng…</span>
            </div>
          ) : filteredCustomers.length === 0 ? (
            <div className="py-12 text-center space-y-2">
              <Building2 className="mx-auto h-9 w-9 text-slate-300" />
              <div className="text-sm font-semibold text-slate-700">
                Không tìm thấy khách hàng phù hợp
              </div>
              <p className="text-xs text-slate-500">
                Thử điều chỉnh từ khóa tìm kiếm hoặc chuyển sang nhóm trạng thái
                khác.
              </p>
            </div>
          ) : (
            <div className="overflow-x-auto">
              <table className="w-full border-collapse text-left">
                <thead>
                  <tr className="border-b border-[#E2E8F0] bg-[#F8FAFC] text-xs font-semibold text-slate-600">
                    <th className="py-2.5 pl-5 pr-3 whitespace-nowrap">
                      Mã khách hàng
                    </th>
                    <th className="py-2.5 px-3">Tên doanh nghiệp &amp; Địa chỉ</th>
                    <th className="py-2.5 px-3 whitespace-nowrap">Mã số thuế</th>
                    <th className="py-2.5 px-3">Người đại diện &amp; Liên hệ</th>
                    <th className="py-2.5 px-3 whitespace-nowrap">Trạng thái</th>
                    <th className="py-2.5 pl-3 pr-5 text-right whitespace-nowrap">
                      Thao tác
                    </th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-[#E2E8F0] text-xs">
                  {filteredCustomers.map((customer) => {
                    const isActive = customer.status === 'Active';
                    return (
                      <tr
                        key={customer.id}
                        className="transition-colors hover:bg-slate-50/80"
                      >
                        <td className="py-2.5 pl-5 pr-3 font-semibold text-[#1D4ED8] whitespace-nowrap">
                          {customer.customerCode}
                        </td>
                        <td className="py-2.5 px-3 max-w-xs">
                          <div className="font-semibold text-slate-900">
                            {customer.companyName}
                          </div>
                          {customer.address && (
                            <div className="mt-0.5 truncate text-[11px] text-slate-500">
                              {customer.address}
                            </div>
                          )}
                        </td>
                        <td className="py-2.5 px-3 font-mono text-[11px] text-slate-700 whitespace-nowrap">
                          {customer.taxCode}
                        </td>
                        <td className="py-2.5 px-3">
                          <div className="font-medium text-slate-800">
                            {customer.legalRepresentative ||
                              customer.contactPerson ||
                              '—'}
                          </div>
                          <div className="mt-0.5 text-[11px] text-slate-500">
                            {customer.contactPhone}
                            {customer.contactEmail
                              ? ` • ${customer.contactEmail}`
                              : ''}
                          </div>
                        </td>
                        <td className="py-2.5 px-3 whitespace-nowrap">
                          <Badge variant={isActive ? 'Active' : 'Inactive'}>
                            {isActive ? 'Đang hoạt động' : 'Tạm ngưng'}
                          </Badge>
                        </td>
                        <td className="py-2.5 pl-3 pr-5 text-right whitespace-nowrap">
                          <div className="inline-flex items-center gap-1.5">
                            <Button
                              variant="ghost"
                              size="sm"
                              onClick={() => setViewingCustomer(customer)}
                              title="Xem chi tiết hồ sơ khách hàng"
                            >
                              <Eye className="h-3.5 w-3.5" />
                              <span>Xem</span>
                            </Button>

                            {canManageCustomers && (
                              <>
                                <Button
                                  variant="secondary"
                                  size="sm"
                                  onClick={() => openEditModal(customer)}
                                >
                                  <Edit3 className="h-3.5 w-3.5" />
                                  <span>Sửa</span>
                                </Button>

                                <Button
                                  variant="outline"
                                  size="sm"
                                  onClick={() => {
                                    setStatusTarget(customer);
                                    setStatusNote('');
                                    setStatusError(null);
                                  }}
                                  className={cn(
                                    isActive
                                      ? 'border-amber-200 text-[#D97706] hover:bg-amber-50 hover:text-[#B45309]'
                                      : 'border-emerald-200 text-[#16A34A] hover:bg-emerald-50 hover:text-[#15803D]'
                                  )}
                                >
                                  {isActive ? (
                                    <>
                                      <PauseCircle className="h-3.5 w-3.5" />
                                      <span>Tạm ngưng</span>
                                    </>
                                  ) : (
                                    <>
                                      <PlayCircle className="h-3.5 w-3.5" />
                                      <span>Kích hoạt</span>
                                    </>
                                  )}
                                </Button>
                              </>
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
        </CardContent>
      </Card>

      {/* Modal Xem chi tiết khách hàng */}
      {viewingCustomer && (
        <div
          role="dialog"
          aria-modal="true"
          aria-labelledby="view-customer-title"
          className="fixed inset-0 z-50 flex items-center justify-center bg-slate-900/50 p-4 backdrop-blur-[1px]"
        >
          <div className="w-full max-w-lg rounded-xl border border-[#E2E8F0] bg-white shadow-xl">
            <div className="flex items-start justify-between gap-3 border-b border-[#E2E8F0] px-6 py-4">
              <div>
                <div className="flex items-center gap-2">
                  <span className="text-xs font-bold text-[#1D4ED8]">
                    {viewingCustomer.customerCode}
                  </span>
                  <Badge
                    variant={
                      viewingCustomer.status === 'Active'
                        ? 'Active'
                        : 'Inactive'
                    }
                  >
                    {viewingCustomer.status === 'Active'
                      ? 'Đang hoạt động'
                      : 'Tạm ngưng'}
                  </Badge>
                </div>
                <h2
                  id="view-customer-title"
                  className="mt-1 text-base font-bold text-slate-900"
                >
                  {viewingCustomer.companyName}
                </h2>
              </div>
              <button
                type="button"
                aria-label="Đóng"
                onClick={() => setViewingCustomer(null)}
                className="cursor-pointer rounded-md p-1 text-slate-400 hover:bg-slate-100 hover:text-slate-700"
              >
                <X className="h-4 w-4" />
              </button>
            </div>

            <div className="grid grid-cols-1 gap-3.5 p-6 text-xs sm:grid-cols-2">
              <div>
                <div className="text-slate-500">Mã số thuế</div>
                <div className="mt-0.5 font-mono font-semibold text-slate-900">
                  {viewingCustomer.taxCode}
                </div>
              </div>
              <div>
                <div className="text-slate-500">Người đại diện pháp luật</div>
                <div className="mt-0.5 font-semibold text-slate-900">
                  {viewingCustomer.legalRepresentative || '—'}
                </div>
              </div>
              <div>
                <div className="text-slate-500">Người liên hệ trực tiếp</div>
                <div className="mt-0.5 font-medium text-slate-800">
                  {viewingCustomer.contactPerson || '—'}
                </div>
              </div>
              <div>
                <div className="text-slate-500">Số điện thoại</div>
                <div className="mt-0.5 font-medium text-slate-800">
                  {viewingCustomer.contactPhone || '—'}
                </div>
              </div>
              <div className="sm:col-span-2">
                <div className="text-slate-500">Email liên hệ</div>
                <div className="mt-0.5 font-medium text-slate-800">
                  {viewingCustomer.contactEmail || '—'}
                </div>
              </div>
              <div className="sm:col-span-2">
                <div className="text-slate-500">Địa chỉ trụ sở</div>
                <div className="mt-0.5 font-medium text-slate-800">
                  {viewingCustomer.address || '—'}
                </div>
              </div>
              <div>
                <div className="text-slate-500">Ngày tạo hồ sơ</div>
                <div className="mt-0.5 text-slate-700">
                  {formatDateVN(viewingCustomer.createdAt)}
                </div>
              </div>
              <div>
                <div className="text-slate-500">Cập nhật gần nhất</div>
                <div className="mt-0.5 text-slate-700">
                  {formatDateVN(viewingCustomer.updatedAt)}
                </div>
              </div>
            </div>

            <div className="flex justify-end gap-2 border-t border-[#E2E8F0] px-6 py-3.5">
              {canManageCustomers && (
                <Button
                  variant="secondary"
                  size="sm"
                  onClick={() => {
                    const target = viewingCustomer;
                    setViewingCustomer(null);
                    openEditModal(target);
                  }}
                >
                  <Edit3 className="h-3.5 w-3.5" />
                  Chỉnh sửa
                </Button>
              )}
              <Button size="sm" onClick={() => setViewingCustomer(null)}>
                Đóng
              </Button>
            </div>
          </div>
        </div>
      )}

      {/* Modal Tạo / Sửa khách hàng */}
      {formOpen && (
        <div
          role="dialog"
          aria-modal="true"
          aria-labelledby="customer-form-title"
          className="fixed inset-0 z-50 flex items-center justify-center bg-slate-900/50 p-4 backdrop-blur-[1px]"
        >
          <div className="max-h-[90vh] w-full max-w-2xl overflow-y-auto rounded-xl border border-[#E2E8F0] bg-white shadow-xl">
            <div className="flex items-start justify-between gap-3 border-b border-[#E2E8F0] px-6 py-4">
              <div>
                <h2
                  id="customer-form-title"
                  className="text-base font-bold text-slate-900"
                >
                  {editingCustomer
                    ? 'Cập nhật hồ sơ khách hàng'
                    : 'Thêm khách hàng & đối tác mới'}
                </h2>
                <p className="mt-0.5 text-xs text-slate-500">
                  Nhập đầy đủ thông tin pháp lý và đầu mối liên hệ của doanh
                  nghiệp.
                </p>
              </div>
              <button
                type="button"
                aria-label="Đóng"
                onClick={() => !formSaving && setFormOpen(false)}
                className="cursor-pointer rounded-md p-1 text-slate-400 hover:bg-slate-100 hover:text-slate-700"
              >
                <X className="h-4 w-4" />
              </button>
            </div>

            <form
              noValidate
              onSubmit={handleSaveCustomer}
              className="space-y-4 p-6"
            >
              {formServerError && (
                <Alert variant="danger">{formServerError}</Alert>
              )}

              <div className="grid grid-cols-1 gap-3.5 sm:grid-cols-2">
                <div>
                  <Label htmlFor="cust-code" requiredMarker>
                    Mã khách hàng
                  </Label>
                  <Input
                    id="cust-code"
                    placeholder="VD: KH-ABC-010"
                    value={formValues.customerCode}
                    onChange={(e) =>
                      setFormValues((prev) => ({
                        ...prev,
                        customerCode: e.target.value.toUpperCase(),
                      }))
                    }
                    hasError={!!formErrors.customerCode}
                  />
                  {formErrors.customerCode && (
                    <p className="mt-1 text-xs text-[#DC2626]">
                      {formErrors.customerCode}
                    </p>
                  )}
                </div>

                <div>
                  <Label htmlFor="cust-taxCode" requiredMarker>
                    Mã số thuế
                  </Label>
                  <Input
                    id="cust-taxCode"
                    placeholder="VD: 0312345678"
                    value={formValues.taxCode}
                    onChange={(e) =>
                      setFormValues((prev) => ({
                        ...prev,
                        taxCode: e.target.value,
                      }))
                    }
                    hasError={!!formErrors.taxCode}
                  />
                  {formErrors.taxCode && (
                    <p className="mt-1 text-xs text-[#DC2626]">
                      {formErrors.taxCode}
                    </p>
                  )}
                </div>
              </div>

              <div>
                <Label htmlFor="cust-companyName" requiredMarker>
                  Tên doanh nghiệp
                </Label>
                <Input
                  id="cust-companyName"
                  placeholder="VD: Công ty TNHH Thương mại và Vận tải Toàn Cầu"
                  value={formValues.companyName}
                  onChange={(e) =>
                    setFormValues((prev) => ({
                      ...prev,
                      companyName: e.target.value,
                    }))
                  }
                  hasError={!!formErrors.companyName}
                />
                {formErrors.companyName && (
                  <p className="mt-1 text-xs text-[#DC2626]">
                    {formErrors.companyName}
                  </p>
                )}
              </div>

              <div className="grid grid-cols-1 gap-3.5 sm:grid-cols-2">
                <div>
                  <Label htmlFor="cust-legalRep" requiredMarker>
                    Người đại diện pháp luật
                  </Label>
                  <Input
                    id="cust-legalRep"
                    placeholder="VD: Ông Nguyễn Minh Quân"
                    value={formValues.legalRepresentative}
                    onChange={(e) =>
                      setFormValues((prev) => ({
                        ...prev,
                        legalRepresentative: e.target.value,
                      }))
                    }
                    hasError={!!formErrors.legalRepresentative}
                  />
                  {formErrors.legalRepresentative && (
                    <p className="mt-1 text-xs text-[#DC2626]">
                      {formErrors.legalRepresentative}
                    </p>
                  )}
                </div>

                <div>
                  <Label htmlFor="cust-contactPerson" requiredMarker>
                    Người liên hệ
                  </Label>
                  <Input
                    id="cust-contactPerson"
                    placeholder="VD: Bà Trần Thị Lan"
                    value={formValues.contactPerson}
                    onChange={(e) =>
                      setFormValues((prev) => ({
                        ...prev,
                        contactPerson: e.target.value,
                      }))
                    }
                    hasError={!!formErrors.contactPerson}
                  />
                  {formErrors.contactPerson && (
                    <p className="mt-1 text-xs text-[#DC2626]">
                      {formErrors.contactPerson}
                    </p>
                  )}
                </div>
              </div>

              <div className="grid grid-cols-1 gap-3.5 sm:grid-cols-2">
                <div>
                  <Label htmlFor="cust-email" requiredMarker>
                    Email liên hệ
                  </Label>
                  <Input
                    id="cust-email"
                    type="email"
                    placeholder="VD: lienhe@doanhnghiep.vn"
                    value={formValues.contactEmail}
                    onChange={(e) =>
                      setFormValues((prev) => ({
                        ...prev,
                        contactEmail: e.target.value,
                      }))
                    }
                    hasError={!!formErrors.contactEmail}
                  />
                  {formErrors.contactEmail && (
                    <p className="mt-1 text-xs text-[#DC2626]">
                      {formErrors.contactEmail}
                    </p>
                  )}
                </div>

                <div>
                  <Label htmlFor="cust-phone" requiredMarker>
                    Số điện thoại
                  </Label>
                  <Input
                    id="cust-phone"
                    placeholder="VD: 0909123456"
                    value={formValues.contactPhone}
                    onChange={(e) =>
                      setFormValues((prev) => ({
                        ...prev,
                        contactPhone: e.target.value,
                      }))
                    }
                    hasError={!!formErrors.contactPhone}
                  />
                  {formErrors.contactPhone && (
                    <p className="mt-1 text-xs text-[#DC2626]">
                      {formErrors.contactPhone}
                    </p>
                  )}
                </div>
              </div>

              <div>
                <Label htmlFor="cust-address" requiredMarker>
                  Địa chỉ trụ sở
                </Label>
                <Textarea
                  id="cust-address"
                  rows={2}
                  placeholder="Nhập địa chỉ trụ sở chính ghi trên giấy phép kinh doanh..."
                  value={formValues.address}
                  onChange={(e) =>
                    setFormValues((prev) => ({
                      ...prev,
                      address: e.target.value,
                    }))
                  }
                  hasError={!!formErrors.address}
                />
                {formErrors.address && (
                  <p className="mt-1 text-xs text-[#DC2626]">
                    {formErrors.address}
                  </p>
                )}
              </div>

              <div className="flex items-center justify-end gap-2.5 border-t border-[#E2E8F0] pt-4">
                <Button
                  variant="secondary"
                  disabled={formSaving}
                  onClick={() => setFormOpen(false)}
                >
                  Hủy
                </Button>
                <Button type="submit" disabled={formSaving}>
                  {formSaving ? (
                    <Loader2 className="h-4 w-4 animate-spin" />
                  ) : (
                    <CheckCircle2 className="h-4 w-4" />
                  )}
                  <span>
                    {formSaving
                      ? 'Đang lưu…'
                      : editingCustomer
                        ? 'Lưu thay đổi'
                        : 'Thêm khách hàng'}
                  </span>
                </Button>
              </div>
            </form>
          </div>
        </div>
      )}

      {/* Modal Tạm ngưng / Kích hoạt khách hàng */}
      {statusTarget && (
        <div
          role="dialog"
          aria-modal="true"
          aria-labelledby="customer-status-title"
          className="fixed inset-0 z-50 flex items-center justify-center bg-slate-900/50 p-4 backdrop-blur-[1px]"
        >
          <div className="w-full max-w-md rounded-xl border border-[#E2E8F0] bg-white p-6 shadow-xl space-y-4">
            <div className="flex items-start gap-3">
              <div
                className={cn(
                  'flex h-10 w-10 shrink-0 items-center justify-center rounded-full',
                  statusTarget.status === 'Active'
                    ? 'bg-amber-50 text-[#D97706]'
                    : 'bg-emerald-50 text-[#16A34A]'
                )}
              >
                {statusTarget.status === 'Active' ? (
                  <AlertTriangle className="h-5 w-5" />
                ) : (
                  <PlayCircle className="h-5 w-5" />
                )}
              </div>
              <div className="min-w-0 flex-1">
                <h2
                  id="customer-status-title"
                  className="text-base font-bold text-slate-900"
                >
                  {statusTarget.status === 'Active'
                    ? 'Xác nhận tạm ngưng khách hàng'
                    : 'Kích hoạt lại khách hàng'}
                </h2>
                <p className="mt-1 text-xs leading-relaxed text-slate-600">
                  {statusTarget.status === 'Active'
                    ? `Khách hàng ${statusTarget.companyName} (${statusTarget.customerCode}) sau khi tạm ngưng sẽ không thể chọn khi lập hoặc chỉnh sửa hợp đồng mới.`
                    : `Khôi phục trạng thái hoạt động cho ${statusTarget.companyName} (${statusTarget.customerCode}) để tiếp tục giao dịch hợp đồng.`}
                </p>
              </div>
            </div>

            {statusError && <Alert variant="danger">{statusError}</Alert>}

            <div>
              <Label htmlFor="cust-status-note">Lý do / Ghi chú</Label>
              <Textarea
                id="cust-status-note"
                rows={2}
                placeholder="Nhập ghi chú thay đổi trạng thái (không bắt buộc)..."
                value={statusNote}
                onChange={(e) => setStatusNote(e.target.value)}
              />
            </div>

            <div className="flex items-center justify-end gap-2.5 pt-2">
              <Button
                variant="secondary"
                disabled={statusSaving}
                onClick={() => setStatusTarget(null)}
              >
                Hủy
              </Button>
              <Button
                variant={statusTarget.status === 'Active' ? 'danger' : 'default'}
                disabled={statusSaving}
                onClick={() => void handleConfirmStatusChange()}
              >
                {statusSaving && <Loader2 className="h-4 w-4 animate-spin" />}
                <span>
                  {statusTarget.status === 'Active'
                    ? 'Xác nhận tạm ngưng'
                    : 'Kích hoạt lại'}
                </span>
              </Button>
            </div>
          </div>
        </div>
      )}
    </div>
  );
};
