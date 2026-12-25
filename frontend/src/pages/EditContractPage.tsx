import React, { useCallback, useEffect, useRef, useState } from 'react';
import { useNavigate, useParams } from 'react-router-dom';
import { Controller, useForm, type FieldErrors } from 'react-hook-form';
import { zodResolver } from '@hookform/resolvers/zod';
import axios from 'axios';
import {
  AlertTriangle,
  ArrowLeft,
  Building2,
  FileText,
  Info,
  Loader2,
  Lock,
  Save,
  Trash2,
} from 'lucide-react';
import { Button } from '@/components/ui/button';
import {
  Card,
  CardContent,
  CardDescription,
  CardHeader,
  CardTitle,
} from '@/components/ui/card';
import {
  Badge,
  getContractBadgeVariant,
  getContractStatusLabel,
} from '@/components/ui/badge';
import { Alert } from '@/components/ui/alert';
import { Input } from '@/components/ui/input';
import { Label } from '@/components/ui/label';
import { Select } from '@/components/ui/select';
import { Textarea } from '@/components/ui/textarea';
import {
  AttachmentDropzone,
  type AttachmentItem,
} from '@/components/contracts/AttachmentDropzone';
import {
  CONTRACT_FORM_FIELDS,
  createContractSchema,
  formatFileSize,
  parseContractValue,
  validateAttachmentFile,
  type CreateContractFormValues,
} from '@/lib/contractSchema';
import {
  deleteContractAttachment,
  getActiveCustomers,
  getContractById,
  updateContract,
  uploadContractAttachment,
} from '@/services/contractService';
import { extractProblemDetails } from '@/services/apiClient';
import {
  isContractEditableStatus,
  type ContractAttachment,
  type ContractDetail,
  type Customer,
  type ProblemDetailsError,
} from '@/types/contract';
import { formatDateTimeVN } from '@/lib/utils';

const FORM_ID = 'edit-contract-form';

let editFileSeed = 0;
const nextEditFileId = () => `edit-att-${Date.now()}-${++editFileSeed}`;

function normalizeErrorKey(key: string): string {
  const cleaned = key.replace(/^\$\./, '').split('.').pop() ?? key;
  return cleaned.charAt(0).toLowerCase() + cleaned.slice(1);
}

