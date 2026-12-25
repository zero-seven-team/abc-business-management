import React, { useCallback, useEffect, useMemo, useState } from 'react';
import { Link, useNavigate, useParams } from 'react-router-dom';
import axios from 'axios';
import {
  AlertTriangle,
  ArrowLeft,
  Building2,
  Calendar,
  CheckCircle2,
  Clock,
  Copy,
  Download,
  Edit3,
  FileText,
  Loader2,
  Lock,
  Paperclip,
  RotateCcw,
  Send,
  Trash2,
  User as UserIcon,
  XCircle,
} from 'lucide-react';
import { Button } from '@/components/ui/button';
import {
  Card,
  CardContent,
  CardHeader,
  CardTitle,
} from '@/components/ui/card';
import {
  Badge,
  getContractBadgeVariant,
  getContractStatusLabel,
} from '@/components/ui/badge';
import { Alert } from '@/components/ui/alert';
import { SubmitContractModal } from '@/components/approvals/SubmitContractModal';
import { ApprovalDecisionModal } from '@/components/approvals/ApprovalDecisionModal';
import { ApprovalProgressTimeline } from '@/components/approvals/ApprovalProgressTimeline';
import { useAuth } from '@/context/AuthContext';
import {
  cloneContract,
  deleteContractDraft,
  downloadContractAttachment,
  getContractById,
} from '@/services/contractService';
import { extractProblemDetails } from '@/services/apiClient';
import {
  isContractEditableStatus,
  type ContractDetail,
} from '@/types/contract';
import type {
  DocumentApprovalProgress,
  WorkflowDecision,
} from '@/types/workflow';
import { formatFileSize } from '@/lib/contractSchema';
import {
  formatCurrencyVND,
  formatDateTimeVN,
  formatDateVN,
} from '@/lib/utils';

