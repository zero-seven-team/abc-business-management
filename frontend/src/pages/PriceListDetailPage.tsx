import React, { useCallback, useEffect, useState } from 'react';
import { Link, useNavigate, useParams } from 'react-router-dom';
import axios from 'axios';
import {
  AlertTriangle,
  CheckCircle2,
  CopyPlus,
  Edit3,
  History,
  Loader2,
  RotateCcw,
  Send,
  Trash2,
  X,
  XCircle,
} from 'lucide-react';
import { Button } from '@/components/ui/button';
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card';
import { Badge } from '@/components/ui/badge';
import { Alert } from '@/components/ui/alert';
import { Input } from '@/components/ui/input';
import { Label } from '@/components/ui/label';
import { Textarea } from '@/components/ui/textarea';
import { ApprovalProgressTimeline } from '@/components/approvals/ApprovalProgressTimeline';
import { SubmitDocumentModal } from '@/components/approvals/SubmitDocumentModal';
import { ApprovalDecisionModal } from '@/components/approvals/ApprovalDecisionModal';
import {
  createPriceListNewVersion,
  deletePriceList,
  getPriceListById,
  submitPriceList,
} from '@/services/priceListService';
import { extractProblemDetails } from '@/services/apiClient';
import {
  getPriceListBadgeVariant,
  getPriceListStatusLabel,
  PRICE_LIST_SCOPE_LABELS,
  type PriceListDetail,
  type SubmitPriceListResponse,
} from '@/types/priceList';
import type {
  DocumentApprovalProgress,
  WorkflowDecision,
} from '@/types/workflow';
import {
  daysUntilVietnamDate,
  formatCurrencyVND,
  formatDateTimeVN,
  formatDateVN,
  stripEmployeeCodePrefix,
} from '@/lib/utils';

