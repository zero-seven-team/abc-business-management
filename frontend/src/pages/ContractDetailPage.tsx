import React, { useCallback, useEffect, useMemo, useState } from 'react';
import { useNavigate, useParams } from 'react-router-dom';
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
  GitBranch,
  Loader2,
  Lock,
  MessageSquareText,
  Paperclip,
  RotateCcw,
  Send,
  User as UserIcon,
  UserCheck,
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
  type BadgeProps,
} from '@/components/ui/badge';
import { Alert } from '@/components/ui/alert';
import { SubmitContractModal } from '@/components/approvals/SubmitContractModal';
import { ApprovalDecisionModal } from '@/components/approvals/ApprovalDecisionModal';
import { useAuth } from '@/context/AuthContext';
import {
  cloneContract,
  downloadContractAttachment,
  getContractById,
} from '@/services/contractService';
import { getWorkflowInstancesByDocument } from '@/services/approvalService';
import { extractProblemDetails } from '@/services/apiClient';
import {
  isContractEditableStatus,
  type ContractDetail,
} from '@/types/contract';
import { getRoleMetadata } from '@/types/auth';
import {
  getWorkflowInstanceStatusLabel,
  getWorkflowStepStatusLabel,
  type WorkflowDecision,
  type WorkflowInstance,
} from '@/types/workflow';
import { formatFileSize } from '@/lib/contractSchema';
import {
  cn,
  formatCurrencyVND,
  formatDateTimeVN,
  formatDateVN,
} from '@/lib/utils';

function getStepBadgeVariant(status: string): BadgeProps['variant'] {
  switch (status) {
    case 'InProgress':
      return 'Submitted';
    case 'Approved':
      return 'Approved';
    case 'Rejected':
      return 'Rejected';
    case 'RevisionRequested':
      return 'RevisionRequested';
    case 'Skipped':
      return 'Inactive';
    default:
      return 'Draft';
  }
}

function getInstanceBadgeVariant(status: string): BadgeProps['variant'] {
  switch (status) {
    case 'InProgress':
      return 'UnderReview';
    case 'Approved':
      return 'Approved';
    case 'Rejected':
      return 'Rejected';
    case 'RevisionRequested':
      return 'RevisionRequested';
    default:
      return 'Inactive';
  }
}

