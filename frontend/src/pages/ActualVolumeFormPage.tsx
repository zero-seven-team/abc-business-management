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
import { getContracts } from '@/services/contractService';
import { getPriceListServiceCatalog } from '@/services/priceListService';
import {
  createActualVolume,
  getActualVolumeById,
  getSuggestedServicesForContract,
  updateActualVolume,
} from '@/services/actualVolumeService';
import { extractProblemDetails } from '@/services/apiClient';
import type { ContractSummary } from '@/types/contract';
import {
  SERVICE_CATEGORY_LABELS,
  UNIT_OF_MEASURE_LABELS,
  type StandardServiceTemplate,
} from '@/types/priceList';
import {
  computeClampedPeriodBounds,
  formatQuantityVN,
  type ActualVolumeDetail,
  type ContractSuggestedServicesResponse,
  type SuggestedServiceItem,
} from '@/types/actualVolume';
import {
  cn,
  formatCurrencyVND,
  formatDateVN,
  getVietnamTodayDateOnly,
} from '@/lib/utils';

interface VolumeFormRow {
  localId: string;
  serviceCode: string;
  serviceName: string;
  serviceCategory: string;
  unitOfMeasure: string;
  quantity: string;
  operationDate: string;
  referenceNo: string;
  notes: string;
  priceListItemId: string;
}

interface VolumeDraftState {
  contractId: string;
  billingPeriod: string;
  periodFrom: string;
  periodTo: string;
  notes: string;
  items: VolumeFormRow[];
}

function createEmptyVolumeRow(): VolumeFormRow {
  return {
    localId: `vol-${Date.now()}-${Math.random().toString(36).slice(2, 7)}`,
    serviceCode: '',
    serviceName: '',
    serviceCategory: 'CONTAINER_OPS',
    unitOfMeasure: 'CONTAINER',
    quantity: '',
    operationDate: '',
    referenceNo: '',
    notes: '',
    priceListItemId: '',
  };
}

