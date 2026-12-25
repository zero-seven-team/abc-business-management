import React, { useEffect, useMemo, useState } from 'react';
import axios from 'axios';
import {
  CheckCircle2,
  Clock,
  GitBranch,
  Loader2,
  MessageSquareText,
  RotateCcw,
  UserCheck,
  XCircle,
} from 'lucide-react';
import {
  Card,
  CardContent,
  CardHeader,
  CardTitle,
} from '@/components/ui/card';
import { Badge, type BadgeProps } from '@/components/ui/badge';
import { Alert } from '@/components/ui/alert';
import { getDocumentApprovalProgress } from '@/services/approvalService';
import { extractProblemDetails } from '@/services/apiClient';
import { getRoleMetadata } from '@/types/auth';
import {
  getWorkflowInstanceStatusLabel,
  getWorkflowStepStatusLabel,
  type ApprovalProgressStep,
  type ApprovalRoundDetail,
  type DocumentApprovalProgress,
} from '@/types/workflow';
import { cn, formatDateTimeVN } from '@/lib/utils';

export interface ApprovalProgressTimelineProps {
  documentTypeCode: string;
  documentId: string;
  refreshKey?: number;
  onProgressLoaded?: (progress: DocumentApprovalProgress) => void;
}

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

function getStepGroupLabel(step: ApprovalProgressStep): 'completed' | 'current' | 'remaining' {
  if (
    step.status === 'Approved' ||
    step.status === 'Rejected' ||
    step.status === 'RevisionRequested'
  ) {
    return 'completed';
  }
  if (step.status === 'InProgress') {
    return 'current';
  }
  return 'remaining';
}

export const ApprovalProgressTimeline: React.FC<
  ApprovalProgressTimelineProps