export const ContractDetailPage: React.FC = () => {
  const { id } = useParams<{ id: string }>();
  const navigate = useNavigate();
  const { hasRole } = useAuth();
  const canManageContracts = hasRole('Sales', 'Admin');

  const [contract, setContract] = useState<ContractDetail | null>(null);
  const [instances, setInstances] = useState<WorkflowInstance[]>([]);
  const [selectedInstanceId, setSelectedInstanceId] = useState<string>('');

  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [downloadingId, setDownloadingId] = useState<string | null>(null);
  const [downloadError, setDownloadError] = useState<string | null>(null);

  const [submitModalOpen, setSubmitModalOpen] = useState(false);
  const [cloning, setCloning] = useState(false);
  const [actionToast, setActionToast] = useState<{
    variant: 'success' | 'danger';
    message: string;
  } | null>(null);

  const [decisionModal, setDecisionModal] = useState<{
    decision: WorkflowDecision;
    instance: WorkflowInstance;
    stepId: string;
    stepOrder: number;
    stepName: string;
  } | null>(null);

  const loadContractAndWorkflows = useCallback(
    async (signal?: AbortSignal) => {
      if (!id) {
        setError('Không xác định được mã định danh hợp đồng.');
        setLoading(false);
        return;
      }

      setLoading(true);
      setError(null);
      try {
        const [contractData, workflowData] = await Promise.all([
          getContractById(id, signal),
          getWorkflowInstancesByDocument('CONTRACT', id, signal).catch(
            () => [] as WorkflowInstance[]
          ),
        ]);
        setContract(contractData);
        setInstances(workflowData);
        setSelectedInstanceId(workflowData[0]?.id ?? '');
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
    void loadContractAndWorkflows(controller.signal);
    return () => controller.abort();
  }, [loadContractAndWorkflows]);

  const showToast = (variant: 'success' | 'danger', message: string) => {
    setActionToast({ variant, message });
    window.setTimeout(() => {
      setActionToast((curr) => (curr?.message === message ? null : curr));
    }, 6000);
  };

  const latestInstance = instances[0] ?? null;

  const displayedInstance = useMemo(
    () =>
      instances.find((inst) => inst.id === selectedInstanceId) ??
      latestInstance,
    [instances, selectedInstanceId, latestInstance]
  );

  const activeStep = useMemo(() => {
    if (!latestInstance || latestInstance.status !== 'InProgress') return null;
    return (
      latestInstance.steps.find(
        (s) =>
          s.status === 'InProgress' &&
          s.stepOrder === latestInstance.currentStepOrder
      ) ?? null
    );
  }, [latestInstance]);

  const latestRevisionStep = useMemo(() => {
    if (!latestInstance || latestInstance.status !== 'RevisionRequested') {
      return null;
    }
    return (
      latestInstance.steps.find((s) => s.status === 'RevisionRequested') ?? null
    );
  }, [latestInstance]);

  const latestRejectedStep = useMemo(() => {
    if (!latestInstance || latestInstance.status !== 'Rejected') return null;
    return latestInstance.steps.find((s) => s.status === 'Rejected') ?? null;
  }, [latestInstance]);

  const finalApprovedStep = useMemo(() => {
    if (!latestInstance || latestInstance.status !== 'Approved') return null;
    const approvedSteps = latestInstance.steps.filter(
      (s) => s.status === 'Approved'
    );
    return approvedSteps[approvedSteps.length - 1] ?? null;
  }, [latestInstance]);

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
                      <span className="font-mono text-[#1D4ED8]">
                        {contract.customerCode}
                      </span>{' '}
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
                <div className="mt-1 font-mono text-base font-semibold text-slate-900 tabular-nums">
                  {formatCurrencyVND(contract.contractValue)}{' '}
                  <span className="font-sans text-xs font-normal text-slate-500">
                    {contract.currency || 'VND'}
                  </span>
                </div>
              </div>
            </CardContent>
          </Card>

          {/* Tiến độ & Lịch sử Phê duyệt */}
          {instances.length > 0 && displayedInstance && (
            <Card data-testid="contract-approval-timeline-card">
              <CardHeader className="flex flex-col gap-2.5 border-b border-slate-200/80 px-5 py-3 sm:flex-row sm:items-center sm:justify-between">
                <CardTitle className="flex items-center gap-2 text-[15px]">
                  <GitBranch
                    className="h-4 w-4 text-[#1D4ED8]"
                    strokeWidth={1.65}
                  />
                  <span>Tiến độ &amp; Lịch sử phê duyệt</span>
                  <Badge variant={getInstanceBadgeVariant(displayedInstance.status)}>
                    {getWorkflowInstanceStatusLabel(displayedInstance.status)}
                  </Badge>
                </CardTitle>

                {instances.length > 1 && (
                  <div className="flex flex-wrap items-center gap-1 rounded-lg border border-slate-200/80 bg-slate-100/80 p-0.5">
                    {instances.map((inst, idx) => {
                      const roundNumber = instances.length - idx;
                      const isCurrent = inst.id === displayedInstance.id;
                      return (
                        <button
                          key={inst.id}
                          type="button"
                          onClick={() => setSelectedInstanceId(inst.id)}
                          className={cn(
                            'cursor-pointer rounded-md px-2.5 py-1 text-[11px] font-medium whitespace-nowrap transition-colors',
                            isCurrent
                              ? 'bg-white text-slate-900 shadow-[0_1px_2px_rgba(15,23,42,0.06)]'
                              : 'text-slate-600 hover:text-slate-900'
                          )}
                        >
                          Vòng {roundNumber}
                          {idx === 0 ? ' (Mới nhất)' : ''}
                        </button>
                      );
                    })}
                  </div>
                )}
              </CardHeader>

              <CardContent className="space-y-3 p-5 text-xs">
                <div className="flex flex-wrap items-center justify-between gap-2 text-[11px] text-slate-500">
                  <span>
                    Người trình duyệt:{' '}
                    <strong className="font-medium text-slate-800">
                      {displayedInstance.submittedByName}
                    </strong>
                  </span>
                  <span className="font-mono tabular-nums">
                    Gửi lúc {formatDateTimeVN(displayedInstance.submittedAt)}
                    {displayedInstance.completedAt
                      ? ` · Kết thúc ${formatDateTimeVN(
                          displayedInstance.completedAt
                        )}`
                      : ''}
                  </span>
                </div>

                <ol className="space-y-2.5">
                  {displayedInstance.steps.map((step) => {
                    const roleMeta = getRoleMetadata(step.requiredRole);
                    const isActive = step.status === 'InProgress';
                    return (
                      <li
                        key={step.id}
                        data-testid={`workflow-step-item-${step.stepOrder}`}
                        className={cn(
                          'rounded-lg border px-4 py-3 transition-colors',
                          isActive
                            ? 'border-amber-200 bg-amber-50/40'
                            : 'border-slate-200/80 bg-[#F8FAFC]'
                        )}
                      >
                        <div className="flex flex-col gap-2 sm:flex-row sm:items-start sm:justify-between">
                          <div className="flex min-w-0 items-start gap-2.5">
                            <span
                              className={cn(
                                'mt-0.5 flex h-6 w-6 shrink-0 items-center justify-center rounded-full font-mono text-xs font-semibold',
                                step.status === 'Approved'
                                  ? 'bg-emerald-100 text-emerald-800'
                                  : step.status === 'Rejected'
                                  ? 'bg-red-100 text-red-700'
                                  : step.status === 'RevisionRequested'
                                  ? 'bg-rose-100 text-rose-700'
                                  : isActive
                                  ? 'bg-amber-100 text-amber-800'
                                  : 'bg-slate-200/80 text-slate-600'
                              )}
                            >
                              {step.stepOrder}
                            </span>

                            <div className="min-w-0 space-y-1">
                              <div className="flex flex-wrap items-center gap-2">
                                <span className="font-medium text-slate-900">
                                  {step.stepName}
                                </span>
                                <span
                                  className={cn(
                                    'rounded px-1.5 py-0.5 text-[10.5px] font-medium',
                                    roleMeta.badgeClass
                                  )}
                                >
                                  {roleMeta.label}
                                </span>
                              </div>
                              <div className="flex flex-wrap items-center gap-x-3 gap-y-1 text-[11px] text-slate-600">
                                <span className="inline-flex items-center gap-1">
                                  <UserCheck className="h-3 w-3 text-slate-400" />
                                  <span>Phân công: {step.assigneeName}</span>
                                </span>
                                {step.actedAt && (
                                  <span className="font-mono text-slate-500 tabular-nums">
                                    Xử lý lúc {formatDateTimeVN(step.actedAt)}
                                  </span>
                                )}
                              </div>
                            </div>
                          </div>

                          <Badge
                            variant={getStepBadgeVariant(step.status)}
                            className="shrink-0"
                          >
                            {getWorkflowStepStatusLabel(step.status)}
                          </Badge>
                        </div>

                        {step.comment && (
                          <div className="mt-2.5 flex items-start gap-2 rounded-md border border-slate-200/80 bg-white px-3 py-2 text-[11.5px] text-slate-700">
                            <MessageSquareText className="mt-0.5 h-3.5 w-3.5 shrink-0 text-slate-400" />
                            <div className="min-w-0 leading-relaxed">
                              <span className="font-medium text-slate-900">
                                {step.actedByName || step.assigneeName}:
                              </span>{' '}
                              {step.comment}
                            </div>
                          </div>
                        )}
                      </li>
                    );
                  })}
                </ol>
              </CardContent>
            </Card>
          )}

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

        {/* Cột phụ (4/12 sticky) */}
        <div className="space-y-4 lg:sticky lg:top-6 lg:col-span-4">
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
                </>
              )}

              {/* Trường hợp 2: Đang trong luồng phê duyệt (Submitted / UnderReview) */}
              {isInApprovalFlow &&
                latestInstance &&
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
                          instance: latestInstance,
                          stepId: activeStep.id,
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
                          instance: latestInstance,
                          stepId: activeStep.id,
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
                          instance: latestInstance,
                          stepId: activeStep.id,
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
                    <span>Đã hoàn tất phê duyệt nội bộ</span>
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

              {/* Trường hợp 5: Không phải Sales/Admin xem bản nháp hoặc các trạng thái khóa khác */}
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

          {/* Thẻ Thông tin kiểm toán */}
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
          void loadContractAndWorkflows();
        }}
      />

      {/* Modal Phê duyệt / Từ chối / Yêu cầu chỉnh sửa */}
      {decisionModal && (
        <ApprovalDecisionModal
          open={Boolean(decisionModal)}
          decision={decisionModal.decision}
          instanceId={decisionModal.instance.id}
          stepInstanceId={decisionModal.stepId}
          stepOrder={decisionModal.stepOrder}
          stepName={decisionModal.stepName}
          documentCode={contract.contractCode}
          documentTitle={contract.contractName}
          expectedVersion={decisionModal.instance.version}
          onClose={() => setDecisionModal(null)}
          onConflictReload={() => void loadContractAndWorkflows()}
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
            void loadContractAndWorkflows();
          }}
        />
      )}
    </div>
  );
};
