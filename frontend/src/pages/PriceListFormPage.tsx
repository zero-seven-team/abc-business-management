import React, { useEffect, useMemo, useState } from 'react';
import { useNavigate, useParams, useSearchParams } from 'react-router-dom';
import axios from 'axios';
import {
  AlertTriangle,
  Loader2,
  Plus,
  Save,
  Trash2,
  X,
} from 'lucide-react';
import { Button } from '@/components/ui/button';
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card';
import { Alert } from '@/components/ui/alert';
import { Input } from '@/components/ui/input';
import { Label } from '@/components/ui/label';
import { Select } from '@/components/ui/select';
import { Textarea } from '@/components/ui/textarea';
import { getCustomers } from '@/services/customerService';
import { getContracts } from '@/services/contractService';
import {
  createPriceList,
  getPriceListById,
  getPriceListServiceCatalog,
  updatePriceList,
} from '@/services/priceListService';
import { extractProblemDetails } from '@/services/apiClient';
import type { ContractSummary, Customer } from '@/types/contract';
import {
  getPriceListStatusLabel,
  SERVICE_CATEGORY_LABELS,
  UNIT_OF_MEASURE_LABELS,
  type PriceListDetail,
  type PriceListScopeType,
  type StandardServiceTemplate,
} from '@/types/priceList';
import {
  cn,
  formatCurrencyVND,
  formatDateVN,
  getVietnamTodayDateOnly,
} from '@/lib/utils';

interface PriceListFormRow {
  localId: string;
  serviceCode: string;
  serviceName: string;
  unitOfMeasure: string;
  unitPrice: string;
  vatRate: string;
  description: string;
}

interface PriceListDraftState {
  name: string;
  scopeType: PriceListScopeType;
  customerId: string;
  contractId: string;
  serviceCategory: string;
  validFrom: string;
  validTo: string;
  notes: string;
  items: PriceListFormRow[];
}

function createEmptyRow(): PriceListFormRow {
  return {
    localId: `row-${Date.now()}-${Math.random().toString(36).slice(2, 7)}`,
    serviceCode: '',
    serviceName: '',
    unitOfMeasure: 'CONTAINER',
    unitPrice: '',
    vatRate: '8',
    description: '',
  };
}

