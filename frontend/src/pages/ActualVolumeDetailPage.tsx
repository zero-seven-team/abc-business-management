import React, { useCallback, useEffect, useState } from 'react';
import { Link, useNavigate, useParams } from 'react-router-dom';
import axios from 'axios';
import {
  AlertTriangle,
  CheckCircle2,
  Edit3,
  Loader2,
  Lock,
  RotateCcw,
  ShieldAlert,
  Trash2,
  Unlock,
  X,
} from 'lucide-react';
import { Button } from '@/components/ui/button';
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card';
import { Badge } from '@/components/ui/badge';
import { Alert } from '@/components/ui/alert';
import { Label } from '@/components/ui/label';
import { Textarea } from '@/components/ui/textarea';
import {
  deleteActualVolume,
  getActualVolumeById,
  lockActualVolume,
  reconcileActualVolume,
  reopenActualVolumeDraft,
  unlockActualVolume,
} from '@/services/actualVolumeService';
import { extractProblemDetails } from '@/services/apiClient';
import {
  formatQuantityVN,
  getActualVolumeBadgeVariant,
  getActualVolumeStatusLabel,
  type ActualVolumeDetail,
} from '@/types/actualVolume';
import {
  cn,
  formatDateTimeVN,
  formatDateVN,
  stripEmployeeCodePrefix,
} from '@/lib/utils';

const STEPS = [
  { key: 'Draft', order: 1, label: 'Đang nhập liệu' },
  { key: 'Reconciled', order: 2, label: 'Đã đối soát' },
  { key: 'Locked', order: 3, label: 'Đã khóa kỳ' },
] as const;