> = ({ documentTypeCode, documentId, refreshKey = 0, onProgressLoaded }) => {
  const [progress, setProgress] = useState<DocumentApprovalProgress | null>(
    null
  );
  const [selectedInstanceId, setSelectedInstanceId] = useState<string>('');
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    if (!documentId || !documentTypeCode) return;
    const controller = new AbortController();
    setLoading(true);
    setError(null);

    getDocumentApprovalProgress(documentTypeCode, documentId, controller.signal)
      .then((data) => {
        setProgress(data);
        setSelectedInstanceId(
          data.activeRound?.workflowInstanceId ??
            data.rounds[0]?.workflowInstanceId ??
            ''
        );
        onProgressLoaded?.(data);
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
  }, [documentTypeCode, documentId, refreshKey, onProgressLoaded]);

  const displayedRound: ApprovalRoundDetail | null = useMemo(() => {
    if (!progress || progress.rounds.length === 0) return null;
    return (
      progress.rounds.find(
        (r) => r.workflowInstanceId === selectedInstanceId
      ) ?? progress.rounds[0]
    );
  }, [progress, selectedInstanceId]);

  const displayedCurrentStep = useMemo(() => {
    if (!displayedRound || displayedRound.status !== 'InProgress') return null;
    return (
      displayedRound.steps.find(
        (s) =>
          s.status === 'InProgress' &&
          s.stepOrder === displayedRound.currentStepOrder
      ) ?? null
    );
  }, [displayedRound]);

  if (loading) {
    return (
      <Card data-testid="approval-progress-timeline-loading">
        <CardHeader className="border-b border-slate-200/80 px-5 py-3">
          <CardTitle className="flex items-center gap-2 text-[15px]">
            <GitBranch
              className="h-4 w-4 text-[#1D4ED8]"
              strokeWidth={1.65}
            />
            <span>Tiến độ phê duyệt</span>
          </CardTitle>
        </CardHeader>
        <CardContent className="flex items-center justify-center gap-2 py-8 text-xs text-slate-500">
          <Loader2 className="h-4 w-4 animate-spin text-[#1D4ED8]" />
          <span>Đang tải tiến độ phê duyệt…</span>
        </CardContent>
      </Card>
    );
  }

  if (error) {
    return (
      <Card data-testid="approval-progress-timeline-error">
        <CardHeader className="border-b border-slate-200/80 px-5 py-3">
          <CardTitle className="flex items-center gap-2 text-[15px]">
            <GitBranch
              className="h-4 w-4 text-[#1D4ED8]"
              strokeWidth={1.65}
            />
            <span>Tiến độ phê duyệt</span>
          </CardTitle>
        </CardHeader>
        <CardContent className="p-5">
          <Alert variant="danger">{error}</Alert>
        </CardContent>
      </Card>
    );
  }

  if (!progress || !progress.hasWorkflow || !displayedRound) {
    return (
      <Card data-testid="contract-approval-timeline-card">
        <CardHeader className="border-b border-slate-200/80 px-5 py-3">
          <CardTitle className="flex items-center gap-2 text-[15px]">
            <GitBranch
              className="h-4 w-4 text-slate-400"
              strokeWidth={1.65}
            />
            <span>Tiến độ phê duyệt</span>
          </CardTitle>
        </CardHeader>
        <CardContent className="p-5">
          <div className="rounded-lg border border-dashed border-slate-200 bg-[#F8FAFC] px-4 py-5 text-center text-xs text-slate-500">
            Hồ sơ đang ở bản nháp, chưa trình duyệt.
          </div>
        </CardContent>
      </Card>
    );
  }

  const completedCount = displayedRound.steps.filter(
    (s) => s.status === 'Approved'
  ).length;

  return (
    <Card data-testid="contract-approval-timeline-card">
      <CardHeader className="flex flex-col gap-2.5 border-b border-slate-200/80 px-5 py-3 sm:flex-row sm:items-center sm:justify-between">
        <CardTitle className="flex flex-wrap items-center gap-2 text-[15px]">
          <GitBranch className="h-4 w-4 text-[#1D4ED8]" strokeWidth={1.65} />
          <span>Tiến độ phê duyệt</span>
          <Badge variant={getInstanceBadgeVariant(displayedRound.status)}>
            {getWorkflowInstanceStatusLabel(displayedRound.status)}
          </Badge>
        </CardTitle>

        {progress.totalRounds > 1 && (
          <div className="flex flex-wrap items-center gap-1 rounded-lg border border-slate-200/80 bg-slate-100/80 p-0.5">
            {progress.rounds.map((round, idx) => {
              const isSelected =
                round.workflowInstanceId === displayedRound.workflowInstanceId;
              return (
                <button
                  key={round.workflowInstanceId}
                  type="button"
                  onClick={() => setSelectedInstanceId(round.workflowInstanceId)}
                  className={cn(
                    'cursor-pointer rounded-md px-2.5 py-1 text-[11px] font-medium whitespace-nowrap transition-colors',
                    isSelected
                      ? 'bg-white text-slate-900 shadow-[0_1px_2px_rgba(15,23,42,0.06)]'
                      : 'text-slate-600 hover:text-slate-900'
                  )}
                >
                  Vòng <span className="tabular-nums">{round.roundNumber}</span>
                  {' — '}
                  {getWorkflowInstanceStatusLabel(round.status)}
                  {idx === 0 ? '' : ''}
                </button>
              );
            })}
          </div>
        )}
      </CardHeader>

      <CardContent className="space-y-4 p-5 text-xs">
        {/* Thanh tóm tắt nhanh đầu timeline */}
        {displayedRound.status === 'InProgress' && displayedCurrentStep && (
          <div
            data-testid="approval-timeline-active-banner"
            className="flex flex-wrap items-center justify-between gap-2 rounded-lg border border-amber-200 bg-amber-50/80 px-3.5 py-2.5 text-amber-900"
          >
            <div className="flex items-center gap-2">
              <Clock className="h-4 w-4 shrink-0 text-[#D97706]" />
              <span>
                Đang chờ:{' '}
                <strong className="font-semibold">
                  {displayedCurrentStep.assigneeName}
                </strong>{' '}
                — Bước{' '}
                <span className="tabular-nums font-semibold">
                  {displayedCurrentStep.stepOrder}/{displayedRound.totalSteps}
                </span>{' '}
                ({displayedCurrentStep.stepName})
              </span>
            </div>
            <span className="text-[11px] font-medium text-amber-800 whitespace-nowrap tabular-nums">
              Đã hoàn thành {completedCount}/{displayedRound.totalSteps} bước
            </span>
          </div>
        )}

        {displayedRound.status === 'Approved' && (
          <div className="flex flex-wrap items-center justify-between gap-2 rounded-lg border border-emerald-200 bg-emerald-50/80 px-3.5 py-2.5 text-emerald-900">
            <div className="flex items-center gap-2">
              <CheckCircle2 className="h-4 w-4 shrink-0 text-[#16A34A]" />
              <span>
                Hồ sơ đã hoàn tất phê duyệt{' '}
                <strong className="tabular-nums">
                  {displayedRound.totalSteps}/{displayedRound.totalSteps}
                </strong>{' '}
                bước theo quy trình nội bộ.
              </span>
            </div>
            {displayedRound.completedAt && (
              <span className="text-[11px] text-emerald-800 whitespace-nowrap tabular-nums">
                Hoàn tất lúc {formatDateTimeVN(displayedRound.completedAt)}
              </span>
            )}
          </div>
        )}

        {displayedRound.status === 'RevisionRequested' && (
          <div className="flex items-center gap-2 rounded-lg border border-rose-200 bg-rose-50/75 px-3.5 py-2.5 text-rose-900">
            <RotateCcw className="h-4 w-4 shrink-0 text-rose-600" />
            <span>
              Vòng trình duyệt này đang ở trạng thái{' '}
              <strong>Yêu cầu chỉnh sửa</strong>. Vui lòng xem nhận xét chi tiết
              bên dưới.
            </span>
          </div>
        )}

        {displayedRound.status === 'Rejected' && (
          <div className="flex items-center gap-2 rounded-lg border border-red-200 bg-red-50/75 px-3.5 py-2.5 text-red-900">
            <XCircle className="h-4 w-4 shrink-0 text-[#DC2626]" />
            <span>
              Vòng trình duyệt này đã <strong>bị từ chối</strong> và kết thúc.
            </span>
          </div>
        )}

        {/* Thông tin người gửi & mốc thời gian */}
        <div className="flex flex-wrap items-center justify-between gap-2 text-[11px] text-slate-500">
          <span>
            Người trình duyệt:{' '}
            <strong className="font-medium text-slate-800">
              {displayedRound.submittedByName}
            </strong>
          </span>
          <span className="tabular-nums">
            Gửi lúc {formatDateTimeVN(displayedRound.submittedAt)}
            {displayedRound.completedAt
              ? ` · Kết thúc ${formatDateTimeVN(displayedRound.completedAt)}`
              : ''}
          </span>
        </div>

        {/* Trục thời gian dọc phân rõ 3 nhóm trạng thái */}
        <ol className="relative space-y-3 pl-1">
          {displayedRound.steps.map((step, index) => {
            const roleMeta = getRoleMetadata(step.requiredRole);
            const group = getStepGroupLabel(step);
            const isLast = index === displayedRound.steps.length - 1;

            return (
              <li
                key={step.stepInstanceId}
                data-testid={`workflow-step-item-${step.stepOrder}`}
                className="relative flex gap-3"
              >
                {/* Đường trục dọc kết nối các bước */}
                {!isLast && (
                  <span
                    aria-hidden="true"
                    className={cn(
                      'absolute left-[13px] top-7 bottom-[-12px] w-0.5',
                      step.status === 'Approved'
                        ? 'bg-emerald-200'
                        : 'bg-slate-200'
                    )}
                  />
                )}

                {/* Điểm nút trạng thái */}
                <div className="relative z-10 mt-1 shrink-0">
                  <span
                    className={cn(
                      'flex h-7 w-7 items-center justify-center rounded-full text-xs font-semibold tabular-nums',
                      step.status === 'Approved'
                        ? 'bg-[#16A34A] text-white'
                        : step.status === 'Rejected'
                        ? 'bg-[#DC2626] text-white'
                        : step.status === 'RevisionRequested'
                        ? 'bg-rose-600 text-white'
                        : group === 'current'
                        ? 'bg-[#D97706] text-white ring-4 ring-amber-100'
                        : 'border border-slate-300 bg-white text-slate-500'
                    )}
                  >
                    {step.status === 'Approved' ? (
                      <CheckCircle2 className="h-4 w-4" />
                    ) : step.status === 'Rejected' ? (
                      <XCircle className="h-4 w-4" />
                    ) : step.status === 'RevisionRequested' ? (
                      <RotateCcw className="h-3.5 w-3.5" />
                    ) : (
                      step.stepOrder
                    )}
                  </span>
                </div>

                {/* Thẻ nội dung bước */}
                <div
                  className={cn(
                    'min-w-0 flex-1 rounded-lg border px-4 py-3 transition-colors',
                    group === 'current'
                      ? 'border-amber-200 bg-amber-50/45'
                      : group === 'completed'
                      ? 'border-slate-200/80 bg-white'
                      : 'border-slate-200/70 bg-[#F8FAFC]'
                  )}
                >
                  <div className="flex flex-col gap-2 sm:flex-row sm:items-start sm:justify-between">
                    <div className="min-w-0 space-y-1">
                      <div className="flex flex-wrap items-center gap-2">
                        <span
                          className={cn(
                            'font-medium',
                            group === 'remaining'
                              ? 'text-slate-600'
                              : 'text-slate-900'
                          )}
                        >
                          Bước <span className="tabular-nums">{step.stepOrder}</span>
                          {' — '}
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
                          <span>
                            {group === 'completed' && step.actedByName
                              ? `Người xử lý: ${step.actedByName}`
                              : group === 'current'
                              ? `Đang giữ hồ sơ: ${step.assigneeName}`
                              : `Dự kiến xử lý: ${step.assigneeName}`}
                          </span>
                        </span>
                        {step.actedAt && (
                          <span className="text-slate-500 tabular-nums">
                            Lúc {formatDateTimeVN(step.actedAt)}
                          </span>
                        )}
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
                    <div className="mt-2.5 flex items-start gap-2 rounded-md border border-slate-200/80 bg-slate-50/80 px-3 py-2 text-[11.5px] text-slate-700">
                      <MessageSquareText className="mt-0.5 h-3.5 w-3.5 shrink-0 text-slate-400" />
                      <div className="min-w-0 leading-relaxed">
                        <span className="font-medium text-slate-900">
                          {step.actedByName || step.assigneeName}:
                        </span>{' '}
                        {step.comment}
                      </div>
                    </div>
                  )}
                </div>
              </li>
            );
          })}
        </ol>
      </CardContent>
    </Card>
  );
};