export const EditContractPage: React.FC = () => {
  const { id } = useParams<{ id: string }>();
  const navigate = useNavigate();

  const storageKey = id ? `abc_edit_contract_draft_${id}` : '';

  const [contract, setContract] = useState<ContractDetail | null>(null);
  const [customers, setCustomers] = useState<Customer[]>([]);
  const [loading, setLoading] = useState(true);
  const [loadError, setLoadError] = useState<string | null>(null);

  const [note, setNote] = useState('');
  const [saving, setSaving] = useState(false);
  const [formError, setFormError] = useState<{
    title: string;
    messages: string[];
  } | null>(null);
  const [successMessage, setSuccessMessage] = useState<string | null>(null);
  const [showCancelModal, setShowCancelModal] = useState(false);

  // Tệp hiện có trên máy chủ
  const [existingAttachments, setExistingAttachments] = useState<
    ContractAttachment[]
  >([]);
  const [deletingTarget, setDeletingTarget] =
    useState<ContractAttachment | null>(null);
  const [deletingBusy, setDeletingBusy] = useState(false);
  const [attachmentNotice, setAttachmentNotice] = useState<string | null>(null);

  // Tệp mới chuẩn bị tải lên
  const itemsRef = useRef<AttachmentItem[]>([]);
  const [items, setItems] = useState<AttachmentItem[]>([]);
  const [rejectedMessages, setRejectedMessages] = useState<string[]>([]);

  const commitItems = useCallback((next: AttachmentItem[]) => {
    itemsRef.current = next;
    setItems(next);
  }, []);

  const updateItem = useCallback(
    (localId: string, patch: Partial<AttachmentItem>) => {
      commitItems(
        itemsRef.current.map((item) =>
          item.localId === localId ? { ...item, ...patch } : item
        )
      );
    },
    [commitItems]
  );

  const {
    register,
    control,
    handleSubmit,
    watch,
    reset,
    setError,
    formState: { errors, isDirty },
  } = useForm<CreateContractFormValues>({
    resolver: zodResolver(createContractSchema),
    mode: 'onTouched',
  });

  useEffect(() => {
    if (!id) {
      setLoadError('Không tìm thấy mã hợp đồng cần chỉnh sửa.');
      setLoading(false);
      return;
    }

    const controller = new AbortController();
    setLoading(true);
    setLoadError(null);

    Promise.all([
      getContractById(id, controller.signal),
      getActiveCustomers(controller.signal),
    ])
      .then(([contractData, activeCustomers]) => {
        setContract(contractData);
        setExistingAttachments(contractData.attachments);
        setCustomers(activeCustomers);

        const baseValues: CreateContractFormValues = {
          contractName: contractData.contractName,
          customerId: contractData.customerId,
          effectiveFrom: contractData.effectiveFrom.slice(0, 10),
          effectiveTo: contractData.effectiveTo.slice(0, 10),
          contractValue: String(contractData.contractValue),
          paymentTerms: contractData.paymentTerms,
          serviceTerms: contractData.serviceTerms,
        };

        reset(baseValues);

        // Khôi phục bản nhập tạm trong sessionStorage nếu có (giữ nguyên defaultValues để bảo toàn isDirty)
        try {
          const raw = sessionStorage.getItem(storageKey);
          if (raw) {
            const parsed = JSON.parse(raw) as Partial<
              CreateContractFormValues & { note?: string }
            >;
            const { note: savedNote, ...savedForm } = parsed;
            if (typeof savedNote === 'string') {
              setNote(savedNote);
            }
            reset(
              {
                ...baseValues,
                ...savedForm,
              },
              { keepDefaultValues: true }
            );
          }
        } catch {
          // Bỏ qua lỗi sessionStorage
        }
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
  }, [id, reset, storageKey]);

  const watchedValues = watch();
  const effectiveFrom = watchedValues.effectiveFrom;
  const selectedCustomer = customers.find(
    (c) => c.id === watchedValues.customerId
  );
  const hasUnsavedChanges =
    isDirty || items.some((x) => x.status !== 'uploaded') || note.trim().length > 0;

  // Lưu tạm cả giá trị form và ghi chú lý do chỉnh sửa vào sessionStorage
  useEffect(() => {
    if (!contract || !isContractEditableStatus(contract.status) || !storageKey) {
      return;
    }
    const persistDraft = (values: Partial<CreateContractFormValues>) => {
      if (!isDirty && note.trim().length === 0) return;
      try {
        sessionStorage.setItem(
          storageKey,
          JSON.stringify({ ...values, note })
        );
      } catch {
        // Bỏ qua lỗi sessionStorage
      }
    };

    if (isDirty || note.trim().length > 0) {
      persistDraft(watch());
    }

    const subscription = watch((values) => {
      persistDraft(values);
    });
    return () => subscription.unsubscribe();
  }, [contract, isDirty, note, storageKey, watch]);

  // Cảnh báo khi đóng/tải lại trang lúc có thay đổi chưa lưu
  useEffect(() => {
    if (!hasUnsavedChanges) return;
    const handleBeforeUnload = (event: BeforeUnloadEvent) => {
      event.preventDefault();
      event.returnValue = '';
    };
    window.addEventListener('beforeunload', handleBeforeUnload);
    return () => window.removeEventListener('beforeunload', handleBeforeUnload);
  }, [hasUnsavedChanges]);

  const applyServerErrors = (problem: ProblemDetailsError) => {
    const unmapped: string[] = [];
    let mappedCount = 0;

    if (problem.errors) {
      for (const [key, messages] of Object.entries(problem.errors)) {
        const field = normalizeErrorKey(key) as keyof CreateContractFormValues;
        if (CONTRACT_FORM_FIELDS.includes(field) && messages.length > 0) {
          setError(field, { type: 'server', message: messages[0] });
          mappedCount++;
        } else {
          unmapped.push(...messages);
        }
      }
    }

    if (
      problem.errorCode === 'CUSTOMER_NOT_FOUND' ||
      problem.errorCode === 'CUSTOMER_INACTIVE'
    ) {
      setError('customerId', {
        type: 'server',
        message: problem.detail ?? problem.title,
      });
      mappedCount++;
    }

    if (unmapped.length === 0 && mappedCount === 0) {
      unmapped.push(problem.detail ?? problem.title);
    }

    setFormError({
      title: problem.title,
      messages:
        unmapped.length > 0
          ? unmapped
          : [`Vui lòng kiểm tra lại ${mappedCount} trường được đánh dấu đỏ.`],
    });
  };

  const uploadPendingFiles = async (contractId: string): Promise<boolean> => {
    const queued = itemsRef.current
      .filter((x) => x.status === 'pending' || x.status === 'failed')
      .map((x) => x.localId);

    let allOk = true;
    for (const localId of queued) {
      const item = itemsRef.current.find((x) => x.localId === localId);
      if (!item) continue;

      updateItem(localId, { status: 'uploading', progress: 0, error: undefined });
      try {
        const res = await uploadContractAttachment(
          contractId,
          item.file,
          (percent) => updateItem(localId, { progress: percent })
        );
        updateItem(localId, {
          status: 'uploaded',
          progress: 100,
          uploaded: res.attachments[0],
        });
        if (res.attachments[0]) {
          setExistingAttachments((prev) => [res.attachments[0], ...prev]);
        }
      } catch (err) {
        allOk = false;
        const problem = extractProblemDetails(err);
        updateItem(localId, {
          status: 'failed',
          progress: 0,
          error: problem.errors?.files?.[0] ?? problem.detail ?? problem.title,
        });
      }
    }
    return allOk;
  };

  const onSubmit = async (values: CreateContractFormValues) => {
    if (!contract) return;
    setFormError(null);
    setSuccessMessage(null);
    setSaving(true);

    try {
      const updated = await updateContract(contract.id, {
        contractName: values.contractName.trim(),
        customerId: values.customerId,
        effectiveFrom: values.effectiveFrom,
        effectiveTo: values.effectiveTo,
        contractValue: parseContractValue(values.contractValue),
        currency: 'VND',
        paymentTerms: values.paymentTerms.trim(),
        serviceTerms: values.serviceTerms.trim(),
        note: note.trim() || undefined,
      });

      setContract(updated);
      setExistingAttachments(updated.attachments);
      setNote('');

      try {
        if (storageKey) sessionStorage.removeItem(storageKey);
      } catch {
        // Bỏ qua lỗi sessionStorage
      }

      reset({
        contractName: updated.contractName,
        customerId: updated.customerId,
        effectiveFrom: updated.effectiveFrom.slice(0, 10),
        effectiveTo: updated.effectiveTo.slice(0, 10),
        contractValue: String(updated.contractValue),
        paymentTerms: updated.paymentTerms,
        serviceTerms: updated.serviceTerms,
      });

      const uploadsOk = await uploadPendingFiles(updated.id);
      if (uploadsOk) {
        commitItems([]);
        setSuccessMessage(
          `Đã lưu cập nhật hợp đồng ${updated.contractCode} thành công.`
        );
      } else {
        setFormError({
          title: 'Thông tin hợp đồng đã lưu, một số tệp tải lên thất bại',
          messages: [
            'Vui lòng bấm thử tải lại các tệp bị lỗi ở cột Tệp đính kèm.',
          ],
        });
      }
    } catch (err) {
      applyServerErrors(extractProblemDetails(err));
    } finally {
      setSaving(false);
    }
  };

  const onInvalid = (fieldErrors: FieldErrors<CreateContractFormValues>) => {
    const count = Object.keys(fieldErrors).length;
    setFormError({
      title: 'Thông tin hợp đồng chưa hợp lệ',
      messages: [
        `Vui lòng kiểm tra lại ${count} trường được đánh dấu đỏ trước khi lưu cập nhật.`,
      ],
    });
  };

  const handleAddFiles = (files: File[]) => {
    const rejected: string[] = [];
    const accepted: AttachmentItem[] = [];

    for (const file of files) {
      const err = validateAttachmentFile(file);
      if (err) {
        rejected.push(err);
        continue;
      }
      const duplicated = [...itemsRef.current, ...accepted].some(
        (item) =>
          item.file.name === file.name &&
          item.file.size === file.size &&
          item.file.lastModified === file.lastModified
      );
      if (duplicated) {
        rejected.push(`Tệp "${file.name}" đã có trong danh sách tải lên.`);
        continue;
      }
      accepted.push({
        localId: nextEditFileId(),
        file,
        status: 'pending',
        progress: 0,
      });
    }

    setRejectedMessages(rejected);
    if (accepted.length > 0) {
      commitItems([...itemsRef.current, ...accepted]);
    }
  };

  const handleRemoveQueuedFile = (localId: string) => {
    commitItems(itemsRef.current.filter((item) => item.localId !== localId));
  };

  const handleRetryFile = async (localId: string) => {
    if (!contract) return;
    const item = itemsRef.current.find((x) => x.localId === localId);
    if (!item) return;

    updateItem(localId, { status: 'uploading', progress: 0, error: undefined });
    try {
      const res = await uploadContractAttachment(
        contract.id,
        item.file,
        (percent) => updateItem(localId, { progress: percent })
      );
      updateItem(localId, {
        status: 'uploaded',
        progress: 100,
        uploaded: res.attachments[0],
      });
      if (res.attachments[0]) {
        setExistingAttachments((prev) => [res.attachments[0], ...prev]);
      }
    } catch (err) {
      const problem = extractProblemDetails(err);
      updateItem(localId, {
        status: 'failed',
        progress: 0,
        error: problem.errors?.files?.[0] ?? problem.detail ?? problem.title,
      });
    }
  };

  const handleConfirmDeleteAttachment = async () => {
    if (!contract || !deletingTarget) return;
    setDeletingBusy(true);
    setAttachmentNotice(null);
    try {
      await deleteContractAttachment(contract.id, deletingTarget.id);
      setExistingAttachments((prev) =>
        prev.filter((x) => x.id !== deletingTarget.id)
      );
      setAttachmentNotice(`Đã xóa tệp "${deletingTarget.fileName}".`);
      setDeletingTarget(null);
    } catch (err) {
      const problem = extractProblemDetails(err);
      setFormError({
        title: 'Không xóa được tệp đính kèm',
        messages: [problem.detail || problem.title],
      });
      setDeletingTarget(null);
    } finally {
      setDeletingBusy(false);
    }
  };

  const handleCancelClick = () => {
    if (hasUnsavedChanges) {
      setShowCancelModal(true);
      return;
    }
    navigate(contract ? `/contracts/${contract.id}` : '/contracts');
  };

  const handleConfirmDiscard = () => {
    try {
      if (storageKey) sessionStorage.removeItem(storageKey);
    } catch {
      // Bỏ qua lỗi sessionStorage
    }
    setShowCancelModal(false);
    navigate(contract ? `/contracts/${contract.id}` : '/contracts');
  };

  if (loading) {
    return (
      <div className="flex items-center justify-center gap-2 py-20 text-xs text-slate-500">
        <Loader2 className="h-4 w-4 animate-spin text-[#1D4ED8]" />
        <span>Đang tải dữ liệu hợp đồng…</span>
      </div>
    );
  }

  if (loadError || !contract) {
    return (
      <div className="space-y-4">
        <Alert variant="danger" title="Không tải được hợp đồng">
          {loadError || 'Không tìm thấy hợp đồng yêu cầu.'}
        </Alert>
        <Button variant="secondary" onClick={() => navigate('/contracts')}>
          <ArrowLeft className="h-4 w-4" />
          Quay về danh sách hợp đồng
        </Button>
      </div>
    );
  }

  // Bảo vệ quy tắc nghiệp vụ: chỉ cho phép sửa khi ở Bản nháp hoặc Yêu cầu chỉnh sửa
  if (!isContractEditableStatus(contract.status)) {
    return (
      <div className="space-y-4">
        <Alert
          variant="warning"
          title={`Không thể chỉnh sửa hợp đồng ${contract.contractCode}`}
        >
          <div className="flex items-start gap-2">
            <Lock className="mt-0.5 h-4 w-4 shrink-0" />
            <span>
              Hợp đồng hiện đang ở trạng thái{' '}
              <strong>{getContractStatusLabel(contract.status)}</strong>. Hệ
              thống chỉ cho phép chỉnh sửa khi hợp đồng ở trạng thái{' '}
              <strong>Bản nháp</strong> hoặc <strong>Yêu cầu chỉnh sửa</strong>.
            </span>
          </div>
        </Alert>

        <Button
          variant="secondary"
          onClick={() => navigate(`/contracts/${contract.id}`)}
        >
          <ArrowLeft className="h-4 w-4" />
          Quay lại chi tiết hợp đồng
        </Button>
      </div>
    );
  }

  return (
    <form
      id={FORM_ID}
      noValidate
      onSubmit={handleSubmit(onSubmit, onInvalid)}
      className="space-y-4"
    >
      {/* Page Header */}
      <div className="flex flex-wrap items-center gap-2.5">
        <h1 className="text-xl font-semibold leading-snug text-slate-900">
          Chỉnh sửa hợp đồng
        </h1>
        <span className="rounded-md bg-blue-50/80 px-2 py-0.5 font-mono text-xs font-medium text-[#1D4ED8] ring-1 ring-inset ring-blue-200/80">
          {contract.contractCode}
        </span>
        <Badge variant={getContractBadgeVariant(contract.status)}>
          {getContractStatusLabel(contract.status)}
        </Badge>
      </div>

      {formError && (
        <Alert variant="danger" title={formError.title}>
          <ul className="list-disc space-y-0.5 pl-4">
            {formError.messages.map((msg) => (
              <li key={msg}>{msg}</li>
            ))}
          </ul>
        </Alert>
      )}

      {successMessage && (
        <Alert variant="success" title="Cập nhật thành công">
          <div className="flex flex-wrap items-center justify-between gap-2">
            <span>{successMessage}</span>
            <Button
              variant="secondary"
              size="sm"
              onClick={() => navigate(`/contracts/${contract.id}`)}
            >
              Xem chi tiết hợp đồng
            </Button>
          </div>
        </Alert>
      )}

      <div className="grid grid-cols-1 items-start gap-5 xl:grid-cols-[minmax(0,1fr)_376px]">
        {/* Cột trái */}
        <fieldset disabled={saving} className="min-w-0 space-y-4">
          <Card>
            <CardHeader className="flex flex-col gap-1.5 pb-3 sm:flex-row sm:items-center sm:justify-between">
              <CardTitle className="text-base">Thông tin hợp đồng</CardTitle>
              <span className="rounded-md bg-slate-100 px-2.5 py-1 text-xs font-medium text-slate-600 whitespace-nowrap">
                Mã HĐ: {contract.contractCode} • Người tạo: {contract.createdBy}
              </span>
            </CardHeader>
            <CardContent className="space-y-3.5">
              <div>
                <Label htmlFor="edit-contractName" requiredMarker>
                  Tên hợp đồng
                </Label>
                <Input
                  id="edit-contractName"
                  hasError={!!errors.contractName}
                  {...register('contractName')}
                />
                {errors.contractName?.message && (
                  <p role="alert" className="mt-1.5 text-xs text-[#DC2626]">
                    {errors.contractName.message}
                  </p>
                )}
              </div>

              <div>
                <Label htmlFor="edit-customerId" requiredMarker>
                  Khách hàng
                </Label>
                <Select
                  id="edit-customerId"
                  hasError={!!errors.customerId}
                  {...register('customerId')}
                >
                  <option value="">-- Chọn khách hàng đang hoạt động --</option>
                  {customers.map((customer) => (
                    <option key={customer.id} value={customer.id}>
                      {customer.customerCode} • {customer.companyName} (MST:{' '}
                      {customer.taxCode})
                    </option>
                  ))}
                </Select>
                {errors.customerId?.message && (
                  <p role="alert" className="mt-1.5 text-xs text-[#DC2626]">
                    {errors.customerId.message}
                  </p>
                )}
                {selectedCustomer && (
                  <div className="mt-2 flex items-start gap-2 rounded-lg border border-[#E2E8F0] bg-[#F8FAFC] p-3 text-xs text-slate-600">
                    <Building2 className="mt-0.5 h-4 w-4 shrink-0 text-[#1D4ED8]" />
                    <div className="min-w-0">
                      <div className="font-semibold text-slate-800">
                        {selectedCustomer.companyName}
                      </div>
                      <div className="mt-0.5">
                        MST: {selectedCustomer.taxCode}
                        {selectedCustomer.legalRepresentative
                          ? ` • Đại diện: ${selectedCustomer.legalRepresentative}`
                          : ''}
                      </div>
                    </div>
                  </div>
                )}
              </div>

              <div className="grid grid-cols-1 gap-3.5 md:grid-cols-3">
                <div>
                  <Label htmlFor="edit-effectiveFrom" requiredMarker>
                    Hiệu lực từ
                  </Label>
                  <Input
                    id="edit-effectiveFrom"
                    type="date"
                    hasError={!!errors.effectiveFrom}
                    {...register('effectiveFrom', { deps: ['effectiveTo'] })}
                  />
                  {errors.effectiveFrom?.message && (
                    <p role="alert" className="mt-1.5 text-xs text-[#DC2626]">
                      {errors.effectiveFrom.message}
                    </p>
                  )}
                </div>

                <div>
                  <Label htmlFor="edit-effectiveTo" requiredMarker>
                    Hiệu lực đến
                  </Label>
                  <Input
                    id="edit-effectiveTo"
                    type="date"
                    min={effectiveFrom || undefined}
                    hasError={!!errors.effectiveTo}
                    {...register('effectiveTo')}
                  />
                  {errors.effectiveTo?.message && (
                    <p role="alert" className="mt-1.5 text-xs text-[#DC2626]">
                      {errors.effectiveTo.message}
                    </p>
                  )}
                </div>

                <div>
                  <Label htmlFor="edit-contractValue" requiredMarker>
                    Giá trị hợp đồng (VND)
                  </Label>
                  <Controller
                    control={control}
                    name="contractValue"
                    render={({ field }) => (
                      <div className="relative">
                        <Input
                          id="edit-contractValue"
                          inputMode="decimal"
                          className="pr-10"
                          hasError={!!errors.contractValue}
                          name={field.name}
                          ref={field.ref}
                          onBlur={field.onBlur}
                          value={field.value}
                          onChange={field.onChange}
                        />
                        <span className="pointer-events-none absolute right-3 top-1/2 -translate-y-1/2 text-sm text-slate-500">
                          ₫
                        </span>
                      </div>
                    )}
                  />
                  {errors.contractValue?.message && (
                    <p role="alert" className="mt-1.5 text-xs text-[#DC2626]">
                      {errors.contractValue.message}
                    </p>
                  )}
                </div>
              </div>
            </CardContent>
          </Card>

          <Card>
            <CardHeader className="pb-3">
              <CardTitle className="text-base">Điều khoản &amp; Ghi chú</CardTitle>
            </CardHeader>
            <CardContent className="space-y-3.5">
              <div>
                <Label htmlFor="edit-paymentTerms" requiredMarker>
                  Điều khoản thanh toán
                </Label>
                <Textarea
                  id="edit-paymentTerms"
                  rows={3}
                  hasError={!!errors.paymentTerms}
                  {...register('paymentTerms')}
                />
                {errors.paymentTerms?.message && (
                  <p role="alert" className="mt-1.5 text-xs text-[#DC2626]">
                    {errors.paymentTerms.message}
                  </p>
                )}
              </div>

              <div>
                <Label htmlFor="edit-serviceTerms" requiredMarker>
                  Điều khoản dịch vụ
                </Label>
                <Textarea
                  id="edit-serviceTerms"
                  rows={3}
                  hasError={!!errors.serviceTerms}
                  {...register('serviceTerms')}
                />
                {errors.serviceTerms?.message && (
                  <p role="alert" className="mt-1.5 text-xs text-[#DC2626]">
                    {errors.serviceTerms.message}
                  </p>
                )}
              </div>

              <div>
                <Label htmlFor="edit-note">Ghi chú lý do chỉnh sửa</Label>
                <Input
                  id="edit-note"
                  placeholder="VD: Điều chỉnh giá trị theo phụ lục báo giá mới nhất (không bắt buộc)"
                  value={note}
                  onChange={(e) => setNote(e.target.value)}
                />
              </div>
            </CardContent>
          </Card>
        </fieldset>

        {/* Cột phải: Quản lý tệp hiện có + Tải thêm tệp */}
        <div className="min-w-0 space-y-4 lg:sticky lg:top-20">
          <Card>
            <CardHeader className="pb-3">
              <CardTitle className="text-base">
                Tệp đã đính kèm ({existingAttachments.length})
              </CardTitle>
              <CardDescription>
                Quản lý danh sách tệp hiện lưu trong hồ sơ hợp đồng
              </CardDescription>
            </CardHeader>
            <CardContent className="space-y-2.5">
              {attachmentNotice && (
                <Alert variant="success">{attachmentNotice}</Alert>
              )}

              {existingAttachments.length === 0 ? (
                <div className="rounded-lg border border-dashed border-[#E2E8F0] bg-[#F8FAFC] p-4 text-center text-xs text-slate-500">
                  Chưa có tệp nào được lưu.
                </div>
              ) : (
                <ul className="space-y-2">
                  {existingAttachments.map((att) => (
                    <li
                      key={att.id}
                      className="flex items-start justify-between gap-2 rounded-lg border border-[#E2E8F0] bg-[#F8FAFC] p-2.5"
                    >
                      <div className="flex min-w-0 items-start gap-2">
                        <FileText className="mt-0.5 h-4 w-4 shrink-0 text-[#1D4ED8]" />
                        <div className="min-w-0">
                          <div className="truncate text-xs font-semibold text-slate-800">
                            {att.fileName}
                          </div>
                          <div className="text-[11px] text-slate-500">
                            {formatFileSize(att.fileSize)} •{' '}
                            {formatDateTimeVN(att.uploadedAt)}
                          </div>
                        </div>
                      </div>
                      <button
                        type="button"
                        onClick={() => setDeletingTarget(att)}
                        aria-label={`Xóa tệp ${att.fileName}`}
                        title="Xóa tệp đính kèm"
                        className="shrink-0 cursor-pointer rounded-md p-1 text-slate-400 hover:bg-red-50 hover:text-[#DC2626]"
                      >
                        <Trash2 className="h-3.5 w-3.5" />
                      </button>
                    </li>
                  ))}
                </ul>
              )}
            </CardContent>
          </Card>

          <Card>
            <CardHeader className="pb-3">
              <CardTitle className="text-base">Bổ sung tệp đính kèm</CardTitle>
              <CardDescription>
                Tệp chọn sẽ tự động tải lên khi bấm Lưu cập nhật
              </CardDescription>
            </CardHeader>
            <CardContent>
              <AttachmentDropzone
                items={items}
                rejectedMessages={rejectedMessages}
                disabled={saving}
                busy={saving}
                onAddFiles={handleAddFiles}
                onRemove={handleRemoveQueuedFile}
                onRetry={handleRetryFile}
              />
            </CardContent>
          </Card>
        </div>
      </div>

      {/* Sticky Bottom Action Bar */}
      <div className="sticky bottom-0 z-10 -mx-6 -mb-4 flex flex-col gap-3 border-t border-[#E2E8F0] bg-white px-6 py-3.5 sm:flex-row sm:items-center sm:justify-between">
        <p className="flex items-center gap-2 text-xs text-slate-500">
          <Info className="h-4 w-4 shrink-0" />
          Mọi thay đổi thông tin và tệp đính kèm đều được lưu vết trong nhật ký
          hệ thống.
        </p>

        <div className="flex items-center gap-2.5">
          <Button
            variant="secondary"
            disabled={saving}
            onClick={handleCancelClick}
          >
            Hủy
          </Button>
          <Button type="submit" form={FORM_ID} disabled={saving}>
            {saving ? (
              <Loader2 className="h-4 w-4 animate-spin" />
            ) : (
              <Save className="h-4 w-4" />
            )}
            <span>{saving ? 'Đang lưu…' : 'Lưu cập nhật'}</span>
          </Button>
        </div>
      </div>

      {/* Modal xác nhận xóa tệp */}
      {deletingTarget && (
        <div
          role="dialog"
          aria-modal="true"
          aria-labelledby="delete-att-dialog-title"
          className="fixed inset-0 z-50 flex items-center justify-center bg-slate-900/50 p-4 backdrop-blur-[1px]"
        >
          <div className="w-full max-w-md rounded-xl border border-[#E2E8F0] bg-white p-6 shadow-xl">
            <div className="flex items-start gap-3">
              <div className="flex h-10 w-10 shrink-0 items-center justify-center rounded-full bg-red-50 text-[#DC2626]">
                <Trash2 className="h-5 w-5" />
              </div>
              <div className="min-w-0 flex-1">
                <h2
                  id="delete-att-dialog-title"
                  className="text-base font-bold text-slate-900"
                >
                  Xác nhận xóa tệp đính kèm
                </h2>
                <p className="mt-1.5 text-xs leading-relaxed text-slate-600">
                  Bạn có chắc chắn muốn gỡ bỏ tệp{' '}
                  <strong>{deletingTarget.fileName}</strong> khỏi hợp đồng{' '}
                  <strong>{contract.contractCode}</strong> không?
                </p>
              </div>
            </div>
            <div className="mt-5 flex justify-end gap-2.5">
              <Button
                variant="secondary"
                disabled={deletingBusy}
                onClick={() => setDeletingTarget(null)}
              >
                Giữ lại
              </Button>
              <Button
                variant="danger"
                disabled={deletingBusy}
                onClick={() => void handleConfirmDeleteAttachment()}
              >
                {deletingBusy && <Loader2 className="h-4 w-4 animate-spin" />}
                <span>Xóa tệp</span>
              </Button>
            </div>
          </div>
        </div>
      )}

      {/* Modal xác nhận hủy thay đổi */}
      {showCancelModal && (
        <div
          role="dialog"
          aria-modal="true"
          aria-labelledby="cancel-edit-dialog-title"
          className="fixed inset-0 z-50 flex items-center justify-center bg-slate-900/50 p-4 backdrop-blur-[1px]"
        >
          <div className="w-full max-w-md rounded-xl border border-[#E2E8F0] bg-white p-6 shadow-xl">
            <div className="flex items-start gap-3">
              <div className="flex h-10 w-10 shrink-0 items-center justify-center rounded-full bg-amber-50 text-[#D97706]">
                <AlertTriangle className="h-5 w-5" />
              </div>
              <div className="min-w-0 flex-1">
                <h2
                  id="cancel-edit-dialog-title"
                  className="text-base font-bold text-slate-900"
                >
                  Xác nhận hủy thay đổi
                </h2>
                <p className="mt-1.5 text-xs leading-relaxed text-slate-600">
                  Các nội dung bạn vừa chỉnh sửa chưa được lưu. Bạn có chắc chắn
                  muốn rời khỏi trang này không?
                </p>
              </div>
            </div>
            <div className="mt-5 flex justify-end gap-2.5">
              <Button
                variant="secondary"
                onClick={() => setShowCancelModal(false)}
              >
                Tiếp tục chỉnh sửa
              </Button>
              <Button variant="danger" onClick={handleConfirmDiscard}>
                Hủy thay đổi
              </Button>
            </div>
          </div>
        </div>
      )}
    </form>
  );
};