export const ContractDetailPage: React.FC = () => {
  const { id } = useParamsSafe();
  const navigate = useNavigate();
  const { hasRole } = useAuth();
  const canManageContracts = hasRole('Sales', 'Admin');

  const [contract, setContract] = useState<ContractDetail | null>(null);
  const [progress, setProgress] = useState<DocumentApprovalProgress | null>(
    null
  );
  const [progressRefreshKey, setProgressRefreshKey] = useState(0);

  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [downloadingId, setDownloadingId] = useState<string | null>(null);
  const [downloadError, setDownloadError] = useState<string | null>(null);

  const [submitModalOpen, setSubmitModalOpen] = useState(false);
  const [cloning, setCloning] = useState(false);
  const [deleteModalOpen, setDeleteModalOpen] = useState(false);
  const [deletingDraft, setDeletingDraft] = useState(false);
  const [deleteError, setDeleteError] = useState<string | null>(null);

  const [actionToast, setActionToast] = useState<{
    variant: 'success' | 'danger';
    message: string;
  } | null>(null);

  const [decisionModal, setDecisionModal] = useState<{
    decision: WorkflowDecision;
    instanceId: string;
    instanceVersion: number;
    stepId: string;
    stepOrder: number;
    stepName: string;
  } | null>(null);

  const loadContract = useCallback(
    async (signal?: AbortSignal) => {
      if (!id) {
        setError('Không xác định được mã định danh hợp đồng.');
        setLoading(false);
        return;
      }

      setLoading(true);
      setError(null);
      try {
        const contractData = await getContractById(id, signal);
        setContract(contractData);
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

  const reloadAll = useCallback(() => {
    void loadContract();
    setProgressRefreshKey((k) => k + 1);
  }, [loadContract]);

  useEffect(() => {
    const controller = new AbortController();
    void loadContract(controller.signal);
    return () => controller.abort();
  }, [loadContract]);

  const handleProgressLoaded = useCallback((data: DocumentApprovalProgress) => {
    setProgress(data);
  }, []);

  const showToast = (variant: 'success' | 'danger', message: string) => {
    setActionToast({ variant, message });
    window.setTimeout(() => {
      setActionToast((curr) => (curr?.message === message ? null : curr));
    }, 6000);
  };

  const latestRound = progress?.rounds[0] ?? null;
  const activeRound = progress?.activeRound ?? null;
  const activeStep = progress?.currentStep ?? null;

  const latestRevisionStep = useMemo(() => {
    if (!latestRound || latestRound.status !== 'RevisionRequested') return null;
    return (
      latestRound.steps.find((s) => s.status === 'RevisionRequested') ?? null
    );
  }, [latestRound]);

  const latestRejectedStep = useMemo(() => {
    if (!latestRound || latestRound.status !== 'Rejected') return null;
    return latestRound.steps.find((s) => s.status === 'Rejected') ?? null;
  }, [latestRound]);

  const finalApprovedStep = useMemo(() => {
    if (!latestRound || latestRound.status !== 'Approved') return null;
    const approvedSteps = latestRound.steps.filter(
      (s) => s.status === 'Approved'
    );
    return approvedSteps[approvedSteps.length - 1] ?? null;
  }, [latestRound]);

  const handleDownload = async (attachmentId: string, fileName: string) => {
    if (!contract) return;
    setDownloadError(null);
    setDownloadingId(attachmentId);
    try {
      await downloadContractAttachment(contract.id, attachmentId, fileName);
    } catch (err) {
      const problem = extractProblemDetails(err);
      setDownloadError(problem.detail || problem.title);
    } finally {
      setDownloadingId(null);
    }
  };

  const handleCloneContract = async () => {
    if (!contract || cloning) return;
    setCloning(true);
    try {
      const cloned = await cloneContract(contract.id);
      navigate(`/contracts/${cloned.id}`);
    } catch (err) {
      const problem = extractProblemDetails(err);
      showToast('danger', problem.detail || problem.title);
    } finally {
      setCloning(false);
    }
  };

  const handleConfirmDeleteDraft = async () => {
    if (!contract || deletingDraft) return;
    setDeletingDraft(true);
    setDeleteError(null);
    try {
      await deleteContractDraft(contract.id);
      setDeleteModalOpen(false);
      navigate('/contracts', {
        replace: true,
        state: {
          toastMessage: `Đã xóa hợp đồng bản nháp ${contract.contractCode}.`,
        },
      });
    } catch (err) {
      const problem = extractProblemDetails(err);
      setDeleteError(problem.detail || problem.title);
    } finally {
      setDeletingDraft(false);
    }
  };

  if (loading) {
    return (
      <div className="flex items-center justify-center gap-2 py-20 text-xs text-slate-500">
        <Loader2 className="h-4 w-4 animate-spin text-[#1D4ED8]" />
        <span>Đang tải chi tiết hợp đồng…</span>
      </div>
    );
  }

  if (error || !contract) {
    return (
      <div className="space-y-4">
        <Alert variant="danger" title="Không thể hiển thị hồ sơ hợp đồng">
          {error || 'Không tìm thấy hợp đồng theo yêu cầu.'}
        </Alert>
        <Button variant="secondary" onClick={() => navigate('/contracts')}>
          <ArrowLeft className="h-4 w-4" />
          Quay về danh sách hợp đồng
        </Button>
      </div>
    );
  }

  const isEditable = isContractEditableStatus(contract.status);
  const hasAttachments = contract.attachments.length > 0;
  const isInApprovalFlow =
    contract.status === 'Submitted' || contract.status === 'UnderReview';
  const isRejected = contract.status === 'Rejected';
  const isApproved =
    contract.status === 'Approved' || contract.status === 'Active';
  const canDeleteDraft =
    canManageContracts &&
    contract.status === 'Draft' &&
    progress !== null &&
    !progress.hasWorkflow;

  return (
    <div className="space-y-4">
      {/* Top Heading */}
      <div className="flex flex-col gap-3 sm:flex-row sm:items-start sm:justify-between">
        <div className="min-w-0 space-y-1.5">
          <div className="flex flex-wrap items-center gap-2">
            <span className="rounded-md bg-blue-50/80 px-2 py-0.5 font-mono text-xs font-medium text-[#1D4ED8] ring-1 ring-inset ring-blue-200/80">
              {contract.contractCode}
            </span>
            <Badge
              variant={getContractBadgeVariant(contract.status)}
              data-testid="contract-detail-status-badge"
            >
              {getContractStatusLabel(contract.status)}
            </Badge>
          </div>
          <h1 className="text-xl font-semibold leading-snug text-slate-900">
            {contract.contractName}
          </h1>
        </div>

        <Button
          variant="secondary"
          size="sm"
          onClick={() => navigate('/contracts')}
          className="shrink-0"
        >
          <ArrowLeft className="h-3.5 w-3.5" />
          <span>Danh sách hợp đồng</span>
        </Button>
      </div>

      {actionToast && (
        <Alert variant={actionToast.variant}>{actionToast.message}</Alert>
      )}

      {/* 2-Column Layout: 8/12 main + 4/12 sticky */}
      <div className="grid grid-cols-1 items-start gap-5 lg:grid-cols-12">
        {/* Cột chính (8/12) */}
        <div className="space-y-4 lg:col-span-8">
          {/* Thông tin thương mại & Khách hàng */}
          <Card>
            <CardHeader className="border-b border-slate-200/80 px-5 py-3">
              <CardTitle className="text-[15px]">
                Thông tin thương mại &amp; Khách hàng
              </CardTitle>
            </CardHeader>
            <CardContent className="grid grid-cols-1 gap-4 p-5 text-xs sm:grid-cols-2">
              <div className="rounded-lg border border-slate-200/80 bg-[#F8FAFC] p-3.5 sm:col-span-2">
                <div className="flex items-start gap-2.5">
                  <Building2
                    className="mt-0.5 h-4 w-4 shrink-0 text-slate-400"
                    strokeWidth={1.65}
                  />
                  <div className="min-w-0 flex-1 space-y-1">
                    <div className="font-medium text-slate-900">
                      <Link
                        to={`/customers?search=${encodeURIComponent(contract.customerCode)}`}
                        className="font-mono text-[#1D4ED8] hover:underline"
                        title="Xem thông tin khách hàng"
                      >
                        {contract.customerCode}
                      </Link>{' '}
                      — {contract.customerName}
                    </div>
                    <div className="flex flex-wrap gap-x-4 gap-y-1 text-[11px] text-slate-600">
                      {contract.customerTaxCode && (
                        <span>
                          Mã số thuế:{' '}
                          <strong className="font-mono font-medium text-slate-800">
                            {contract.customerTaxCode}
                          </strong>
                        </span>
                      )}
                      {contract.customerLegalRepresentative && (
                        <span>
                          Người đại diện:{' '}
                          <strong className="font-medium text-slate-800">
                            {contract.customerLegalRepresentative}
                          </strong>
                        </span>
                      )}
                      {contract.customerContactPerson && (
                        <span>
                          Liên hệ:{' '}
                          <strong className="font-medium text-slate-800">
                            {contract.customerContactPerson}
                          </strong>
                        </span>
                      )}
                    </div>
                    {contract.customerAddress && (
                      <div className="text-[11px] text-slate-500">
                        Địa chỉ: {contract.customerAddress}
                      </div>
                    )}
                  </div>
                </div>
              </div>

              <div>
                <div className="text-slate-500">Thời hạn hiệu lực</div>
                <div className="mt-1 flex items-center gap-1.5 font-mono text-xs font-medium text-slate-900 tabular-nums">
                  <Calendar
                    className="h-3.5 w-3.5 text-slate-400"
                    strokeWidth={1.65}
                  />
                  <span>
                    {formatDateVN(contract.effectiveFrom)} –{' '}
                    {formatDateVN(contract.effectiveTo)}
                  </span>
                </div>
              </div>

              <div>
                <div className="text-slate-500">Giá trị hợp đồng</div>
                <div
                  className="mt-1 font-mono text-base font-semibold text-slate-900 tabular-nums"
                  data-testid="contract-detail-value"
                >
                  {formatCurrencyVND(contract.contractValue)}
                </div>
              </div>
            </CardContent>
          </Card>

          {/* Tiến độ phê duyệt dùng chung đa chứng từ */}
          <ApprovalProgressTimeline
            documentTypeCode="CONTRACT"
            documentId={contract.id}
            refreshKey={progressRefreshKey}
            onProgressLoaded={handleProgressLoaded}
          />

          {/* Điều khoản thanh toán & dịch vụ */}
          <Card>
            <CardHeader className="border-b border-slate-200/80 px-5 py-3">
              <CardTitle className="text-[15px]">
                Điều khoản thanh toán &amp; dịch vụ
              </CardTitle>
            </CardHeader>
            <CardContent className="space-y-4 p-5 text-xs">
              <div>
                <div className="font-medium text-slate-700">
                  Điều khoản thanh toán
                </div>
                <p className="mt-1.5 whitespace-pre-line rounded-lg border border-slate-200/80 bg-[#F8FAFC] p-3 leading-relaxed text-slate-700">
                  {contract.paymentTerms}
                </p>
              </div>

              <div>
                <div className="font-medium text-slate-700">
                  Điều khoản dịch vụ
                </div>
                <p className="mt-1.5 whitespace-pre-line rounded-lg border border-slate-200/80 bg-[#F8FAFC] p-3 leading-relaxed text-slate-700">
                  {contract.serviceTerms}
                </p>
              </div>
            </CardContent>
          </Card>

          {/* Tệp đính kèm */}
          <Card>
            <CardHeader className="border-b border-slate-200/80 px-5 py-3">
              <CardTitle className="flex items-center gap-2 text-[15px]">
                <Paperclip
                  className="h-4 w-4 text-slate-400"
                  strokeWidth={1.65}
                />
                <span>Tệp đính kèm</span>
                <span className="font-mono text-xs font-normal text-slate-400 tabular-nums">
                  {contract.attachments.length}
                </span>
              </CardTitle>
            </CardHeader>
            <CardContent className="space-y-3 p-5">
              {downloadError && (
                <Alert variant="danger">{downloadError}</Alert>
              )}

              {contract.attachments.length === 0 ? (
                <div className="rounded-lg border border-dashed border-slate-200 bg-[#F8FAFC] p-6 text-center text-xs text-slate-500">
                  Chưa có tệp đính kèm nào cho hợp đồng này
                </div>
              ) : (
                <ul className="divide-y divide-slate-200/70 rounded-lg border border-slate-200/80">
                  {contract.attachments.map((att) => (
                    <li
                      key={att.id}
                      className="flex flex-col gap-2.5 px-4 py-3 sm:flex-row sm:items-center sm:justify-between"
                    >
                      <div className="flex min-w-0 items-start gap-2.5">
                        <div className="flex h-8 w-8 shrink-0 items-center justify-center rounded-md border border-slate-200/80 bg-slate-50 text-slate-500">
                          <FileText className="h-4 w-4" strokeWidth={1.65} />
                        </div>
                        <div className="min-w-0">
                          <div className="truncate text-xs font-medium text-slate-900">
                            {att.fileName}
                          </div>
                          <div className="mt-0.5 text-[11px] text-slate-500 tabular-nums">
                            {formatFileSize(att.fileSize)} · Tải lên bởi{' '}
                            {att.uploadedBy} lúc {formatDateTimeVN(att.uploadedAt)}
                          </div>
                        </div>
                      </div>

                      <Button
                        variant="secondary"
                        size="sm"
                        disabled={downloadingId === att.id}
                        onClick={() => void handleDownload(att.id, att.fileName)}
                        className="shrink-0"
                      >
                        {downloadingId === att.id ? (
                          <Loader2 className="h-3.5 w-3.5 animate-spin" />
                        ) : (
                          <Download className="h-3.5 w-3.5" />
                        )}
                        <span>Tải xuống</span>
                      </Button>
                    </li>
                  ))}
                </ul>
              )}
            </CardContent>
          </Card>
        </div>

        {/* Cột phụ (4/12 sticky bên dưới Header 56px) */}
        <div className="space-y-4 lg:sticky lg:top-20 lg:col-span-4">
          {/* Thẻ Tác vụ hồ sơ theo trạng thái & ngữ cảnh người duyệt */}
          <Card>
            <CardHeader className="border-b border-[#E2E8F0] px-5 py-3.5">
              <CardTitle className="text-sm">Thao tác hồ sơ</CardTitle>
            </CardHeader>
            <CardContent className="space-y-3 p-4">
              {/* Trường hợp 1: Draft hoặc RevisionRequested cho Sales / Admin */}
              {canManageContracts && isEditable && (
                <>
                  {contract.status === 'RevisionRequested' &&
                    latestRevisionStep?.comment && (
                      <div className="rounded-lg border border-amber-200 bg-amber-50/70 p-3 text-xs text-amber-900">
                        <div className="font-semibold">
                          Nội dung cần chỉnh sửa ({latestRevisionStep.actedByName})
                        </div>
                        <p className="mt-1 leading-relaxed">
                          {latestRevisionStep.comment}
                        </p>
                      </div>
                    )}

                  {!hasAttachments && (
                    <div
                      className="flex items-start gap-2 rounded-lg border border-amber-200 bg-amber-50/70 p-3 text-xs text-amber-800"
                      data-testid="hint-attachment-required"
                    >
                      <AlertTriangle className="mt-0.5 h-4 w-4 shrink-0 text-[#D97706]" />
                      <span className="leading-relaxed">
                        Cần tải lên ít nhất 1 tệp đính kèm trước khi gửi duyệt.
                      </span>
                    </div>
                  )}

                  <Button
                    className="w-full"
                    disabled={!hasAttachments}
                    onClick={() => setSubmitModalOpen(true)}
                    data-testid="btn-submit-contract"
                  >
                    <Send className="h-4 w-4" />
                    <span>Gửi duyệt hợp đồng</span>
                  </Button>

                  <Button
                    variant="secondary"
                    className="w-full"
                    onClick={() => navigate(`/contracts/${contract.id}/edit`)}
                    data-testid="btn-edit-contract"
                  >
                    <Edit3 className="h-4 w-4" />
                    <span>Chỉnh sửa hợp đồng</span>
                  </Button>

                  {canDeleteDraft && (
                    <Button
                      variant="secondary"
                      className="w-full border-rose-200 text-rose-700 hover:bg-rose-50 hover:text-rose-800"
                      onClick={() => {
                        setDeleteError(null);
                        setDeleteModalOpen(true);
                      }}
                      data-testid="btn-delete-draft-contract"
                    >
                      <Trash2 className="h-4 w-4" />
                      <span>Xóa bản nháp</span>
                    </Button>
                  )}
                </>
              )}

              {/* Trường hợp 2: Đang trong luồng phê duyệt (Submitted / UnderReview) */}
              {isInApprovalFlow &&
                activeRound &&
                activeStep &&
                activeStep.canCurrentUserAct && (
                  <div
                    className="space-y-2.5"
                    data-testid="approval-action-cluster"
                  >
                    <div className="rounded-lg border border-blue-200/80 bg-blue-50/60 p-3 text-xs text-slate-700">
                      Hồ sơ đang chờ bạn xử lý tại{' '}
                      <strong className="font-semibold text-slate-900">
                        Bước {activeStep.stepOrder} — {activeStep.stepName}
                      </strong>
                      .
                    </div>

                    <Button
                      className="w-full bg-[#16A34A] hover:bg-emerald-700"
                      onClick={() =>
                        setDecisionModal({
                          decision: 'Approve',
                          instanceId: activeRound.workflowInstanceId,
                          instanceVersion: activeRound.instanceVersion,
                          stepId: activeStep.stepInstanceId,
                          stepOrder: activeStep.stepOrder,
                          stepName: activeStep.stepName,
                        })
                      }
                      data-testid="btn-approve-step"
                    >
                      <CheckCircle2 className="h-4 w-4" />
                      <span>Phê duyệt</span>
                    </Button>

                    <Button
                      variant="secondary"
                      className="w-full border-amber-300 text-amber-800 hover:bg-amber-50 hover:text-amber-900"
                      onClick={() =>
                        setDecisionModal({
                          decision: 'RequestRevision',
                          instanceId: activeRound.workflowInstanceId,
                          instanceVersion: activeRound.instanceVersion,
                          stepId: activeStep.stepInstanceId,
                          stepOrder: activeStep.stepOrder,
                          stepName: activeStep.stepName,
                        })
                      }
                      data-testid="btn-request-revision-step"
                    >
                      <RotateCcw className="h-4 w-4" />
                      <span>Yêu cầu chỉnh sửa</span>
                    </Button>

                    <Button
                      variant="secondary"
                      className="w-full border-red-300 text-[#DC2626] hover:bg-red-50 hover:text-red-700"
                      onClick={() =>
                        setDecisionModal({
                          decision: 'Reject',
                          instanceId: activeRound.workflowInstanceId,
                          instanceVersion: activeRound.instanceVersion,
                          stepId: activeStep.stepInstanceId,
                          stepOrder: activeStep.stepOrder,
                          stepName: activeStep.stepName,
                        })
                      }
                      data-testid="btn-reject-step"
                    >
                      <XCircle className="h-4 w-4" />
                      <span>Từ chối</span>
                    </Button>
                  </div>
                )}

              {/* Đang duyệt nhưng người đăng nhập KHÔNG phải Assignee của bước hiện tại */}
              {isInApprovalFlow &&
                (!activeStep || !activeStep.canCurrentUserAct) && (
                  <div
                    className="rounded-lg border border-slate-200/90 bg-[#F8FAFC] p-3 text-xs text-slate-600"
                    data-testid="approval-waiting-other-assignee"
                  >
                    <div className="flex items-start gap-2">
                      <Clock className="mt-0.5 h-4 w-4 shrink-0 text-[#D97706]" />
                      <div className="leading-relaxed">
                        {activeStep ? (
                          <span>
                            Đang chờ{' '}
                            <strong className="font-semibold text-slate-900">
                              {activeStep.assigneeName}
                            </strong>{' '}
                            xử lý tại{' '}
                            <strong className="font-medium text-slate-800">
                              Bước {activeStep.stepOrder} —{' '}
                              {activeStep.stepName}
                            </strong>
                            .
                          </span>
                        ) : (
                          <span>
                            Hồ sơ đang trong luồng thẩm định và phê duyệt nội
                            bộ.
                          </span>
                        )}
                      </div>
                    </div>
                  </div>
                )}

              {/* Trường hợp 3: Đã từ chối (Rejected) */}
              {isRejected && (
                <div className="space-y-3">
                  <div className="rounded-lg border border-red-200 bg-red-50/70 p-3 text-xs text-red-800">
                    <div className="flex items-center gap-1.5 font-semibold">
                      <XCircle className="h-4 w-4 shrink-0" />
                      <span>Hồ sơ đã bị từ chối phê duyệt</span>
                    </div>
                    {latestRejectedStep?.comment && (
                      <p className="mt-1.5 leading-relaxed text-red-900">
                        Lý do ({latestRejectedStep.actedByName}):{' '}
                        {latestRejectedStep.comment}
                      </p>
                    )}
                    <p className="mt-1.5 text-[11px] text-red-700">
                      Hợp đồng bị từ chối không thể chỉnh sửa hoặc gửi duyệt lại
                      trực tiếp.
                    </p>
                  </div>

                  {canManageContracts && (
                    <Button
                      variant="secondary"
                      className="w-full"
                      disabled={cloning}
                      onClick={() => void handleCloneContract()}
                      data-testid="btn-clone-rejected-contract"
                    >
                      {cloning ? (
                        <Loader2 className="h-4 w-4 animate-spin" />
                      ) : (
                        <Copy className="h-4 w-4" />
                      )}
                      <span>Tạo bản nháp mới từ hợp đồng này</span>
                    </Button>
                  )}
                </div>
              )}

              {/* Trường hợp 4: Đã phê duyệt / Đang hiệu lực */}
              {isApproved && (
                <div className="rounded-lg border border-emerald-200 bg-emerald-50/70 p-3 text-xs text-emerald-900">
                  <div className="flex items-center gap-1.5 font-semibold text-emerald-800">
                    <CheckCircle2 className="h-4 w-4 shrink-0 text-[#16A34A]" />
                    <span>
                      {contract.status === 'Active'
                        ? 'Hợp đồng đang có hiệu lực'
                        : 'Đã hoàn tất phê duyệt nội bộ'}
                    </span>
                  </div>
                  {finalApprovedStep && (
                    <div className="mt-1.5 text-[11px] text-emerald-800">
                      Phê duyệt bởi{' '}
                      <strong>
                        {finalApprovedStep.actedByName ||
                          finalApprovedStep.assigneeName}
                      </strong>
                      {finalApprovedStep.actedAt
                        ? ` lúc ${formatDateTimeVN(finalApprovedStep.actedAt)}`
                        : ''}
                      .
                    </div>
                  )}
                </div>
              )}

              {/* Trường hợp 5: Trạng thái khóa khác hoặc vai trò chỉ xem */}
              {!isInApprovalFlow &&
                !isRejected &&
                !isApproved &&
                !(canManageContracts && isEditable) && (
                  <div className="rounded-lg border border-[#E2E8F0] bg-[#F8FAFC] p-3 text-xs text-slate-600">
                    <div className="flex items-start gap-2">
                      <Lock className="mt-0.5 h-4 w-4 shrink-0 text-slate-400" />
                      <div className="leading-relaxed">
                        {!canManageContracts ? (
                          <span>
                            Tài khoản hiện tại chỉ có quyền xem thông tin và tải
                            tệp đính kèm hợp đồng.
                          </span>
                        ) : (
                          <span>
                            Hợp đồng đang ở trạng thái{' '}
                            <strong>
                              {getContractStatusLabel(contract.status)}
                            </strong>
                            .
                          </span>
                        )}
                      </div>
                    </div>
                  </div>
                )}
            </CardContent>
          </Card>

          {/* Thẻ Lịch sử cập nhật */}
          <Card>
            <CardHeader className="border-b border-[#E2E8F0] px-5 py-3.5">
              <CardTitle className="text-sm">Lịch sử cập nhật</CardTitle>
            </CardHeader>
            <CardContent className="space-y-3 p-4 text-xs">
              <div className="space-y-1">
                <div className="flex items-center gap-1.5 text-[11px] text-slate-500">
                  <UserIcon className="h-3.5 w-3.5" />
                  <span>Người khởi tạo</span>
                </div>
                <div className="font-semibold text-slate-900">
                  {contract.createdBy}
                </div>
                <div className="flex items-center gap-1 font-mono text-[11px] text-slate-500 tabular-nums">
                  <Clock className="h-3 w-3" />
                  <span>{formatDateTimeVN(contract.createdAt)}</span>
                </div>
              </div>

              <div className="h-px bg-[#E2E8F0]" />

              <div className="space-y-1">
                <div className="flex items-center gap-1.5 text-[11px] text-slate-500">
                  <UserIcon className="h-3.5 w-3.5" />
                  <span>Cập nhật gần nhất</span>
                </div>
                <div className="font-semibold text-slate-900">
                  {contract.updatedBy || contract.createdBy}
                </div>
                <div className="flex items-center gap-1 font-mono text-[11px] text-slate-500 tabular-nums">
                  <Clock className="h-3 w-3" />
                  <span>
                    {formatDateTimeVN(contract.updatedAt || contract.createdAt)}
                  </span>
                </div>
              </div>
            </CardContent>
          </Card>
        </div>
      </div>

      {/* Modal Gửi duyệt Hợp đồng */}
      <SubmitContractModal
        open={submitModalOpen}
        contractId={contract.id}
        contractCode={contract.contractCode}
        contractName={contract.contractName}
        onClose={() => setSubmitModalOpen(false)}
        onSubmitted={(res) => {
          setSubmitModalOpen(false);
          showToast(
            'success',
            `Đã gửi duyệt hợp đồng ${res.contractCode}. Hồ sơ đang chờ xử lý tại Bước 1.`
          );
          reloadAll();
        }}
      />

      {/* Modal Phê duyệt / Từ chối / Yêu cầu chỉnh sửa */}
      {decisionModal && (
        <ApprovalDecisionModal
          open={Boolean(decisionModal)}
          decision={decisionModal.decision}
          instanceId={decisionModal.instanceId}
          stepInstanceId={decisionModal.stepId}
          stepOrder={decisionModal.stepOrder}
          stepName={decisionModal.stepName}
          documentCode={contract.contractCode}
          documentTitle={contract.contractName}
          customerName={contract.customerName}
          documentValue={contract.contractValue}
          expectedVersion={decisionModal.instanceVersion}
          onClose={() => setDecisionModal(null)}
          onConflictReload={reloadAll}
          onSuccess={(result) => {
            const label =
              decisionModal.decision === 'Approve'
                ? 'phê duyệt'
                : decisionModal.decision === 'Reject'
                ? 'từ chối'
                : 'gửi yêu cầu chỉnh sửa';
            setDecisionModal(null);
            showToast(
              'success',
              `Đã ${label} hợp đồng ${contract.contractCode}. Trạng thái hiện tại: ${getContractStatusLabel(
                result.documentStatus
              )}.`
            );
            reloadAll();
          }}
        />
      )}

      {/* Modal Xác nhận Xóa bản nháp */}
      {deleteModalOpen && (
        <div
          role="dialog"
          aria-modal="true"
          aria-labelledby="delete-contract-dialog-title"
          className="fixed inset-0 z-50 flex items-center justify-center bg-slate-900/50 p-4 backdrop-blur-[1px]"
        >
          <div className="flex max-h-[90vh] w-full max-w-md flex-col overflow-hidden rounded-xl border border-[#E2E8F0] bg-white shadow-xl">
            <div className="flex shrink-0 items-start gap-3.5 px-6 pt-5 pb-3">
              <div className="flex h-10 w-10 shrink-0 items-center justify-center rounded-full bg-rose-50 text-[#DC2626]">
                <Trash2 className="h-5 w-5" />
              </div>
              <div className="min-w-0 flex-1">
                <h2
                  id="delete-contract-dialog-title"
                  className="text-base font-semibold text-slate-900"
                >
                  Xác nhận xóa hợp đồng bản nháp
                </h2>
                <p className="mt-1.5 text-xs leading-relaxed text-slate-600">
                  Hợp đồng{' '}
                  <strong className="font-mono text-slate-900">
                    {contract.contractCode}
                  </strong>{' '}
                  cùng toàn bộ tệp đính kèm sẽ bị xóa vĩnh viễn và được ghi nhận
                  vào nhật ký hệ thống. Thao tác này không thể hoàn tác.
                </p>
              </div>
            </div>

            {deleteError && (
              <div className="px-6 pb-2">
                <Alert variant="danger">{deleteError}</Alert>
              </div>
            )}

            <div className="flex shrink-0 items-center justify-end gap-2.5 border-t border-slate-200/80 bg-[#F8FAFC] px-6 py-3.5">
              <Button
                variant="secondary"
                disabled={deletingDraft}
                onClick={() => setDeleteModalOpen(false)}
              >
                Hủy
              </Button>
              <Button
                variant="danger"
                disabled={deletingDraft}
                onClick={() => void handleConfirmDeleteDraft()}
                data-testid="btn-confirm-delete-draft"
              >
                {deletingDraft && <Loader2 className="h-4 w-4 animate-spin" />}
                <span>Xóa vĩnh viễn</span>
              </Button>
            </div>
          </div>
        </div>
      )}
    </div>
  );
};

function useParamsSafe(): { id?: string } {
  return useParams<{ id: string }>();
}