export const ActualVolumeFormPage: React.FC = () => {
  const navigate = useNavigate();
  const { id } = useParams<{ id: string }>();
  const [searchParams] = useSearchParams();
  const isEdit = Boolean(id);
  const draftStorageKey = isEdit
    ? `abc_actual_volume_edit_draft_${id}`
    : 'abc_actual_volume_create_draft';
  const prefillContractId = searchParams.get('contractId') ?? '';

  const [contracts, setContracts] = useState<ContractSummary[]>([]);
  const [catalogTemplates, setCatalogTemplates] = useState<
    StandardServiceTemplate[]
  >([]);
  const [suggestedServices, setSuggestedServices] =
    useState<ContractSuggestedServicesResponse | null>(null);
  const [loadingSuggested, setLoadingSuggested] = useState(false);
  const [existingDetail, setExistingDetail] =
    useState<ActualVolumeDetail | null>(null);

  const [form, setForm] = useState<VolumeDraftState>(() => {
    const today = getVietnamTodayDateOnly();
    const period = today.slice(0, 7);
    const bounds = computeClampedPeriodBounds(period);
    return {
      contractId: prefillContractId,
      billingPeriod: period,
      periodFrom: bounds?.periodFrom ?? today,
      periodTo: bounds?.periodTo ?? today,
      notes: '',
      items: [createEmptyVolumeRow()],
    };
  });

  const [initialSnapshot, setInitialSnapshot] = useState('');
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

    Promise.all([
      getContracts({ status: 'Active', page: 1, pageSize: 100 }, controller.signal),
      getPriceListServiceCatalog(controller.signal),
      isEdit && id
        ? getActualVolumeById(id, controller.signal)
        : Promise.resolve(null),
    ])
      .then(([contractRes, catalog, detail]) => {
        setContracts(contractRes.items);
        setCatalogTemplates(catalog.standardServices);
        setExistingDetail(detail);

        const today = getVietnamTodayDateOnly();
        const defaultPeriod = today.slice(0, 7);

        let baseForm: VolumeDraftState;
        if (detail) {
          baseForm = {
            contractId: detail.contractId,
            billingPeriod: detail.billingPeriod,
            periodFrom: detail.periodFrom,
            periodTo: detail.periodTo,
            notes: detail.notes ?? '',
            items: detail.items.map((item) => ({
              localId: item.id,
              serviceCode: item.serviceCode,
              serviceName: item.serviceName,
              serviceCategory: item.serviceCategory,
              unitOfMeasure: item.unitOfMeasure,
              quantity: String(item.quantity),
              operationDate: item.operationDate ?? '',
              referenceNo: item.referenceNo ?? '',
              notes: item.notes ?? '',
              priceListItemId: item.priceListItemId ?? '',
            })),
          };
        } else {
          const matchedContract = prefillContractId
            ? contractRes.items.find((c) => c.id === prefillContractId)
            : undefined;
          const clamped = computeClampedPeriodBounds(
            defaultPeriod,
            matchedContract?.effectiveFrom,
            matchedContract?.effectiveTo
          );
          baseForm = {
            contractId: prefillContractId,
            billingPeriod: defaultPeriod,
            periodFrom: clamped?.periodFrom ?? today,
            periodTo: clamped?.periodTo ?? today,
            notes: '',
            items: [createEmptyVolumeRow()],
          };
        }

        setInitialSnapshot(JSON.stringify(baseForm));

        try {
          const savedRaw = sessionStorage.getItem(draftStorageKey);
          if (savedRaw) {
            const parsed = JSON.parse(savedRaw) as VolumeDraftState;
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
        if (!controller.signal.aborted) setLoading(false);
      });

    return () => controller.abort();
  }, [id, isEdit, draftStorageKey, prefillContractId]);

  useEffect(() => {
    if (loading || !initialSnapshot) return;
    if (isDirty) {
      try {
        sessionStorage.setItem(draftStorageKey, JSON.stringify(form));
      } catch {
        // Bỏ qua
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

  const selectedContract = useMemo(
    () => contracts.find((c) => c.id === form.contractId) ?? null,
    [contracts, form.contractId]
  );

  // Tải danh sách dịch vụ gợi ý từ bảng giá hiệu lực của hợp đồng/khách hàng (ưu tiên Contract > Customer)
  useEffect(() => {
    if (!form.contractId) {
      setSuggestedServices(null);
      return;
    }

    const controller = new AbortController();
    setLoadingSuggested(true);

    getSuggestedServicesForContract(
      form.contractId,
      form.periodFrom || undefined,
      controller.signal
    )
      .then((res) => {
        setSuggestedServices(res);
      })
      .catch((err) => {
        if (axios.isCancel(err)) return;
        setSuggestedServices(null);
      })
      .finally(() => {
        if (!controller.signal.aborted) {
          setLoadingSuggested(false);
        }
      });

    return () => controller.abort();
  }, [form.contractId, form.periodFrom]);

  const handleContractOrPeriodChange = (
    nextContractId: string,
    nextPeriod: string
  ) => {
    const matched = contracts.find((c) => c.id === nextContractId);
    const bounds = computeClampedPeriodBounds(
      nextPeriod,
      matched?.effectiveFrom,
      matched?.effectiveTo
    );
    setForm((prev) => ({
      ...prev,
      contractId: nextContractId,
      billingPeriod: nextPeriod,
      periodFrom: bounds?.periodFrom ?? prev.periodFrom,
      periodTo: bounds?.periodTo ?? prev.periodTo,
    }));
  };

  const updateRow = (localId: string, patch: Partial<VolumeFormRow>) => {
    setForm((prev) => ({
      ...prev,
      items: prev.items.map((r) =>
        r.localId === localId ? { ...r, ...patch } : r
      ),
    }));
  };

  const addSuggestedServiceRow = (item: SuggestedServiceItem) => {
    setForm((prev) => {
      const newRow: VolumeFormRow = {
        localId: `sug-${item.serviceCode}-${Date.now()}`,
        serviceCode: item.serviceCode,
        serviceName: item.serviceName,
        serviceCategory: item.serviceCategory,
        unitOfMeasure: item.unitOfMeasure,
        quantity: '',
        operationDate: prev.periodFrom,
        referenceNo: '',
        notes: '',
        priceListItemId: item.priceListItemId ?? '',
      };
      const hasOnlyBlank =
        prev.items.length === 1 &&
        !prev.items[0].serviceCode.trim() &&
        !prev.items[0].serviceName.trim();
      return {
        ...prev,
        items: hasOnlyBlank ? [newRow] : [...prev.items, newRow],
      };
    });
  };

  const addTemplateRow = (tpl: StandardServiceTemplate) => {
    setForm((prev) => {
      const newRow: VolumeFormRow = {
        localId: `tpl-${tpl.serviceCode}-${Date.now()}`,
        serviceCode: tpl.serviceCode,
        serviceName: tpl.serviceName,
        serviceCategory: tpl.serviceCategory,
        unitOfMeasure: tpl.unitOfMeasure,
        quantity: '',
        operationDate: prev.periodFrom,
        referenceNo: '',
        notes: '',
        priceListItemId: '',
      };
      const hasOnlyBlank =
        prev.items.length === 1 &&
        !prev.items[0].serviceCode.trim() &&
        !prev.items[0].serviceName.trim();
      return {
        ...prev,
        items: hasOnlyBlank ? [newRow] : [...prev.items, newRow],
      };
    });
  };

  const handleSubmit = async (event: React.FormEvent) => {
    event.preventDefault();
    setError(null);
    const nextErrors: Record<string, string> = {};

    if (!isEdit && !form.contractId) {
      nextErrors.contractId = 'Vui lòng chọn hợp đồng đang hiệu lực.';
    }
    if (!/^\d{4}-(0[1-9]|1[0-2])$/.test(form.billingPeriod)) {
      nextErrors.billingPeriod = 'Vui lòng chọn kỳ vận hành hợp lệ.';
    }
    if (!form.periodFrom || !form.periodTo || form.periodTo < form.periodFrom) {
      nextErrors.periodTo = 'Ngày kết thúc phải lớn hơn hoặc bằng ngày bắt đầu.';
    }

    const parsedItems = form.items.map((row, idx) => {
      const qty = Number(row.quantity);
      if (row.serviceCode.trim().length < 2) {
        nextErrors[`item_${idx}_code`] = 'Thiếu mã dịch vụ';
      }
      if (row.serviceName.trim().length < 2) {
        nextErrors[`item_${idx}_name`] = 'Thiếu tên dịch vụ';
      }
      if (!Number.isFinite(qty) || qty <= 0) {
        nextErrors[`item_${idx}_qty`] = 'Số lượng phải lớn hơn 0';
      }
      return {
        serviceCode: row.serviceCode.trim().toUpperCase(),
        serviceName: row.serviceName.trim(),
        serviceCategory: row.serviceCategory,
        unitOfMeasure: row.unitOfMeasure,
        quantity: qty,
        operationDate: row.operationDate || null,
        referenceNo: row.referenceNo.trim() || null,
        notes: row.notes.trim() || null,
        priceListItemId: row.priceListItemId || null,
      };
    });

    if (Object.keys(nextErrors).length > 0) {
      setFieldErrors(nextErrors);
      setError('Vui lòng kiểm tra và hoàn thiện các trường sản lượng bắt buộc.');
      return;
    }

    setFieldErrors({});
    setSaving(true);
    try {
      const saved =
        isEdit && id
          ? await updateActualVolume(id, {
              periodFrom: form.periodFrom,
              periodTo: form.periodTo,
              notes: form.notes.trim() || null,
              expectedRowVersion: existingDetail?.rowVersion ?? null,
              items: parsedItems,
            })
          : await createActualVolume({
              contractId: form.contractId,
              billingPeriod: form.billingPeriod,
              periodFrom: form.periodFrom,
              periodTo: form.periodTo,
              notes: form.notes.trim() || null,
              items: parsedItems,
            });

      sessionStorage.removeItem(draftStorageKey);
      navigate(`/actual-volumes/${saved.id}`, { replace: true });
    } catch (err) {
      const problem = extractProblemDetails(err);
      setError(problem.detail || problem.title);
    } finally {
      setSaving(false);
    }
  };

  const summaryByUnit = useMemo(() => {
    const map = new Map<string, number>();
    for (const row of form.items) {
      const qty = Number(row.quantity);
      if (Number.isFinite(qty) && qty > 0) {
        map.set(row.unitOfMeasure, (map.get(row.unitOfMeasure) ?? 0) + qty);
      }
    }
    return Array.from(map.entries());
  }, [form.items]);

  const handleRequestCancel = () => {
    if (isDirty) {
      setConfirmCancelOpen(true);
    } else {
      navigate(isEdit && id ? `/actual-volumes/${id}` : '/actual-volumes');
    }
  };

  if (loading) {
    return (
      <div className="flex items-center justify-center gap-2 py-16 text-xs text-slate-500">
        <Loader2 className="h-4 w-4 animate-spin text-[#1D4ED8]" />
        <span>Đang tải biểu mẫu ghi nhận sản lượng…</span>
      </div>
    );
  }

  return (
    <form onSubmit={handleSubmit} className="space-y-4 pb-20">
      <div className="flex flex-wrap items-center justify-between gap-2">
        <h1 className="text-xl font-semibold text-slate-900">
          {isEdit
            ? 'Chỉnh sửa sản lượng thực tế'
            : 'Ghi nhận sản lượng thực tế mới'}
        </h1>
        <span className="rounded-md border border-slate-200 bg-white px-2.5 py-1 font-mono text-xs text-slate-600">
          {isEdit && existingDetail
            ? `${existingDetail.volumeCode} · Kỳ ${existingDetail.billingPeriod}`
            : 'Mã tự cấp khi lưu'}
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
                  setForm(JSON.parse(initialSnapshot) as VolumeDraftState);
                }
              }}
              className="cursor-pointer font-medium text-[#1D4ED8] hover:underline"
            >
              Khôi phục dữ liệu gốc
            </button>
          </div>
        </Alert>
      )}

      {error && <Alert variant="danger">{error}</Alert>}

      <div className="grid grid-cols-1 gap-4 lg:grid-cols-12">
        <div className="space-y-4 lg:col-span-8">
          <Card>
            <CardHeader className="pb-3">
              <CardTitle className="text-sm font-semibold text-slate-900">
                Thông tin hợp đồng &amp; Kỳ vận hành
              </CardTitle>
            </CardHeader>
            <CardContent className="space-y-4 text-xs">
              <div className="grid grid-cols-1 gap-3 sm:grid-cols-2">
                <div className="space-y-1.5">
                  <Label htmlFor="vol-contract">
                    Hợp đồng đang hiệu lực{' '}
                    <span className="text-[#DC2626]">*</span>
                  </Label>
                  {isEdit && existingDetail ? (
                    <div className="flex h-9 items-center rounded-lg border border-slate-200 bg-slate-50 px-3 font-medium text-slate-800">
                      <span className="truncate">
                        {existingDetail.contractCode} ·{' '}
                        {existingDetail.customerName}
                      </span>
                    </div>
                  ) : (
                    <Select
                      id="vol-contract"
                      value={form.contractId}
                      onChange={(e) =>
                        handleContractOrPeriodChange(
                          e.target.value,
                          form.billingPeriod
                        )
                      }
                      className={cn(
                        'h-9 text-xs',
                        fieldErrors.contractId && 'border-red-400'
                      )}
                    >
                      <option value="">-- Chọn hợp đồng Đang hiệu lực --</option>
                      {contracts.map((c) => (
                        <option key={c.id} value={c.id}>
                          {c.contractCode} · {c.customerName}
                        </option>
                      ))}
                    </Select>
                  )}
                  {fieldErrors.contractId && (
                    <p className="text-[11px] text-[#DC2626]">
                      {fieldErrors.contractId}
                    </p>
                  )}
                </div>

                <div className="space-y-1.5">
                  <Label htmlFor="vol-period">
                    Kỳ vận hành (Tháng/Năm){' '}
                    <span className="text-[#DC2626]">*</span>
                  </Label>
                  <Input
                    id="vol-period"
                    type="month"
                    disabled={isEdit}
                    value={form.billingPeriod}
                    onChange={(e) =>
                      handleContractOrPeriodChange(
                        form.contractId,
                        e.target.value
                      )
                    }
                    className="h-9 text-xs"
                  />
                </div>
              </div>

              <div className="grid grid-cols-1 gap-3 sm:grid-cols-2">
                <div className="space-y-1.5">
                  <Label htmlFor="vol-from">
                    Từ ngày <span className="text-[#DC2626]">*</span>
                  </Label>
                  <Input
                    id="vol-from"
                    type="date"
                    value={form.periodFrom}
                    onChange={(e) =>
                      setForm((prev) => ({
                        ...prev,
                        periodFrom: e.target.value,
                      }))
                    }
                    className="h-9 text-xs"
                  />
                </div>
                <div className="space-y-1.5">
                  <Label htmlFor="vol-to">
                    Đến ngày <span className="text-[#DC2626]">*</span>
                  </Label>
                  <Input
                    id="vol-to"
                    type="date"
                    value={form.periodTo}
                    onChange={(e) =>
                      setForm((prev) => ({ ...prev, periodTo: e.target.value }))
                    }
                    className={cn(
                      'h-9 text-xs',
                      fieldErrors.periodTo && 'border-red-400'
                    )}
                  />
                </div>
              </div>

              <div className="space-y-1.5">
                <Label htmlFor="vol-notes">Ghi chú vận hành kỳ (tùy chọn)</Label>
                <Textarea
                  id="vol-notes"
                  rows={2}
                  maxLength={1000}
                  value={form.notes}
                  onChange={(e) =>
                    setForm((prev) => ({ ...prev, notes: e.target.value }))
                  }
                  placeholder="Ghi chú tổng hợp chứng từ giao nhận, biên bản hiện trường..."
                />
              </div>
            </CardContent>
          </Card>

          <Card>
            <CardHeader className="flex flex-row items-center justify-between gap-2 pb-3">
              <CardTitle className="text-sm font-semibold text-slate-900">
                Chi tiết sản lượng phát sinh
              </CardTitle>
              <Button
                type="button"
                variant="secondary"
                size="sm"
                onClick={() =>
                  setForm((prev) => ({
                    ...prev,
                    items: [...prev.items, createEmptyVolumeRow()],
                  }))
                }
              >
                <Plus className="h-3.5 w-3.5" />
                <span>Thêm dòng sản lượng</span>
              </Button>
            </CardHeader>
            <CardContent className="space-y-3 text-xs">
              {loadingSuggested ? (
                <div className="flex items-center gap-2 rounded-lg border border-slate-200/80 bg-[#F8FAFC] px-3 py-2 text-[11px] text-slate-500">
                  <Loader2 className="h-3.5 w-3.5 animate-spin text-[#1D4ED8]" />
                  <span>Đang tải dịch vụ gợi ý từ bảng giá hiệu lực…</span>
                </div>
              ) : suggestedServices &&
                suggestedServices.hasEffectivePriceList &&
                suggestedServices.items.length > 0 ? (
                <div
                  data-testid="suggested-services-bar"
                  className="flex flex-wrap items-center gap-1.5 rounded-lg border border-blue-200/80 bg-blue-50/50 px-3 py-2"
                >
                  <span className="text-[11px] font-medium text-blue-900">
                    Gợi ý từ bảng giá hiệu lực:
                  </span>
                  {suggestedServices.items.map((item) => (
                    <button
                      key={`${item.serviceCategory}-${item.serviceCode}`}
                      type="button"
                      onClick={() => addSuggestedServiceRow(item)}
                      title={`${item.serviceName} · ${item.sourceLabel}${item.priceListCode ? ` (${item.priceListCode})` : ''}${item.unitPrice != null ? ` · ${formatCurrencyVND(item.unitPrice)}/${item.unitDisplayName}` : ''}`}
                      className="inline-flex cursor-pointer items-center gap-1 rounded-md border border-blue-200 bg-white px-2 py-0.5 text-[11px] font-medium text-slate-800 hover:border-[#1D4ED8] hover:text-[#1D4ED8]"
                    >
                      <span>+ {item.serviceCode}</span>
                      <span
                        className={cn(
                          'rounded px-1 py-0.2 text-[10px] font-semibold',
                          item.source === 'Contract'
                            ? 'bg-emerald-50 text-emerald-700'
                            : 'bg-sky-50 text-sky-700'
                        )}
                      >
                        {item.source === 'Contract' ? 'HĐ' : 'KH'}
                      </span>
                    </button>
                  ))}
                </div>
              ) : (
                catalogTemplates.length > 0 && (
                  <div className="flex flex-wrap items-center gap-1.5 rounded-lg border border-slate-200/80 bg-[#F8FAFC] px-3 py-2">
                    <span className="text-[11px] font-medium text-slate-500">
                      Chọn nhanh dịch vụ chuẩn:
                    </span>
                    {catalogTemplates.slice(0, 6).map((tpl) => (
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
                )
              )}

              <div className="space-y-3">
                {form.items.map((row, idx) => (
                  <div
                    key={row.localId}
                    className="rounded-lg border border-slate-200/90 bg-[#F8FAFC]/70 p-3"
                  >
                    <div className="mb-2 flex items-center justify-between">
                      <span className="font-mono text-[11px] font-medium text-slate-500">
                        Dòng sản lượng #{idx + 1}
                      </span>
                      {form.items.length > 1 && (
                        <button
                          type="button"
                          onClick={() =>
                            setForm((prev) => ({
                              ...prev,
                              items: prev.items.filter(
                                (x) => x.localId !== row.localId
                              ),
                            }))
                          }
                          className="cursor-pointer rounded p-1 text-slate-400 hover:bg-red-50 hover:text-[#DC2626]"
                          title="Xóa dòng sản lượng"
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
                        <Label>Nhóm dịch vụ *</Label>
                        <Select
                          value={row.serviceCategory}
                          onChange={(e) =>
                            updateRow(row.localId, {
                              serviceCategory: e.target.value,
                            })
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

                      <div className="space-y-1 sm:col-span-3">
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

                      <div className="space-y-1 sm:col-span-3">
                        <Label>Số lượng *</Label>
                        <Input
                          type="number"
                          min="0.001"
                          step="any"
                          value={row.quantity}
                          onChange={(e) =>
                            updateRow(row.localId, { quantity: e.target.value })
                          }
                          placeholder="40"
                          className={cn(
                            'h-9 text-right font-mono text-xs tabular-nums',
                            fieldErrors[`item_${idx}_qty`] && 'border-red-400'
                          )}
                        />
                      </div>

                      <div className="space-y-1 sm:col-span-3">
                        <Label>Ngày thực hiện</Label>
                        <Input
                          type="date"
                          value={row.operationDate}
                          onChange={(e) =>
                            updateRow(row.localId, {
                              operationDate: e.target.value,
                            })
                          }
                          className="h-9 text-xs"
                        />
                      </div>

                      <div className="space-y-1 sm:col-span-3">
                        <Label>Số phiếu / Vận đơn</Label>
                        <Input
                          value={row.referenceNo}
                          onChange={(e) =>
                            updateRow(row.localId, {
                              referenceNo: e.target.value,
                            })
                          }
                          placeholder="VD-2026-019"
                          className="h-9 font-mono text-xs"
                        />
                      </div>
                    </div>
                  </div>
                ))}
              </div>
            </CardContent>
          </Card>
        </div>

        <div className="lg:col-span-4">
          <div className="space-y-4 lg:sticky lg:top-[72px]">
            <Card>
              <CardHeader className="pb-2.5">
                <CardTitle className="text-sm font-semibold text-slate-900">
                  Tổng hợp kỳ sản lượng
                </CardTitle>
              </CardHeader>
              <CardContent className="space-y-2.5 text-xs">
                <div className="flex items-center justify-between border-b border-slate-100 pb-2">
                  <span className="text-slate-500">Kỳ vận hành</span>
                  <span className="font-mono font-semibold text-slate-900 tabular-nums">
                    {form.billingPeriod}
                  </span>
                </div>
                <div className="flex items-center justify-between border-b border-slate-100 pb-2">
                  <span className="text-slate-500">Khoảng ngày</span>
                  <span className="font-mono text-[11px] font-medium text-slate-800 tabular-nums">
                    {formatDateVN(form.periodFrom)} –{' '}
                    {formatDateVN(form.periodTo)}
                  </span>
                </div>
                {selectedContract && (
                  <div className="flex items-center justify-between border-b border-slate-100 pb-2">
                    <span className="text-slate-500">Hiệu lực hợp đồng</span>
                    <span className="font-mono text-[11px] text-slate-600 tabular-nums">
                      {formatDateVN(selectedContract.effectiveFrom)} –{' '}
                      {formatDateVN(selectedContract.effectiveTo)}
                    </span>
                  </div>
                )}
                <div className="space-y-1 pt-1">
                  <div className="text-slate-500">Tổng sản lượng theo đơn vị</div>
                  {summaryByUnit.length === 0 ? (
                    <div className="text-slate-400">Chưa nhập số lượng</div>
                  ) : (
                    summaryByUnit.map(([unit, total]) => (
                      <div
                        key={unit}
                        className="flex items-center justify-between font-medium text-slate-900"
                      >
                        <span>{UNIT_OF_MEASURE_LABELS[unit] ?? unit}</span>
                        <span className="font-mono tabular-nums text-[#1D4ED8]">
                          {formatQuantityVN(total)}
                        </span>
                      </div>
                    ))
                  )}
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
            data-testid="btn-save-actual-volume"
          >
            {saving ? (
              <Loader2 className="h-4 w-4 animate-spin" />
            ) : (
              <Save className="h-4 w-4" />
            )}
            <span>{isEdit ? 'Lưu cập nhật' : 'Lưu sản lượng'}</span>
          </Button>
        </div>
      </div>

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
              Bạn đang có thay đổi sản lượng chưa lưu. Nếu rời khỏi trang, dữ
              liệu nháp sẽ bị hủy bỏ.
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
                onClick={() => {
                  sessionStorage.removeItem(draftStorageKey);
                  setConfirmCancelOpen(false);
                  navigate(
                    isEdit && id ? `/actual-volumes/${id}` : '/actual-volumes'
                  );
                }}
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