export const PriceListFormPage: React.FC = () => {
  const navigate = useNavigate();
  const { id } = useParams<{ id: string }>();
  const [searchParams] = useSearchParams();
  const isEdit = Boolean(id);
  const draftStorageKey = isEdit
    ? `abc_price_list_edit_draft_${id}`
    : 'abc_price_list_create_draft';

  const prefillCustomerId = searchParams.get('customerId') ?? '';
  const prefillContractId = searchParams.get('contractId') ?? '';

  const [customers, setCustomers] = useState<Customer[]>([]);
  const [contracts, setContracts] = useState<ContractSummary[]>([]);
  const [catalogTemplates, setCatalogTemplates] = useState<
    StandardServiceTemplate[]
  >([]);
  const [existingDetail, setExistingDetail] = useState<PriceListDetail | null>(
    null
  );

  const [form, setForm] = useState<PriceListDraftState>(() => {
    const today = getVietnamTodayDateOnly();
    const yearEnd = `${today.slice(0, 4)}-12-31`;
    return {
      name: '',
      scopeType: prefillContractId ? 'Contract' : 'Contract',
      customerId: prefillCustomerId,
      contractId: prefillContractId,
      serviceCategory: 'CONTAINER_OPS',
      validFrom: today,
      validTo: yearEnd >= today ? yearEnd : today,
      notes: '',
      items: [createEmptyRow()],
    };
  });

  const [initialSnapshot, setInitialSnapshot] = useState<string>('');
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [fieldErrors, setFieldErrors] = useState<Record<string, string>>({});
  const [confirmCancelOpen, setConfirmCancelOpen] = useState(false);
  const [restoredDraftNotice, setRestoredDraftNotice] = useState(false);

  const isDirty = useMemo(() => {
    if (!initialSnapshot) return false;
    return JSON.stringify(form) !== initialSnapshot;
  }, [form, initialSnapshot]);

  useEffect(() => {
    const controller = new AbortController();
    setLoading(true);
    setError(null);

    const requests: [
      Promise<Customer[]>,
      Promise<{ items: ContractSummary[] }>,
      Promise<{ standardServices: StandardServiceTemplate[] }>,
      Promise<PriceListDetail | null>,
    ] = [
      getCustomers({ activeOnly: true }, controller.signal),
      getContracts({ page: 1, pageSize: 100 }, controller.signal),
      getPriceListServiceCatalog(controller.signal),
      isEdit && id
        ? getPriceListById(id, controller.signal)
        : Promise.resolve(null),
    ];

    Promise.all(requests)
      .then(([customerList, contractRes, catalog, detail]) => {
        setCustomers(customerList);
        const eligibleContracts = contractRes.items.filter(
          (c) => c.status === 'Active' || c.status === 'Approved'
        );
        setContracts(eligibleContracts);
        setCatalogTemplates(catalog.standardServices);
        setExistingDetail(detail);

        const today = getVietnamTodayDateOnly();
        const yearEnd = `${today.slice(0, 4)}-12-31`;

        let baseForm: PriceListDraftState;
        if (detail) {
          baseForm = {
            name: detail.name,
            scopeType: detail.scopeType,
            customerId: detail.customerId,
            contractId: detail.contractId ?? '',
            serviceCategory: detail.serviceCategory,
            validFrom: detail.validFrom,
            validTo: detail.validTo,
            notes: detail.notes ?? '',
            items: detail.items.map((item) => ({
              localId: item.id,
              serviceCode: item.serviceCode,
              serviceName: item.serviceName,
              unitOfMeasure: item.unitOfMeasure,
              unitPrice: String(item.unitPrice),
              vatRate: String(item.vatRate),
              description: item.description ?? '',
            })),
          };
        } else {
          const matchedContract = prefillContractId
            ? eligibleContracts.find((c) => c.id === prefillContractId)
            : undefined;
          baseForm = {
            name: '',
            scopeType: prefillContractId ? 'Contract' : 'Contract',
            customerId: matchedContract?.customerId ?? prefillCustomerId,
            contractId: prefillContractId,
            serviceCategory: 'CONTAINER_OPS',
            validFrom: matchedContract?.effectiveFrom ?? today,
            validTo:
              matchedContract?.effectiveTo ??
              (yearEnd >= today ? yearEnd : today),
            notes: '',
            items: [createEmptyRow()],
          };
        }

        const baseJson = JSON.stringify(baseForm);
        setInitialSnapshot(baseJson);

        try {
          const savedRaw = sessionStorage.getItem(draftStorageKey);
          if (savedRaw) {
            const parsed = JSON.parse(savedRaw) as PriceListDraftState;
            if (parsed && Array.isArray(parsed.items) && parsed.items.length > 0) {
              setForm(parsed);
              setRestoredDraftNotice(true);
              return;
            }
          }
        } catch {
          // Bỏ qua lỗi đọc sessionStorage
        }

        setForm(baseForm);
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
  }, [id, isEdit, draftStorageKey, prefillCustomerId, prefillContractId]);

  useEffect(() => {
    if (loading || !initialSnapshot) return;
    if (isDirty) {
      try {
        sessionStorage.setItem(draftStorageKey, JSON.stringify(form));
      } catch {
        // Bỏ qua nếu bộ nhớ phiên đầy
      }
    } else {
      sessionStorage.removeItem(draftStorageKey);
    }
  }, [form, isDirty, loading, initialSnapshot, draftStorageKey]);

  useEffect(() => {
    const handleBeforeUnload = (event: BeforeUnloadEvent) => {
      if (isDirty && !saving) {
        event.preventDefault();
        event.returnValue = '';
      }
    };
    window.addEventListener('beforeunload', handleBeforeUnload);
    return () => window.removeEventListener('beforeunload', handleBeforeUnload);
  }, [isDirty, saving]);

  const filteredContracts = useMemo(() => {
    if (!form.customerId) return contracts;
    return contracts.filter((c) => c.customerId === form.customerId);
  }, [contracts, form.customerId]);

  const categoryTemplates = useMemo(
    () =>
      catalogTemplates.filter(
        (t) => t.serviceCategory === form.serviceCategory
      ),
    [catalogTemplates, form.serviceCategory]
  );

  const isScopeLocked = isEdit && (existingDetail?.versionNumber ?? 1) > 1;

  const updateRow = (
    localId: string,
    patch: Partial<PriceListFormRow>
  ) => {
    setForm((prev) => ({
      ...prev,
      items: prev.items.map((row) =>
        row.localId === localId ? { ...row, ...patch } : row
      ),
    }));
  };

  const addTemplateRow = (tpl: StandardServiceTemplate) => {
    setForm((prev) => {
      const exists = prev.items.some(
        (r) => r.serviceCode.trim().toUpperCase() === tpl.serviceCode
      );
      if (exists) return prev;
      const newRow: PriceListFormRow = {
        localId: `tpl-${tpl.serviceCode}-${Date.now()}`,
        serviceCode: tpl.serviceCode,
        serviceName: tpl.serviceName,
        unitOfMeasure: tpl.unitOfMeasure,
        unitPrice: '',
        vatRate: String(tpl.defaultVatRate),
        description: '',
      };
      const hasOnlyBlankRow =
        prev.items.length === 1 &&
        !prev.items[0].serviceCode.trim() &&
        !prev.items[0].serviceName.trim();
      return {
        ...prev,
        items: hasOnlyBlankRow ? [newRow] : [...prev.items, newRow],
      };
    });
  };

  const handleSubmit = async (event: React.FormEvent) => {
    event.preventDefault();
    setError(null);
    const nextFieldErrors: Record<string, string> = {};

    if (form.name.trim().length < 3) {
      nextFieldErrors.name = 'Tên bảng giá phải có tối thiểu 3 ký tự.';
    }
    if (!form.customerId) {
      nextFieldErrors.customerId = 'Vui lòng chọn khách hàng áp dụng.';
    }
    if (form.scopeType === 'Contract' && !form.contractId) {
      nextFieldErrors.contractId = 'Vui lòng chọn hợp đồng áp dụng bảng giá.';
    }
    if (!form.validFrom || !form.validTo || form.validTo < form.validFrom) {
      nextFieldErrors.validTo =
        'Ngày kết thúc hiệu lực phải lớn hơn hoặc bằng ngày bắt đầu.';
    }

    const parsedItems = form.items.map((row, idx) => {
      const price = Number(row.unitPrice);
      const vat = Number(row.vatRate);
      if (row.serviceCode.trim().length < 2) {
        nextFieldErrors[`item_${idx}_code`] = 'Thiếu mã dịch vụ';
      }
      if (row.serviceName.trim().length < 2) {
        nextFieldErrors[`item_${idx}_name`] = 'Thiếu tên dịch vụ';
      }
      if (!Number.isFinite(price) || price <= 0) {
        nextFieldErrors[`item_${idx}_price`] = 'Đơn giá phải lớn hơn 0';
      }
      if (!Number.isFinite(vat) || vat < 0 || vat > 100) {
        nextFieldErrors[`item_${idx}_vat`] = 'VAT từ 0 đến 100%';
      }
      return {
        serviceCode: row.serviceCode.trim().toUpperCase(),
        serviceName: row.serviceName.trim(),
        unitOfMeasure: row.unitOfMeasure,
        unitPrice: price,
        vatRate: vat,
        description: row.description.trim() || null,
      };
    });

    const codes = new Set<string>();
    for (const item of parsedItems) {
      if (item.serviceCode && codes.has(item.serviceCode)) {
        nextFieldErrors.items = `Mã dịch vụ '${item.serviceCode}' bị trùng lặp trong cùng bảng giá.`;
        break;
      }
      codes.add(item.serviceCode);
    }

    if (Object.keys(nextFieldErrors).length > 0) {
      setFieldErrors(nextFieldErrors);
      setError('Vui lòng kiểm tra và hoàn thiện các trường được đánh dấu.');
      return;
    }

    setFieldErrors({});
    setSaving(true);

    try {
      const payload = {
        name: form.name.trim(),
        scopeType: form.scopeType,
        customerId: form.customerId,
        contractId: form.scopeType === 'Contract' ? form.contractId : null,
        serviceCategory: form.serviceCategory,
        validFrom: form.validFrom,
        validTo: form.validTo,
        notes: form.notes.trim() || null,
        items: parsedItems,
      };

      const saved =
        isEdit && id
          ? await updatePriceList(id, {
              ...payload,
              expectedRowVersion: existingDetail?.rowVersion ?? null,
            })
          : await createPriceList(payload);

      sessionStorage.removeItem(draftStorageKey);
      navigate(`/price-lists/${saved.id}`, { replace: true });
    } catch (err) {
      const problem = extractProblemDetails(err);
      setError(problem.detail || problem.title);
    } finally {
      setSaving(false);
    }
  };

  const handleRequestCancel = () => {
    if (isDirty) {
      setConfirmCancelOpen(true);
    } else {
      navigate(isEdit && id ? `/price-lists/${id}` : '/price-lists');
    }
  };

  const handleConfirmDiscard = () => {
    sessionStorage.removeItem(draftStorageKey);
    setConfirmCancelOpen(false);
    navigate(isEdit && id ? `/price-lists/${id}` : '/price-lists');
  };

  const validPricedItemsCount = form.items.filter(
    (r) => Number(r.unitPrice) > 0 && r.serviceCode.trim()
  ).length;
  const averageUnitPrice = useMemo(() => {
    const validPrices = form.items
      .map((r) => Number(r.unitPrice))
      .filter((v) => Number.isFinite(v) && v > 0);
    if (validPrices.length === 0) return 0;
    return Math.round(
      validPrices.reduce((acc, v) => acc + v, 0) / validPrices.length
    );
  }, [form.items]);

  if (loading) {
    return (
      <div className="flex items-center justify-center gap-2 py-16 text-xs text-slate-500">
        <Loader2 className="h-4 w-4 animate-spin text-[#1D4ED8]" />
        <span>Đang tải biểu mẫu bảng giá…</span>
      </div>
    );
  }

  return (
    <form onSubmit={handleSubmit} className="space-y-4 pb-20">
      <div className="flex flex-wrap items-center justify-between gap-2">
        <h1 className="text-xl font-semibold text-slate-900">
          {isEdit ? 'Chỉnh sửa bảng giá dịch vụ' : 'Tạo bảng giá dịch vụ mới'}
        </h1>
        <span className="rounded-md border border-slate-200 bg-white px-2.5 py-1 font-mono text-xs text-slate-600">
          {isEdit && existingDetail
            ? `${existingDetail.priceListCode} · v${existingDetail.versionNumber}`
            : 'Mã tự cấp khi lưu · v1'}
        </span>
      </div>

      {restoredDraftNotice && (
        <Alert variant="info">
          <div className="flex flex-wrap items-center justify-between gap-2">
            <span>Đã khôi phục dữ liệu nhập tạm trước đó của bạn.</span>
            <button
              type="button"
              onClick={() => {
                sessionStorage.removeItem(draftStorageKey);
                setRestoredDraftNotice(false);
                if (initialSnapshot) {
                  setForm(JSON.parse(initialSnapshot) as PriceListDraftState);
                }
              }}
              className="cursor-pointer font-medium text-[#1D4ED8] hover:underline"
            >
              Khôi phục dữ liệu gốc
            </button>
          </div>
        </Alert>
      )}

      {isEdit && existingDetail?.status === 'Rejected' && (
        <Alert variant="info">
          Bảng giá đang ở trạng thái{' '}
          <strong>{getPriceListStatusLabel(existingDetail.status)}</strong>. Sau
          khi lưu chỉnh sửa, bảng giá sẽ chuyển về <strong>Bản nháp</strong> để
          bạn kiểm tra lại và gửi trình duyệt vòng mới.
        </Alert>
      )}

      {error && <Alert variant="danger">{error}</Alert>}

      <div className="grid grid-cols-1 gap-4 lg:grid-cols-12">
        <div className="space-y-4 lg:col-span-8">
          {/* Card 1: Thông tin phạm vi & hiệu lực */}
          <Card>
            <CardHeader className="pb-3">
              <CardTitle className="text-sm font-semibold text-slate-900">
                Thông tin chung &amp; Phạm vi áp dụng
              </CardTitle>
            </CardHeader>
            <CardContent className="space-y-4 text-xs">
              <div className="space-y-1.5">
                <Label htmlFor="pl-name">
                  Tên bảng giá <span className="text-[#DC2626]">*</span>
                </Label>
                <Input
                  id="pl-name"
                  value={form.name}
                  onChange={(e) =>
                    setForm((prev) => ({ ...prev, name: e.target.value }))
                  }
                  placeholder="Ví dụ: Bảng giá khai thác Container cảng Cát Lái 2026"
                  className={cn(fieldErrors.name && 'border-red-400')}
                />
                {fieldErrors.name && (
                  <p className="text-[11px] text-[#DC2626]">
                    {fieldErrors.name}
                  </p>
                )}
              </div>

              <div className="grid grid-cols-1 gap-3 sm:grid-cols-2">
                <div className="space-y-1.5">
                  <Label>
                    Phạm vi áp dụng <span className="text-[#DC2626]">*</span>
                  </Label>
                  <div className="grid grid-cols-2 gap-2">
                    {(['Contract', 'Customer'] as PriceListScopeType[]).map(
                      (scope) => (
                        <button
                          key={scope}
                          type="button"
                          disabled={isScopeLocked}
                          onClick={() =>
                            setForm((prev) => ({
                              ...prev,
                              scopeType: scope,
                              contractId:
                                scope === 'Customer' ? '' : prev.contractId,
                            }))
                          }
                          className={cn(
                            'h-9 cursor-pointer rounded-lg border px-3 text-xs font-medium transition-colors whitespace-nowrap',
                            form.scopeType === scope
                              ? 'border-[#1D4ED8] bg-blue-50/80 text-[#1D4ED8]'
                              : 'border-slate-200 bg-white text-slate-600 hover:bg-slate-50',
                            isScopeLocked && 'cursor-not-allowed opacity-60'
                          )}
                        >
                          {scope === 'Contract'
                            ? 'Theo hợp đồng'
                            : 'Theo khách hàng'}
                        </button>
                      )
                    )}
                  </div>
                </div>

                <div className="space-y-1.5">
                  <Label htmlFor="pl-category">
                    Nhóm dịch vụ <span className="text-[#DC2626]">*</span>
                  </Label>
                  <Select
                    id="pl-category"
                    disabled={isScopeLocked}
                    value={form.serviceCategory}
                    onChange={(e) =>
                      setForm((prev) => ({
                        ...prev,
                        serviceCategory: e.target.value,
                      }))
                    }
                    className="h-9 text-xs"
                  >
                    {Object.entries(SERVICE_CATEGORY_LABELS).map(
                      ([code, label]) => (
                        <option key={code} value={code}>
                          {label}
                        </option>
                      )
                    )}
                  </Select>
                </div>
              </div>

              <div className="grid grid-cols-1 gap-3 sm:grid-cols-2">
                <div className="space-y-1.5">
                  <Label htmlFor="pl-customer">
                    Khách hàng <span className="text-[#DC2626]">*</span>
                  </Label>
                  <Select
                    id="pl-customer"
                    disabled={isScopeLocked}
                    value={form.customerId}
                    onChange={(e) => {
                      const nextCust = e.target.value;
                      setForm((prev) => ({
                        ...prev,
                        customerId: nextCust,
                        contractId: '',
                      }));
                    }}
                    className={cn(
                      'h-9 text-xs',
                      fieldErrors.customerId && 'border-red-400'
                    )}
                  >
                    <option value="">-- Chọn khách hàng đang hoạt động --</option>
                    {customers.map((c) => (
                      <option key={c.id} value={c.id}>
                        {c.customerCode} · {c.companyName}
                      </option>
                    ))}
                  </Select>
                  {fieldErrors.customerId && (
                    <p className="text-[11px] text-[#DC2626]">
                      {fieldErrors.customerId}
                    </p>
                  )}
                </div>

                {form.scopeType === 'Contract' && (
                  <div className="space-y-1.5">
                    <Label htmlFor="pl-contract">
                      Hợp đồng áp dụng <span className="text-[#DC2626]">*</span>
                    </Label>
                    <Select
                      id="pl-contract"
                      disabled={isScopeLocked}
                      value={form.contractId}
                      onChange={(e) => {
                        const selectedId = e.target.value;
                        const matched = contracts.find(
                          (c) => c.id === selectedId
                        );
                        setForm((prev) => ({
                          ...prev,
                          contractId: selectedId,
                          customerId: matched?.customerId ?? prev.customerId,
                        }));
                      }}
                      className={cn(
                        'h-9 text-xs',
                        fieldErrors.contractId && 'border-red-400'
                      )}
                    >
                      <option value="">
                        -- Chọn hợp đồng Đã duyệt / Đang hiệu lực --
                      </option>
                      {filteredContracts.map((c) => (
                        <option key={c.id} value={c.id}>
                          {c.contractCode} · {c.contractName}
                        </option>
                      ))}
                    </Select>
                    {fieldErrors.contractId && (
                      <p className="text-[11px] text-[#DC2626]">
                        {fieldErrors.contractId}
                      </p>
                    )}
                  </div>
                )}
              </div>

              <div className="grid grid-cols-1 gap-3 sm:grid-cols-2">
                <div className="space-y-1.5">
                  <Label htmlFor="pl-valid-from">
                    Hiệu lực từ ngày <span className="text-[#DC2626]">*</span>
                  </Label>
                  <Input
                    id="pl-valid-from"
                    type="date"
                    value={form.validFrom}
                    onChange={(e) =>
                      setForm((prev) => ({
                        ...prev,
                        validFrom: e.target.value,
                      }))
                    }
                    className="h-9 text-xs"
                  />
                </div>

                <div className="space-y-1.5">
                  <Label htmlFor="pl-valid-to">
                    Hiệu lực đến ngày <span className="text-[#DC2626]">*</span>
                  </Label>
                  <Input
                    id="pl-valid-to"
                    type="date"
                    value={form.validTo}
                    onChange={(e) =>
                      setForm((prev) => ({ ...prev, validTo: e.target.value }))
                    }
                    className={cn(
                      'h-9 text-xs',
                      fieldErrors.validTo && 'border-red-400'
                    )}
                  />
                  {fieldErrors.validTo && (
                    <p className="text-[11px] text-[#DC2626]">
                      {fieldErrors.validTo}
                    </p>
                  )}
                </div>
              </div>

              <div className="space-y-1.5">
                <Label htmlFor="pl-notes">Ghi chú bảng giá (tùy chọn)</Label>
                <Textarea
                  id="pl-notes"
                  rows={2}
                  maxLength={1000}
                  value={form.notes}
                  onChange={(e) =>
                    setForm((prev) => ({ ...prev, notes: e.target.value }))
                  }
                  placeholder="Ghi chú phạm vi áp dụng, điều kiện phụ phí hoặc lý do điều chỉnh giá..."
                />
              </div>
            </CardContent>
          </Card>

          {/* Card 2: Danh mục đơn giá */}
          <Card>
            <CardHeader className="flex flex-row items-center justify-between gap-2 pb-3">
              <CardTitle className="text-sm font-semibold text-slate-900">
                Danh mục đơn giá dịch vụ (Đơn vị tiền tệ: VND)
              </CardTitle>
              <Button
                type="button"
                variant="secondary"
                size="sm"
                onClick={() =>
                  setForm((prev) => ({
                    ...prev,
                    items: [...prev.items, createEmptyRow()],
                  }))
                }
              >
                <Plus className="h-3.5 w-3.5" />
                <span>Thêm hạng mục</span>
              </Button>
            </CardHeader>
            <CardContent className="space-y-3 text-xs">
              {categoryTemplates.length > 0 && (
                <div className="flex flex-wrap items-center gap-1.5 rounded-lg border border-slate-200/80 bg-[#F8FAFC] px-3 py-2">
                  <span className="text-[11px] font-medium text-slate-500">
                    Thêm nhanh từ danh mục chuẩn:
                  </span>
                  {categoryTemplates.map((tpl) => (
                    <button
                      key={tpl.serviceCode}
                      type="button"
                      onClick={() => addTemplateRow(tpl)}
                      className="cursor-pointer rounded-md border border-slate-200 bg-white px-2 py-0.5 text-[11px] font-medium text-slate-700 hover:border-[#1D4ED8] hover:text-[#1D4ED8]"
                    >
                      + {tpl.serviceCode}
                    </button>
                  ))}
                </div>
              )}

              {fieldErrors.items && (
                <Alert variant="danger">{fieldErrors.items}</Alert>
              )}

              <div className="space-y-3">
                {form.items.map((row, idx) => (
                  <div
                    key={row.localId}
                    className="rounded-lg border border-slate-200/90 bg-[#F8FAFC]/70 p-3"
                  >
                    <div className="mb-2 flex items-center justify-between">
                      <span className="font-mono text-[11px] font-medium text-slate-500">
                        Hạng mục #{idx + 1}
                      </span>
                      {form.items.length > 1 && (
                        <button
                          type="button"
                          onClick={() =>
                            setForm((prev) => ({
                              ...prev,
                              items: prev.items.filter(
                                (item) => item.localId !== row.localId
                              ),
                            }))
                          }
                          className="cursor-pointer rounded p-1 text-slate-400 hover:bg-red-50 hover:text-[#DC2626]"
                          title="Xóa dòng dịch vụ"
                        >
                          <Trash2 className="h-3.5 w-3.5" />
                        </button>
                      )}
                    </div>

                    <div className="grid grid-cols-1 gap-2.5 sm:grid-cols-12">
                      <div className="space-y-1 sm:col-span-3">
                        <Label>Mã dịch vụ *</Label>
                        <Input
                          value={row.serviceCode}
                          onChange={(e) =>
                            updateRow(row.localId, {
                              serviceCode: e.target.value.toUpperCase(),
                            })
                          }
                          placeholder="DV-CONT-20"
                          className={cn(
                            'h-9 font-mono text-xs',
                            fieldErrors[`item_${idx}_code`] && 'border-red-400'
                          )}
                        />
                      </div>

                      <div className="space-y-1 sm:col-span-5">
                        <Label>Tên dịch vụ *</Label>
                        <Input
                          value={row.serviceName}
                          onChange={(e) =>
                            updateRow(row.localId, {
                              serviceName: e.target.value,
                            })
                          }
                          placeholder="Khai thác nâng hạ container 20ft"
                          className={cn(
                            'h-9 text-xs',
                            fieldErrors[`item_${idx}_name`] && 'border-red-400'
                          )}
                        />
                      </div>

                      <div className="space-y-1 sm:col-span-4">
                        <Label>Đơn vị tính *</Label>
                        <Select
                          value={row.unitOfMeasure}
                          onChange={(e) =>
                            updateRow(row.localId, {
                              unitOfMeasure: e.target.value,
                            })
                          }
                          className="h-9 text-xs"
                        >
                          {Object.entries(UNIT_OF_MEASURE_LABELS).map(
                            ([code, label]) => (
                              <option key={code} value={code}>
                                {label}
                              </option>
                            )
                          )}
                        </Select>
                      </div>

                      <div className="space-y-1 sm:col-span-4">
                        <Label>Đơn giá (VND) *</Label>
                        <div className="relative">
                          <Input
                            type="number"
                            min="1"
                            step="any"
                            value={row.unitPrice}
                            onChange={(e) =>
                              updateRow(row.localId, {
                                unitPrice: e.target.value,
                              })
                            }
                            placeholder="1200000"
                            className={cn(
                              'h-9 pr-10 text-right font-mono text-xs tabular-nums',
                              fieldErrors[`item_${idx}_price`] &&
                                'border-red-400'
                            )}
                          />
                          <span className="pointer-events-none absolute right-3 top-1/2 -translate-y-1/2 text-[11px] font-medium text-slate-400">
                            ₫
                          </span>
                        </div>
                      </div>

                      <div className="space-y-1 sm:col-span-2">
                        <Label>VAT (%)</Label>
                        <Input
                          type="number"
                          min="0"
                          max="100"
                          step="0.5"
                          value={row.vatRate}
                          onChange={(e) =>
                            updateRow(row.localId, { vatRate: e.target.value })
                          }
                          className={cn(
                            'h-9 text-right font-mono text-xs tabular-nums',
                            fieldErrors[`item_${idx}_vat`] && 'border-red-400'
                          )}
                        />
                      </div>

                      <div className="space-y-1 sm:col-span-6">
                        <Label>Diễn giải (tùy chọn)</Label>
                        <Input
                          value={row.description}
                          onChange={(e) =>
                            updateRow(row.localId, {
                              description: e.target.value,
                            })
                          }
                          placeholder="Điều kiện áp dụng cụ thể..."
                          className="h-9 text-xs"
                        />
                      </div>
                    </div>
                  </div>
                ))}
              </div>
            </CardContent>
          </Card>
        </div>

        {/* Sticky right summary */}
        <div className="lg:col-span-4">
          <div className="space-y-4 lg:sticky lg:top-[72px]">
            <Card>
              <CardHeader className="pb-2.5">
                <CardTitle className="text-sm font-semibold text-slate-900">
                  Tóm tắt bảng giá
                </CardTitle>
              </CardHeader>
              <CardContent className="space-y-2.5 text-xs">
                <div className="flex items-center justify-between border-b border-slate-100 pb-2">
                  <span className="text-slate-500">Phạm vi áp dụng</span>
                  <span className="font-medium text-slate-900">
                    {form.scopeType === 'Contract'
                      ? 'Theo hợp đồng'
                      : 'Theo khách hàng'}
                  </span>
                </div>
                <div className="flex items-center justify-between border-b border-slate-100 pb-2">
                  <span className="text-slate-500">Nhóm dịch vụ</span>
                  <span className="font-medium text-slate-900">
                    {SERVICE_CATEGORY_LABELS[form.serviceCategory] ??
                      form.serviceCategory}
                  </span>
                </div>
                <div className="flex items-center justify-between border-b border-slate-100 pb-2">
                  <span className="text-slate-500">Hiệu lực</span>
                  <span className="font-mono text-[11px] font-medium text-slate-800 tabular-nums">
                    {formatDateVN(form.validFrom)} – {formatDateVN(form.validTo)}
                  </span>
                </div>
                <div className="flex items-center justify-between border-b border-slate-100 pb-2">
                  <span className="text-slate-500">Số hạng mục hợp lệ</span>
                  <span className="font-mono font-semibold text-[#1D4ED8] tabular-nums">
                    {validPricedItemsCount}/{form.items.length} dịch vụ
                  </span>
                </div>
                <div className="flex items-center justify-between">
                  <span className="text-slate-500">Đơn giá trung bình</span>
                  <span className="font-mono font-semibold text-slate-900 tabular-nums">
                    {averageUnitPrice > 0
                      ? formatCurrencyVND(averageUnitPrice)
                      : '—'}
                  </span>
                </div>
              </CardContent>
            </Card>
          </div>
        </div>
      </div>

      {/* Sticky Action Bar */}
      <div className="fixed inset-x-0 bottom-0 z-20 border-t border-slate-200 bg-white/95 px-4 py-3 backdrop-blur md:left-[240px] md:px-6">
        <div className="mx-auto flex max-w-[1280px] items-center justify-end gap-2.5">
          <Button
            type="button"
            variant="secondary"
            onClick={handleRequestCancel}
            disabled={saving}
          >
            Hủy
          </Button>
          <Button
            type="submit"
            disabled={saving}
            data-testid="btn-save-price-list"
          >
            {saving ? (
              <Loader2 className="h-4 w-4 animate-spin" />
            ) : (
              <Save className="h-4 w-4" />
            )}
            <span>{isEdit ? 'Lưu thay đổi' : 'Lưu bảng giá'}</span>
          </Button>
        </div>
      </div>

      {/* Confirm Discard Modal */}
      {confirmCancelOpen && (
        <div
          className="fixed inset-0 z-50 flex items-center justify-center bg-slate-900/45 p-4"
          role="dialog"
          aria-modal="true"
        >
          <div className="w-full max-w-md rounded-xl border border-slate-200 bg-white shadow-xl">
            <div className="flex items-center justify-between border-b border-slate-200/80 px-5 py-3.5">
              <div className="flex items-center gap-2 font-semibold text-slate-900">
                <AlertTriangle className="h-4 w-4 text-[#D97706]" />
                <span>Xác nhận rời khỏi biểu mẫu</span>
              </div>
              <button
                type="button"
                onClick={() => setConfirmCancelOpen(false)}
                className="cursor-pointer rounded p-1 text-slate-400 hover:bg-slate-100"
              >
                <X className="h-4 w-4" />
              </button>
            </div>
            <div className="px-5 py-4 text-xs text-slate-600">
              Bạn đang có thay đổi chưa được lưu. Nếu rời khỏi trang, toàn bộ dữ
              liệu nháp của bảng giá này sẽ bị hủy bỏ.
            </div>
            <div className="flex items-center justify-end gap-2 border-t border-slate-200/80 bg-[#F8FAFC] px-5 py-3">
              <Button
                type="button"
                variant="secondary"
                onClick={() => setConfirmCancelOpen(false)}
              >
                Tiếp tục nhập
              </Button>
              <Button
                type="button"
                variant="danger"
                onClick={handleConfirmDiscard}
              >
                Hủy thay đổi
              </Button>
            </div>
          </div>
        </div>
      )}
    </form>
  );
};