export const PriceListDetailPage: React.FC = () => {
  const { id } = useParams<{ id: string }>();
  const navigate = useNavigate();

  const [detail, setDetail] = useState<PriceListDetail | null>(null);
  const [progress, setProgress] = useState<DocumentApprovalProgress | null>(
    null
  );
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [notice, setNotice] = useState<{
    variant: 'success' | 'danger' | 'info';
    text: string;
  } | null>(null);
  const [refreshKey, setRefreshKey] = useState(0);

  const [submitModalOpen, setSubmitModalOpen] = useState(false);
  const [decisionType, setDecisionType] = useState<WorkflowDecision | null>(
    null
  );
  const [deleteModalOpen, setDeleteModalOpen] = useState(false);
  const [deleting, setDeleting] = useState(false);

  const [newVersionModalOpen, setNewVersionModalOpen] = useState(false);
  const [newVersionFrom, setNewVersionFrom] = useState('');
  const [newVersionTo, setNewVersionTo] = useState('');
  const [newVersionNotes, setNewVersionNotes] = useState('');
  const [creatingVersion, setCreatingVersion] = useState(false);

  const fetchDetail = useCallback(
    async (signal?: AbortSignal) => {
      if (!id) return;
      setLoading(true);
      setError(null);
      try {
        const res = await getPriceListById(id, signal);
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
  }, [fetchDetail, refreshKey]);

  const handleOpenNewVersion = () => {
    if (!detail) return;
    setNewVersionFrom(detail.validFrom);
    setNewVersionTo(detail.validTo);
    setNewVersionNotes(detail.notes ?? '');
    setNewVersionModalOpen(true);
  };

  const handleCreateNewVersion = async (event: React.FormEvent) => {
    event.preventDefault();
    if (!detail || creatingVersion) return;

    setCreatingVersion(true);
    try {
      const created = await createPriceListNewVersion(detail.id, {
        validFrom: newVersionFrom || null,
        validTo: newVersionTo || null,
        notes: newVersionNotes.trim() || null,
      });
      setNewVersionModalOpen(false);
      navigate(`/price-lists/${created.id}`);
    } catch (err) {
      const problem = extractProblemDetails(err);
      setNotice({
        variant: 'danger',
        text: problem.detail || problem.title,
      });
      setNewVersionModalOpen(false);
    } finally {
      setCreatingVersion(false);
    }
  };

  const handleDelete = async () => {
    if (!detail || deleting) return;
    setDeleting(true);
    try {
      await deletePriceList(detail.id);
      navigate('/price-lists', { replace: true });
    } catch (err) {
      const problem = extractProblemDetails(err);
      setNotice({
        variant: 'danger',
        text: problem.detail || problem.title,
      });
      setDeleteModalOpen(false);
    } finally {
      setDeleting(false);
    }
  };

  if (loading) {
    return (
      <div className="flex items-center justify-center gap-2 py-16 text-xs text-slate-500">
        <Loader2 className="h-4 w-4 animate-spin text-[#1D4ED8]" />
        <span>Đang tải chi tiết bảng giá…</span>
      </div>
    );
  }

  if (error || !detail) {
    return (
      <Alert variant="danger" title="Không tải được chi tiết bảng giá">
        {error || 'Bảng giá không tồn tại.'}
      </Alert>
    );
  }

  const daysLeft = daysUntilVietnamDate(detail.validTo);
  const showExpiringWarning =
    detail.status === 'Effective' && daysLeft >= 0 && daysLeft <= 30;
  const activeRound = progress?.activeRound;
  const currentStep = progress?.currentStep;
  const canActCurrentStep = Boolean(
    activeRound && currentStep && currentStep.canCurrentUserAct
  );

  return (
    <div className="space-y-4">
      {/* Header bar */}
      <div className="flex flex-col gap-3 lg:flex-row lg:items-center lg:justify-between">
        <div className="min-w-0 space-y-1">
          <div className="flex flex-wrap items-center gap-2">
            <span className="font-mono text-xs font-semibold text-[#1D4ED8]">
              {detail.priceListCode}
            </span>
            <span className="rounded bg-slate-100 px-1.5 py-0.5 font-mono text-[11px] font-medium text-slate-600">
              Phiên bản v{detail.versionNumber}
            </span>
            <Badge variant={getPriceListBadgeVariant(detail.status)}>
              {getPriceListStatusLabel(detail.status)}
            </Badge>
          </div>
          <h1 className="truncate text-xl font-semibold text-slate-900">
            {detail.name}
          </h1>
        </div>

        <div className="flex flex-wrap items-center gap-2">
          {canActCurrentStep && (
            <>
              <Button
                className="bg-[#16A34A] hover:bg-emerald-700"
                onClick={() => setDecisionType('Approve')}
                data-testid="btn-approve-price-list"
              >
                <CheckCircle2 className="h-4 w-4" />
                <span>Phê duyệt</span>
              </Button>
              <Button
                variant="secondary"
                className="border-amber-200 text-amber-700 hover:bg-amber-50"
                onClick={() => setDecisionType('RequestRevision')}
              >
                <RotateCcw className="h-4 w-4" />
                <span>Yêu cầu sửa</span>
              </Button>
              <Button
                variant="danger"
                onClick={() => setDecisionType('Reject')}
              >
                <XCircle className="h-4 w-4" />
                <span>Từ chối</span>
              </Button>
            </>
          )}

          {detail.canEdit && (
            <Button
              variant="secondary"
              onClick={() => navigate(`/price-lists/${detail.id}/edit`)}
              data-testid="btn-edit-price-list"
            >
              <Edit3 className="h-4 w-4" />
              <span>Chỉnh sửa</span>
            </Button>
          )}

          {detail.canSubmit && (
            <Button
              onClick={() => setSubmitModalOpen(true)}
              data-testid="btn-submit-price-list"
            >
              <Send className="h-4 w-4" />
              <span>Gửi duyệt</span>
            </Button>
          )}

          {detail.canCreateNewVersion && (
            <Button
              onClick={handleOpenNewVersion}
              data-testid="btn-new-version-price-list"
            >
              <CopyPlus className="h-4 w-4" />
              <span>Tạo phiên bản mới</span>
            </Button>
          )}

          {detail.canDelete && (
            <Button
              variant="danger"
              onClick={() => setDeleteModalOpen(true)}
              data-testid="btn-delete-price-list"
            >
              <Trash2 className="h-4 w-4" />
              <span>Xóa bản nháp</span>
            </Button>
          )}
        </div>
      </div>

      {notice && <Alert variant={notice.variant}>{notice.text}</Alert>}

      {detail.isReferencedByBilling && (
        <Alert variant="info">
          Bảng giá này đã được sử dụng để lập bảng thanh toán nên bị khóa chỉnh
          sửa trực tiếp. Để điều chỉnh đơn giá, vui lòng sử dụng chức năng{' '}
          <strong>Tạo phiên bản mới</strong>.
        </Alert>
      )}

      {showExpiringWarning && (
        <Alert variant={daysLeft <= 7 ? 'danger' : 'warning'}>
          Bảng giá sẽ hết hiệu lực vào ngày{' '}
          <strong>{formatDateVN(detail.validTo)}</strong> (còn{' '}
          <strong className="tabular-nums">{daysLeft}</strong> ngày). Vui lòng
          tạo phiên bản mới nếu tiếp tục áp dụng.
        </Alert>
      )}

      <div className="grid grid-cols-1 gap-4 lg:grid-cols-12">
        {/* Left main content */}
        <div className="space-y-4 lg:col-span-8">
          <Card>
            <CardHeader className="pb-3">
              <CardTitle className="text-sm font-semibold text-slate-900">
                Thông tin phạm vi &amp; Thời gian hiệu lực
              </CardTitle>
            </CardHeader>
            <CardContent className="grid grid-cols-1 gap-3 text-xs sm:grid-cols-2">
              <div>
                <div className="text-slate-500">Khách hàng</div>
                <div className="mt-0.5 font-medium text-slate-900">
                  <Link
                    to={`/customers/${detail.customerId}`}
                    className="text-[#1D4ED8] hover:underline"
                  >
                    {detail.customerCode} · {detail.customerName}
                  </Link>
                </div>
              </div>

              <div>
                <div className="text-slate-500">Phạm vi áp dụng</div>
                <div className="mt-0.5 font-medium text-slate-900">
                  {PRICE_LIST_SCOPE_LABELS[detail.scopeType]}
                  {detail.contractId && detail.contractCode && (
                    <>
                      {' · '}
                      <Link
                        to={`/contracts/${detail.contractId}`}
                        className="font-mono text-[#1D4ED8] hover:underline"
                      >
                        {detail.contractCode}
                      </Link>
                    </>
                  )}
                </div>
              </div>

              <div>
                <div className="text-slate-500">Nhóm dịch vụ</div>
                <div className="mt-0.5 font-medium text-slate-900">
                  {detail.serviceCategoryName}
                </div>
              </div>

              <div>
                <div className="text-slate-500">Thời gian hiệu lực</div>
                <div className="mt-0.5 font-mono font-medium text-slate-900 tabular-nums">
                  {formatDateVN(detail.validFrom)} –{' '}
                  {formatDateVN(detail.validTo)}
                </div>
              </div>

              <div>
                <div className="text-slate-500">Người khởi tạo</div>
                <div className="mt-0.5 font-medium text-slate-800">
                  {stripEmployeeCodePrefix(detail.createdBy)} ·{' '}
                  <span className="font-mono text-[11px] text-slate-500">
                    {formatDateTimeVN(detail.createdAt)}
                  </span>
                </div>
              </div>

              <div>
                <div className="text-slate-500">Đơn vị tiền tệ</div>
                <div className="mt-0.5 font-mono font-medium text-slate-900">
                  {detail.currency}
                </div>
              </div>

              {detail.notes && (
                <div className="sm:col-span-2">
                  <div className="text-slate-500">Ghi chú</div>
                  <div className="mt-0.5 whitespace-pre-line text-slate-700">
                    {detail.notes}
                  </div>
                </div>
              )}
            </CardContent>
          </Card>

          {/* Items table */}
          <Card>
            <CardHeader className="pb-3">
              <CardTitle className="text-sm font-semibold text-slate-900">
                Chi tiết đơn giá dịch vụ ({detail.items.length} hạng mục)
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
                      <th className="py-2.5 px-2">Tên hạng mục dịch vụ</th>
                      <th className="py-2.5 px-2 whitespace-nowrap">Đơn vị</th>
                      <th className="py-2.5 px-2 text-right whitespace-nowrap">
                        Đơn giá (VND)
                      </th>
                      <th className="py-2.5 pl-2 pr-4 text-right whitespace-nowrap">
                        Thuế VAT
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
                          {item.description && (
                            <div className="mt-0.5 text-[11px] text-slate-500">
                              {item.description}
                            </div>
                          )}
                        </td>
                        <td className="py-2.5 px-2 text-slate-600 whitespace-nowrap">
                          {item.unitDisplayName}
                        </td>
                        <td className="py-2.5 px-2 text-right font-mono font-medium text-slate-900 tabular-nums whitespace-nowrap">
                          {formatCurrencyVND(item.unitPrice)}
                        </td>
                        <td className="py-2.5 pl-2 pr-4 text-right font-mono text-slate-600 tabular-nums whitespace-nowrap">
                          {item.vatRate}%
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            </CardContent>
          </Card>

          {/* Version History */}
          <Card>
            <CardHeader className="pb-3">
              <div className="flex items-center gap-2">
                <History className="h-4 w-4 text-slate-500" />
                <CardTitle className="text-sm font-semibold text-slate-900">
                  Lịch sử các phiên bản ({detail.versions.length})
                </CardTitle>
              </div>
            </CardHeader>
            <CardContent className="p-0">
              <div className="overflow-x-auto">
                <table className="w-full border-collapse text-left">
                  <thead>
                    <tr className="border-b border-slate-200/80 bg-[#F8FAFC] text-xs font-medium text-slate-500">
                      <th className="py-2.5 pl-4 pr-2 whitespace-nowrap">
                        Phiên bản
                      </th>
                      <th className="py-2.5 px-2 whitespace-nowrap">
                        Mã bảng giá
                      </th>
                      <th className="py-2.5 px-2 whitespace-nowrap">
                        Hiệu lực
                      </th>
                      <th className="py-2.5 pl-2 pr-4 text-right whitespace-nowrap">
                        Trạng thái
                      </th>
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-slate-200/70 text-xs">
                    {detail.versions.map((ver) => (
                      <tr
                        key={ver.id}
                        className={ver.id === detail.id ? 'bg-blue-50/40' : ''}
                      >
                        <td className="py-2.5 pl-4 pr-2 font-mono font-semibold text-slate-800 whitespace-nowrap">
                          v{ver.versionNumber}
                          {ver.id === detail.id && (
                            <span className="ml-1.5 text-[10px] font-normal text-[#1D4ED8]">
                              (Đang xem)
                            </span>
                          )}
                        </td>
                        <td className="py-2.5 px-2 whitespace-nowrap">
                          <Link
                            to={`/price-lists/${ver.id}`}
                            className="font-mono text-xs font-medium text-[#1D4ED8] hover:underline"
                          >
                            {ver.priceListCode}
                          </Link>
                        </td>
                        <td className="py-2.5 px-2 font-mono text-[11px] text-slate-600 tabular-nums whitespace-nowrap">
                          {formatDateVN(ver.validFrom)} –{' '}
                          {formatDateVN(ver.validTo)}
                        </td>
                        <td className="py-2.5 pl-2 pr-4 text-right whitespace-nowrap">
                          <Badge
                            variant={getPriceListBadgeVariant(ver.status)}
                          >
                            {getPriceListStatusLabel(ver.status)}
                          </Badge>
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            </CardContent>
          </Card>
        </div>

        {/* Right sticky Approval Timeline */}
        <div className="lg:col-span-4">
          <div className="lg:sticky lg:top-[72px]">
            <ApprovalProgressTimeline
              documentTypeCode="PRICE_LIST"
              documentId={detail.id}
              refreshKey={refreshKey}
              onProgressLoaded={setProgress}
            />
          </div>
        </div>
      </div>

      {/* Submit modal */}
      <SubmitDocumentModal<SubmitPriceListResponse>
        open={submitModalOpen}
        documentTypeCode="PRICE_LIST"
        documentId={detail.id}
        documentCode={detail.priceListCode}
        documentTitle={detail.name}
        modalTitle="Gửi duyệt bảng giá dịch vụ"
        onSubmitDocument={(payload, idempotencyKey) =>
          submitPriceList(detail.id, payload, idempotencyKey)
        }
        onClose={() => setSubmitModalOpen(false)}
        onSubmitted={() => {
          setSubmitModalOpen(false);
          setNotice({
            variant: 'success',
            text: `Đã gửi duyệt bảng giá ${detail.priceListCode} thành công.`,
          });
          setRefreshKey((k) => k + 1);
        }}
      />

      {/* Approval decision modal */}
      {decisionType && activeRound && currentStep && (
        <ApprovalDecisionModal
          open={Boolean(decisionType)}
          decision={decisionType}
          instanceId={activeRound.workflowInstanceId}
          stepInstanceId={currentStep.stepInstanceId}
          stepOrder={currentStep.stepOrder}
          stepName={currentStep.stepName}
          documentTypeCode="PRICE_LIST"
          documentCode={detail.priceListCode}
          documentTitle={detail.name}
          customerName={detail.customerName}
          valueSummaryLabel={`${detail.items.length} hạng mục giá`}
          expectedVersion={activeRound.instanceVersion}
          onClose={() => setDecisionType(null)}
          onConflictReload={() => setRefreshKey((k) => k + 1)}
          onSuccess={() => {
            setDecisionType(null);
            setNotice({
              variant: 'success',
              text: `Đã xử lý bước phê duyệt cho bảng giá ${detail.priceListCode}.`,
            });
            setRefreshKey((k) => k + 1);
          }}
        />
      )}

      {/* New version modal */}
      {newVersionModalOpen && (
        <div
          className="fixed inset-0 z-50 flex items-center justify-center bg-slate-900/45 p-4"
          role="dialog"
          aria-modal="true"
        >
          <div className="flex max-h-[90vh] w-full max-w-md flex-col overflow-hidden rounded-xl border border-slate-200 bg-white shadow-xl">
            <div className="flex items-center justify-between border-b border-slate-200/80 px-5 py-3.5">
              <div className="flex items-center gap-2 font-semibold text-slate-900">
                <CopyPlus className="h-4 w-4 text-[#1D4ED8]" />
                <span>Tạo phiên bản bảng giá mới</span>
              </div>
              <button
                type="button"
                aria-label="Đóng hộp thoại"
                onClick={() => setNewVersionModalOpen(false)}
                className="cursor-pointer rounded p-1 text-slate-400 hover:bg-slate-100"
              >
                <X className="h-4 w-4" />
              </button>
            </div>
            <form onSubmit={handleCreateNewVersion}>
              <div className="space-y-3 px-5 py-4 text-xs">
                <p className="text-slate-600">
                  Hệ thống sẽ sao chép toàn bộ hạng mục đơn giá từ{' '}
                  <strong>
                    {detail.priceListCode} (v{detail.versionNumber})
                  </strong>{' '}
                  sang phiên bản mới ở trạng thái Bản nháp. Khi phiên bản mới có
                  hiệu lực, phiên bản cũ sẽ tự động chuyển sang Đã thay thế.
                </p>
                <div className="grid grid-cols-2 gap-3">
                  <div className="space-y-1">
                    <Label htmlFor="nv-from">Hiệu lực từ ngày</Label>
                    <Input
                      id="nv-from"
                      type="date"
                      value={newVersionFrom}
                      onChange={(e) => setNewVersionFrom(e.target.value)}
                      className="h-9 text-xs"
                    />
                  </div>
                  <div className="space-y-1">
                    <Label htmlFor="nv-to">Hiệu lực đến ngày</Label>
                    <Input
                      id="nv-to"
                      type="date"
                      value={newVersionTo}
                      onChange={(e) => setNewVersionTo(e.target.value)}
                      className="h-9 text-xs"
                    />
                  </div>
                </div>
                <div className="space-y-1">
                  <Label htmlFor="nv-notes">Ghi chú phiên bản mới</Label>
                  <Textarea
                    id="nv-notes"
                    rows={2}
                    value={newVersionNotes}
                    onChange={(e) => setNewVersionNotes(e.target.value)}
                    placeholder="Lý do điều chỉnh đơn giá..."
                  />
                </div>
              </div>
              <div className="flex items-center justify-end gap-2 border-t border-slate-200/80 bg-[#F8FAFC] px-5 py-3">
                <Button
                  type="button"
                  variant="secondary"
                  onClick={() => setNewVersionModalOpen(false)}
                  disabled={creatingVersion}
                >
                  Hủy
                </Button>
                <Button type="submit" disabled={creatingVersion}>
                  {creatingVersion ? (
                    <Loader2 className="h-4 w-4 animate-spin" />
                  ) : (
                    <CopyPlus className="h-4 w-4" />
                  )}
                  <span>Tạo phiên bản mới</span>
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
                <span>Xác nhận xóa bản nháp bảng giá</span>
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
              Bạn có chắc chắn muốn xóa bản nháp bảng giá{' '}
              <strong>{detail.priceListCode}</strong>? Thao tác này không thể
              hoàn tác.
            </div>
            <div className="flex items-center justify-end gap-2 border-t border-slate-200/80 bg-[#F8FAFC] px-5 py-3">
              <Button
                type="button"
                variant="secondary"
                onClick={() => setDeleteModalOpen(false)}
                disabled={deleting}
              >
                Hủy
              </Button>
              <Button
                type="button"
                variant="danger"
                onClick={handleDelete}
                disabled={deleting}
              >
                {deleting ? (
                  <Loader2 className="h-4 w-4 animate-spin" />
                ) : (
                  <Trash2 className="h-4 w-4" />
                )}
                <span>Xóa bản nháp</span>
              </Button>
            </div>
          </div>
        </div>
      )}
    </div>
  );
};