export const ActualVolumeDetailPage: React.FC = () => {
  const { id } = useParams<{ id: string }>();
  const navigate = useNavigate();

  const [detail, setDetail] = useState<ActualVolumeDetail | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [notice, setNotice] = useState<{
    variant: 'success' | 'danger' | 'info';
    text: string;
  } | null>(null);
  const [acting, setActing] = useState(false);

  const [reopenModalOpen, setReopenModalOpen] = useState(false);
  const [reopenReason, setReopenReason] = useState('');
  const [unlockModalOpen, setUnlockModalOpen] = useState(false);
  const [unlockReason, setUnlockReason] = useState('');
  const [deleteModalOpen, setDeleteModalOpen] = useState(false);
  const [modalError, setModalError] = useState<string | null>(null);

  const fetchDetail = useCallback(
    async (signal?: AbortSignal) => {
      if (!id) return;
      setLoading(true);
      setError(null);
      try {
        const res = await getActualVolumeById(id, signal);
        setDetail(res);
      } catch (err) {
        if (axios.isCancel(err)) return;
        const problem = extractProblemDetails(err);
        setError(problem.detail || problem.title);
      } finally {
        if (!signal?.aborted) setLoading(false);
      }
    },
    [id]
  );

  useEffect(() => {
    const controller = new AbortController();
    void fetchDetail(controller.signal);
    return () => controller.abort();
  }, [fetchDetail]);

  const handleReconcile = async () => {
    if (!detail || acting) return;
    setActing(true);
    setNotice(null);
    try {
      const updated = await reconcileActualVolume(detail.id, {
        expectedRowVersion: detail.rowVersion,
      });
      setDetail(updated);
      setNotice({
        variant: 'success',
        text: `Đã xác nhận đối soát kỳ sản lượng ${updated.volumeCode}.`,
      });
    } catch (err) {
      const problem = extractProblemDetails(err);
      setNotice({ variant: 'danger', text: problem.detail || problem.title });
    } finally {
      setActing(false);
    }
  };

  const handleLock = async () => {
    if (!detail || acting) return;
    setActing(true);
    setNotice(null);
    try {
      const updated = await lockActualVolume(detail.id, {
        expectedRowVersion: detail.rowVersion,
      });
      setDetail(updated);
      setNotice({
        variant: 'success',
        text: `Đã khóa kỳ sản lượng ${updated.volumeCode} thành công.`,
      });
    } catch (err) {
      const problem = extractProblemDetails(err);
      setNotice({ variant: 'danger', text: problem.detail || problem.title });
    } finally {
      setActing(false);
    }
  };

  const handleReopenDraft = async (event: React.FormEvent) => {
    event.preventDefault();
    if (!detail || acting) return;
    if (reopenReason.trim().length < 5) {
      setModalError('Vui lòng nhập lý do mở lại bản nháp tối thiểu 5 ký tự.');
      return;
    }

    setActing(true);
    setModalError(null);
    try {
      const updated = await reopenActualVolumeDraft(detail.id, {
        reason: reopenReason.trim(),
        expectedRowVersion: detail.rowVersion,
      });
      setDetail(updated);
      setReopenModalOpen(false);
      setReopenReason('');
      setNotice({
        variant: 'info',
        text: `Đã đưa kỳ sản lượng ${updated.volumeCode} trở lại trạng thái Đang nhập liệu.`,
      });
    } catch (err) {
      const problem = extractProblemDetails(err);
      setModalError(problem.detail || problem.title);
    } finally {
      setActing(false);
    }
  };

  const handleUnlock = async (event: React.FormEvent) => {
    event.preventDefault();
    if (!detail || acting) return;
    if (unlockReason.trim().length < 10) {
      setModalError(
        'Bắt buộc nhập lý do mở khóa kỳ sản lượng tối thiểu 10 ký tự.'
      );
      return;
    }

    setActing(true);
    setModalError(null);
    try {
      const updated = await unlockActualVolume(detail.id, {
        reason: unlockReason.trim(),
        expectedRowVersion: detail.rowVersion,
      });
      setDetail(updated);
      setUnlockModalOpen(false);
      setUnlockReason('');
      setNotice({
        variant: 'info',
        text: `Đã mở khóa kỳ sản lượng ${updated.volumeCode}. Vui lòng rà soát, đối soát và khóa lại kỳ trước khi lập thanh toán.`,
      });
    } catch (err) {
      const problem = extractProblemDetails(err);
      setModalError(problem.detail || problem.title);
    } finally {
      setActing(false);
    }
  };

  const handleDelete = async () => {
    if (!detail || acting) return;
    setActing(true);
    try {
      await deleteActualVolume(detail.id);
      navigate('/actual-volumes', { replace: true });
    } catch (err) {
      const problem = extractProblemDetails(err);
      setNotice({ variant: 'danger', text: problem.detail || problem.title });
      setDeleteModalOpen(false);
    } finally {
      setActing(false);
    }
  };

  if (loading) {
    return (
      <div className="flex items-center justify-center gap-2 py-16 text-xs text-slate-500">
        <Loader2 className="h-4 w-4 animate-spin text-[#1D4ED8]" />
        <span>Đang tải chi tiết kỳ sản lượng…</span>
      </div>
    );
  }

  if (error || !detail) {
    return (
      <Alert variant="danger" title="Không tải được chi tiết kỳ sản lượng">
        {error || 'Bản ghi sản lượng không tồn tại.'}
      </Alert>
    );
  }

  const currentStepOrder =
    detail.status === 'Locked' ? 3 : detail.status === 'Reconciled' ? 2 : 1;

  return (
    <div className="space-y-4">
      <div className="flex flex-col gap-3 lg:flex-row lg:items-center lg:justify-between">
        <div className="min-w-0 space-y-1">
          <div className="flex flex-wrap items-center gap-2">
            <span className="font-mono text-xs font-semibold text-[#1D4ED8]">
              {detail.volumeCode}
            </span>
            <span className="rounded bg-slate-100 px-1.5 py-0.5 font-mono text-[11px] font-medium text-slate-600">
              Kỳ {detail.billingPeriod}
            </span>
            <Badge variant={getActualVolumeBadgeVariant(detail.status)}>
              {getActualVolumeStatusLabel(detail.status)}
            </Badge>
          </div>
          <h1 className="truncate text-xl font-semibold text-slate-900">
            Sản lượng thực tế — {detail.contractCode}
          </h1>
        </div>

        <div className="flex flex-wrap items-center gap-2">
          {detail.canEdit && (
            <Button
              variant="secondary"
              onClick={() => navigate(`/actual-volumes/${detail.id}/edit`)}
            >
              <Edit3 className="h-4 w-4" />
              <span>Chỉnh sửa</span>
            </Button>
          )}
          {detail.canReconcile && (
            <Button
              onClick={handleReconcile}
              disabled={acting}
              data-testid="btn-reconcile-volume"
            >
              <CheckCircle2 className="h-4 w-4" />
              <span>Xác nhận đối soát</span>
            </Button>
          )}
          {detail.canReopenDraft && (
            <Button
              variant="secondary"
              onClick={() => {
                setModalError(null);
                setReopenModalOpen(true);
              }}
              disabled={acting}
            >
              <RotateCcw className="h-4 w-4" />
              <span>Mở lại bản nháp</span>
            </Button>
          )}
          {detail.canLock && (
            <Button
              className="bg-indigo-600 hover:bg-indigo-700"
              onClick={handleLock}
              disabled={acting}
              data-testid="btn-lock-volume"
            >
              <Lock className="h-4 w-4" />
              <span>Khóa kỳ sản lượng</span>
            </Button>
          )}
          {detail.canUnlock && (
            <Button
              variant="danger"
              onClick={() => {
                setModalError(null);
                setUnlockModalOpen(true);
              }}
              disabled={acting}
              data-testid="btn-unlock-volume"
            >
              <Unlock className="h-4 w-4" />
              <span>Mở khóa kỳ sản lượng</span>
            </Button>
          )}
          {detail.canDelete && (
            <Button
              variant="danger"
              onClick={() => setDeleteModalOpen(true)}
              disabled={acting}
            >
              <Trash2 className="h-4 w-4" />
              <span>Xóa bản nháp</span>
            </Button>
          )}
        </div>
      </div>

      {notice && <Alert variant={notice.variant}>{notice.text}</Alert>}

      {/* 3-step Progress Stepper */}
      <Card>
        <CardContent className="px-5 py-4">
          <div className="grid grid-cols-3 gap-3">
            {STEPS.map((step) => {
              const completed = currentStepOrder > step.order;
              const active = currentStepOrder === step.order;
              return (
                <div
                  key={step.key}
                  className={cn(
                    'flex items-center gap-2.5 rounded-lg border px-3 py-2.5 text-xs',
                    active
                      ? 'border-[#1D4ED8] bg-blue-50/70 text-[#1D4ED8]'
                      : completed
                      ? 'border-emerald-200 bg-emerald-50/60 text-emerald-800'
                      : 'border-slate-200 bg-slate-50/60 text-slate-400'
                  )}
                >
                  <span
                    className={cn(
                      'flex h-6 w-6 shrink-0 items-center justify-center rounded-full font-mono text-[11px] font-semibold',
                      active
                        ? 'bg-[#1D4ED8] text-white'
                        : completed
                        ? 'bg-[#16A34A] text-white'
                        : 'bg-slate-200 text-slate-500'
                    )}
                  >
                    {step.order}
                  </span>
                  <span className="font-medium whitespace-nowrap">
                    {step.label}
                  </span>
                </div>
              );
            })}
          </div>
        </CardContent>
      </Card>

      <div className="grid grid-cols-1 gap-4 lg:grid-cols-12">
        <div className="space-y-4 lg:col-span-8">
          <Card>
            <CardHeader className="pb-3">
              <CardTitle className="text-sm font-semibold text-slate-900">
                Chi tiết dòng sản lượng ({detail.items.length} dòng)
              </CardTitle>
            </CardHeader>
            <CardContent className="p-0">
              <div className="overflow-x-auto">
                <table className="w-full border-collapse text-left">
                  <thead>
                    <tr className="border-b border-slate-200/80 bg-[#F8FAFC] text-xs font-medium text-slate-500">
                      <th className="py-2.5 pl-4 pr-2 whitespace-nowrap">
                        Mã dịch vụ
                      </th>
                      <th className="py-2.5 px-2">Tên dịch vụ &amp; Nhóm</th>
                      <th className="py-2.5 px-2 text-right whitespace-nowrap">
                        Số lượng
                      </th>
                      <th className="py-2.5 px-2 whitespace-nowrap">
                        Ngày thực hiện
                      </th>
                      <th className="py-2.5 pl-2 pr-4 whitespace-nowrap">
                        Chứng từ tham chiếu
                      </th>
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-slate-200/70 text-xs">
                    {detail.items.map((item) => (
                      <tr key={item.id}>
                        <td className="py-2.5 pl-4 pr-2 font-mono font-medium text-slate-800 whitespace-nowrap">
                          {item.serviceCode}
                        </td>
                        <td className="py-2.5 px-2">
                          <div className="font-medium text-slate-900">
                            {item.serviceName}
                          </div>
                          <div className="mt-0.5 text-[11px] text-slate-500">
                            {item.serviceCategoryName}
                          </div>
                        </td>
                        <td className="py-2.5 px-2 text-right font-mono font-semibold text-slate-900 tabular-nums whitespace-nowrap">
                          {formatQuantityVN(item.quantity)}{' '}
                          <span className="font-sans text-[11px] font-normal text-slate-500">
                            {item.unitDisplayName}
                          </span>
                        </td>
                        <td className="py-2.5 px-2 font-mono text-[11px] text-slate-600 tabular-nums whitespace-nowrap">
                          {formatDateVN(item.operationDate)}
                        </td>
                        <td className="py-2.5 pl-2 pr-4 font-mono text-[11px] text-slate-600 whitespace-nowrap">
                          {item.referenceNo || '—'}
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            </CardContent>
          </Card>
        </div>

        <div className="space-y-4 lg:col-span-4">
          <div className="space-y-4 lg:sticky lg:top-[72px]">
            <Card>
              <CardHeader className="pb-2.5">
                <CardTitle className="text-sm font-semibold text-slate-900">
                  Thông tin đối soát &amp; Khóa kỳ
                </CardTitle>
              </CardHeader>
              <CardContent className="space-y-2.5 text-xs">
                <div>
                  <div className="text-slate-500">Khách hàng</div>
                  <Link
                    to={`/customers/${detail.customerId}`}
                    className="mt-0.5 block font-medium text-[#1D4ED8] hover:underline"
                  >
                    {detail.customerCode} · {detail.customerName}
                  </Link>
                </div>
                <div>
                  <div className="text-slate-500">Hợp đồng</div>
                  <Link
                    to={`/contracts/${detail.contractId}`}
                    className="mt-0.5 block font-mono font-medium text-[#1D4ED8] hover:underline"
                  >
                    {detail.contractCode} · {detail.contractName}
                  </Link>
                </div>
                <div>
                  <div className="text-slate-500">Khoảng ngày kỳ</div>
                  <div className="mt-0.5 font-mono font-medium text-slate-800 tabular-nums">
                    {formatDateVN(detail.periodFrom)} –{' '}
                    {formatDateVN(detail.periodTo)}
                  </div>
                </div>
                <div>
                  <div className="text-slate-500">Người ghi nhận</div>
                  <div className="mt-0.5 font-medium text-slate-800">
                    {stripEmployeeCodePrefix(detail.createdBy)} ·{' '}
                    <span className="font-mono text-[11px] text-slate-500">
                      {formatDateTimeVN(detail.createdAt)}
                    </span>
                  </div>
                </div>
                {detail.reconciledBy && (
                  <div>
                    <div className="text-slate-500">Xác nhận đối soát</div>
                    <div className="mt-0.5 font-medium text-sky-800">
                      {stripEmployeeCodePrefix(detail.reconciledBy)} ·{' '}
                      <span className="font-mono text-[11px]">
                        {formatDateTimeVN(detail.reconciledAt)}
                      </span>
                    </div>
                  </div>
                )}
                {detail.lockedBy && (
                  <div>
                    <div className="text-slate-500">Người khóa kỳ</div>
                    <div className="mt-0.5 font-medium text-indigo-800">
                      {stripEmployeeCodePrefix(detail.lockedBy)} ·{' '}
                      <span className="font-mono text-[11px]">
                        {formatDateTimeVN(detail.lockedAt)}
                      </span>
                    </div>
                  </div>
                )}
                {detail.notes && (
                  <div className="border-t border-slate-100 pt-2">
                    <div className="text-slate-500">Ghi chú</div>
                    <div className="mt-0.5 whitespace-pre-line text-slate-700">
                      {detail.notes}
                    </div>
                  </div>
                )}
              </CardContent>
            </Card>

            {detail.unlockCount > 0 && (
              <Alert variant="warning">
                <div className="space-y-1 text-xs">
                  <div className="flex items-center gap-1.5 font-semibold text-amber-900">
                    <ShieldAlert className="h-4 w-4 shrink-0" />
                    <span>Vết mở khóa đặc biệt ({detail.unlockCount} lần)</span>
                  </div>
                  <div>
                    Gần nhất bởi{' '}
                    <strong>{stripEmployeeCodePrefix(detail.unlockedBy)}</strong>{' '}
                    lúc{' '}
                    <span className="font-mono">
                      {formatDateTimeVN(detail.unlockedAt)}
                    </span>
                  </div>
                  {detail.unlockReason && (
                    <div className="text-amber-800">
                      Lý do: {detail.unlockReason}
                    </div>
                  )}
                </div>
              </Alert>
            )}
          </div>
        </div>
      </div>

      {/* Reopen draft modal */}
      {reopenModalOpen && (
        <div
          className="fixed inset-0 z-50 flex items-center justify-center bg-slate-900/45 p-4"
          role="dialog"
          aria-modal="true"
        >
          <div className="w-full max-w-md rounded-xl border border-slate-200 bg-white shadow-xl">
            <div className="flex items-center justify-between border-b border-slate-200/80 px-5 py-3.5">
              <div className="flex items-center gap-2 font-semibold text-slate-900">
                <RotateCcw className="h-4 w-4 text-[#D97706]" />
                <span>Mở lại bản nháp sản lượng</span>
              </div>
              <button
                type="button"
                onClick={() => setReopenModalOpen(false)}
                className="cursor-pointer rounded p-1 text-slate-400 hover:bg-slate-100"
              >
                <X className="h-4 w-4" />
              </button>
            </div>
            <form onSubmit={handleReopenDraft}>
              <div className="space-y-3 px-5 py-4 text-xs">
                {modalError && <Alert variant="danger">{modalError}</Alert>}
                <div className="space-y-1.5">
                  <Label htmlFor="reopen-reason">
                    Lý do mở lại bản nháp (tối thiểu 5 ký tự){' '}
                    <span className="text-[#DC2626]">*</span>
                  </Label>
                  <Textarea
                    id="reopen-reason"
                    rows={3}
                    value={reopenReason}
                    onChange={(e) => setReopenReason(e.target.value)}
                    placeholder="Ghi rõ hạng mục sản lượng cần điều chỉnh trước khi khóa kỳ..."
                  />
                </div>
              </div>
              <div className="flex items-center justify-end gap-2 border-t border-slate-200/80 bg-[#F8FAFC] px-5 py-3">
                <Button
                  type="button"
                  variant="secondary"
                  onClick={() => setReopenModalOpen(false)}
                  disabled={acting}
                >
                  Hủy
                </Button>
                <Button type="submit" disabled={acting}>
                  Xác nhận mở lại
                </Button>
              </div>
            </form>
          </div>
        </div>
      )}

      {/* Special Unlock Modal (Management / Admin only) */}
      {unlockModalOpen && (
        <div
          className="fixed inset-0 z-50 flex items-center justify-center bg-slate-900/45 p-4"
          role="dialog"
          aria-modal="true"
        >
          <div className="w-full max-w-lg rounded-xl border border-slate-200 bg-white shadow-xl">
            <div className="flex items-center justify-between border-b border-slate-200/80 px-5 py-3.5">
              <div className="flex items-center gap-2 font-semibold text-slate-900">
                <Unlock className="h-4 w-4 text-[#DC2626]" />
                <span>Mở khóa đặc biệt kỳ sản lượng</span>
              </div>
              <button
                type="button"
                onClick={() => setUnlockModalOpen(false)}
                className="cursor-pointer rounded p-1 text-slate-400 hover:bg-slate-100"
              >
                <X className="h-4 w-4" />
              </button>
            </div>
            <form onSubmit={handleUnlock}>
              <div className="space-y-3 px-5 py-4 text-xs">
                <Alert variant="warning">
                  Sau khi mở khóa, kỳ sản lượng sẽ quay về trạng thái{' '}
                  <strong>Đang nhập liệu</strong>, xóa dấu xác nhận đối soát và
                  khóa kỳ cũ, đồng thời gửi thông báo tự động tới Phòng Khai
                  thác để rà soát và khóa lại từ đầu.
                </Alert>
                {modalError && <Alert variant="danger">{modalError}</Alert>}
                <div className="space-y-1.5">
                  <Label htmlFor="unlock-reason">
                    Lý do mở khóa bắt buộc (tối thiểu 10 ký tự){' '}
                    <span className="text-[#DC2626]">*</span>
                  </Label>
                  <Textarea
                    id="unlock-reason"
                    rows={3}
                    value={unlockReason}
                    onChange={(e) => setUnlockReason(e.target.value)}
                    placeholder="Ghi rõ căn cứ phê duyệt mở khóa kỳ sản lượng theo biên bản đối chiếu..."
                  />
                </div>
              </div>
              <div className="flex items-center justify-end gap-2 border-t border-slate-200/80 bg-[#F8FAFC] px-5 py-3">
                <Button
                  type="button"
                  variant="secondary"
                  onClick={() => setUnlockModalOpen(false)}
                  disabled={acting}
                >
                  Hủy
                </Button>
                <Button
                  type="submit"
                  variant="danger"
                  disabled={acting}
                  data-testid="btn-confirm-unlock-volume"
                >
                  Xác nhận mở khóa kỳ
                </Button>
              </div>
            </form>
          </div>
        </div>
      )}

      {/* Delete Draft Modal */}
      {deleteModalOpen && (
        <div
          className="fixed inset-0 z-50 flex items-center justify-center bg-slate-900/45 p-4"
          role="dialog"
          aria-modal="true"
        >
          <div className="w-full max-w-md rounded-xl border border-slate-200 bg-white shadow-xl">
            <div className="flex items-center justify-between border-b border-slate-200/80 px-5 py-3.5">
              <div className="flex items-center gap-2 font-semibold text-slate-900">
                <AlertTriangle className="h-4 w-4 text-[#DC2626]" />
                <span>Xác nhận xóa bản nháp sản lượng</span>
              </div>
              <button
                type="button"
                onClick={() => setDeleteModalOpen(false)}
                className="cursor-pointer rounded p-1 text-slate-400 hover:bg-slate-100"
              >
                <X className="h-4 w-4" />
              </button>
            </div>
            <div className="px-5 py-4 text-xs text-slate-600">
              Bạn có chắc chắn muốn xóa bản nháp sản lượng{' '}
              <strong>{detail.volumeCode}</strong>? Thao tác này không thể hoàn
              tác.
            </div>
            <div className="flex items-center justify-end gap-2 border-t border-slate-200/80 bg-[#F8FAFC] px-5 py-3">
              <Button
                type="button"
                variant="secondary"
                onClick={() => setDeleteModalOpen(false)}
                disabled={acting}
              >
                Hủy
              </Button>
              <Button
                type="button"
                variant="danger"
                onClick={handleDelete}
                disabled={acting}
              >
                Xóa bản nháp
              </Button>
            </div>
          </div>
        </div>
      )}
    </div>
  );
};
