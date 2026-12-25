import React, { useEffect, useState } from 'react';
import {
  AlertTriangle,
  CheckCircle2,
  Loader2,
  RotateCcw,
  X,
  XCircle,
} from 'lucide-react';
import { Button } from '@/components/ui/button';
import { Alert } from '@/components/ui/alert';
import { Label } from '@/components/ui/label';
import { Textarea } from '@/components/ui/textarea';
import {
  approveWorkflowStep,
  rejectWorkflowStep,
  requestRevisionWorkflowStep,
} from '@/services/approvalService';
import { extractProblemDetails } from '@/services/apiClient';
import {
  MAX_DECISION_COMMENT_LENGTH,
  MIN_DECISION_COMMENT_LENGTH,
  validateDecisionComment,
  type ApprovalActionResult,
  type WorkflowDecision,
} from '@/types/workflow';
import { formatCurrencyVND } from '@/lib/utils';

export interface ApprovalDecisionModalProps {
  open: boolean;
  decision: WorkflowDecision;
  instanceId: string;
  stepInstanceId: string;
  stepOrder: number;
  stepName: string;
  documentTypeCode?: string;
  documentCode: string;
  documentTitle: string;
  customerName?: string | null;
  documentValue?: number | null;
  valueSummaryLabel?: string | null;
  expectedVersion?: number;
  onClose: () => void;
  onSuccess: (result: ApprovalActionResult) => void;
  onConflictReload?: () => void;
}

export const ApprovalDecisionModal: React.FC<ApprovalDecisionModalProps> = ({
  open,
  decision,
  instanceId,
  stepInstanceId,
  stepOrder,
  stepName,
  documentTypeCode,
  documentCode,
  documentTitle,
  customerName,
  documentValue,
  valueSummaryLabel,
  expectedVersion,
  onClose,
  onSuccess,
  onConflictReload,
}) => {
  const [comment, setComment] = useState('');
  const [submitting, setSubmitting] = useState(false);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    if (open) {
      setComment('');
      setError(null);
      setSubmitting(false);
    }
  }, [open, decision, stepInstanceId]);

  if (!open) return null;

  const isReasonRequired =
    decision === 'Reject' || decision === 'RequestRevision';

  const isPriceList =
    documentTypeCode?.trim().toUpperCase() === 'PRICE_LIST';

  const config =
    decision === 'Approve'
      ? {
          title: 'Xác nhận phê duyệt hồ sơ',
          icon: <CheckCircle2 className="h-4.5 w-4.5 text-[#16A34A]" />,
          label: 'Nhận xét phê duyệt (tùy chọn)',
          placeholder:
            'Nhập ý kiến ghi nhận hoặc điều kiện lưu ý (nếu có)...',
          confirmLabel: 'Xác nhận phê duyệt',
          buttonVariant: 'default' as const,
          buttonClass: 'bg-[#16A34A] hover:bg-emerald-700',
          noticeVariant: null as 'warning' | 'danger' | null,
          noticeText: '',
        }
      : decision === 'RequestRevision'
      ? {
          title: 'Yêu cầu chỉnh sửa hồ sơ',
          icon: <RotateCcw className="h-4.5 w-4.5 text-[#D97706]" />,
          label: 'Nội dung yêu cầu chỉnh sửa',
          placeholder: isPriceList
            ? 'Nêu rõ đơn giá hoặc hạng mục dịch vụ cần Phòng Kinh doanh cập nhật...'
            : 'Nêu rõ các điều khoản hoặc tệp đính kèm cần Phòng Kinh doanh bổ sung, điều chỉnh...',
          confirmLabel: 'Gửi yêu cầu chỉnh sửa',
          buttonVariant: 'default' as const,
          buttonClass: 'bg-[#D97706] hover:bg-amber-700',
          noticeVariant: 'warning' as const,
          noticeText:
            'Hồ sơ sẽ trả về trạng thái Yêu cầu chỉnh sửa để Phòng Kinh doanh cập nhật và trình duyệt lại từ đầu.',
        }
      : {
          title: 'Từ chối phê duyệt hồ sơ',
          icon: <XCircle className="h-4.5 w-4.5 text-[#DC2626]" />,
          label: 'Lý do từ chối',
          placeholder:
            'Ghi rõ căn cứ từ chối phê duyệt hồ sơ này (tối thiểu 5 ký tự)...',
          confirmLabel: 'Xác nhận từ chối',
          buttonVariant: 'danger' as const,
          buttonClass: '',
          noticeVariant: isPriceList ? ('warning' as const) : ('danger' as const),
          noticeText: isPriceList
            ? 'Bảng giá bị Từ chối sẽ kết thúc phiên duyệt hiện tại; Phòng Kinh doanh được phép chỉnh sửa lại đơn giá và gửi trình duyệt phiên mới.'
            : 'Hồ sơ sau khi bị Từ chối sẽ kết thúc quy trình và không thể chỉnh sửa hay gửi duyệt lại trực tiếp.',
        };

  const handleSubmit = async (event: React.FormEvent) => {
    event.preventDefault();
    const validationError = validateDecisionComment(decision, comment);
    if (validationError) {
      setError(validationError);
      return;
    }

    setSubmitting(true);
    setError(null);

    const payload = {
      comment: comment.trim() || null,
      expectedVersion: expectedVersion ?? null,
    };

    try {
      const result =
        decision === 'Approve'
          ? await approveWorkflowStep(instanceId, stepInstanceId, payload)
          : decision === 'Reject'
          ? await rejectWorkflowStep(instanceId, stepInstanceId, payload)
          : await requestRevisionWorkflowStep(
              instanceId,
              stepInstanceId,
              payload
            );

      onSuccess(result);
    } catch (err) {
      const problem = extractProblemDetails(err);
      setError(problem.detail || problem.title);
      if (
        problem.status === 409 &&
        (problem.errorCode === 'CONCURRENCY_CONFLICT' ||
          problem.errorCode === 'APPROVAL_STEP_NOT_ACTIONABLE')
      ) {
        onConflictReload?.();
      }
    } finally {
      setSubmitting(false);
    }
  };

  return (
    <div
      className="fixed inset-0 z-50 flex items-center justify-center bg-slate-900/45 p-4"
      role="dialog"
      aria-modal="true"
      aria-labelledby="approval-decision-modal-title"
    >
      <div className="flex max-h-[90vh] w-full max-w-lg flex-col overflow-hidden rounded-xl border border-slate-200 bg-white shadow-xl">
        <div className="flex shrink-0 items-center justify-between gap-2 border-b border-slate-200/80 px-5 py-3.5">
          <div className="flex items-center gap-2">
            {config.icon}
            <h2
              id="approval-decision-modal-title"
              className="text-base font-semibold text-slate-900"
            >
              {config.title}
            </h2>
          </div>
          <button
            type="button"
            onClick={onClose}
            disabled={submitting}
            aria-label="Đóng hộp thoại"
            className="cursor-pointer rounded-md p-1 text-slate-400 hover:bg-slate-100 hover:text-slate-700"
          >
            <X className="h-4 w-4" />
          </button>
        </div>

        <form onSubmit={handleSubmit} className="flex min-h-0 flex-1 flex-col">
          <div className="flex-1 space-y-4 overflow-y-auto px-5 py-4 text-xs">
            <div className="rounded-lg border border-slate-200/80 bg-[#F8FAFC] p-3">
              <div className="flex flex-wrap items-center gap-2">
                <span className="rounded bg-blue-50 px-1.5 py-0.5 font-mono text-[11px] font-medium text-[#1D4ED8]">
                  {documentCode}
                </span>
                <span className="text-[11px] text-slate-500">
                  Bước <span className="tabular-nums font-medium">{stepOrder}</span> · {stepName}
                </span>
              </div>
              <div className="mt-1 font-medium text-slate-900">
                {documentTitle}
              </div>
              {(customerName || documentValue != null || valueSummaryLabel) && (
                <div className="mt-1.5 flex flex-wrap items-center gap-x-4 gap-y-1 border-t border-slate-200/70 pt-1.5 text-[11px] text-slate-600">
                  {customerName && (
                    <span>
                      Khách hàng:{' '}
                      <strong className="font-medium text-slate-800">
                        {customerName}
                      </strong>
                    </span>
                  )}
                  {documentValue != null ? (
                    <span>
                      Giá trị:{' '}
                      <strong className="font-mono font-medium text-slate-900 tabular-nums">
                        {formatCurrencyVND(documentValue)}
                      </strong>
                    </span>
                  ) : valueSummaryLabel ? (
                    <span>
                      Quy mô:{' '}
                      <strong className="font-medium text-slate-900">
                        {valueSummaryLabel}
                      </strong>
                    </span>
                  ) : null}
                </div>
              )}
            </div>

            {config.noticeVariant && (
              <Alert variant={config.noticeVariant}>
                <div className="flex items-start gap-2">
                  <AlertTriangle className="mt-0.5 h-4 w-4 shrink-0" />
                  <span>{config.noticeText}</span>
                </div>
              </Alert>
            )}

            {error && <Alert variant="danger">{error}</Alert>}

            <div className="space-y-1.5">
              <div className="flex items-center justify-between">
                <Label htmlFor="approval-decision-comment">
                  {config.label}{' '}
                  {isReasonRequired && (
                    <span className="text-[#DC2626]">*</span>
                  )}
                </Label>
                <span className="font-mono text-[10.5px] text-slate-400 tabular-nums">
                  {comment.trim().length}/{MAX_DECISION_COMMENT_LENGTH}
                </span>
              </div>
              <Textarea
                id="approval-decision-comment"
                rows={4}
                maxLength={MAX_DECISION_COMMENT_LENGTH}
                value={comment}
                onChange={(e) => {
                  setComment(e.target.value);
                  if (error) setError(null);
                }}
                placeholder={config.placeholder}
                data-testid="input-approval-comment"
              />
              {isReasonRequired && (
                <p className="text-[11px] text-slate-500">
                  Bắt buộc nhập tối thiểu {MIN_DECISION_COMMENT_LENGTH} ký tự để
                  lưu vào lịch sử phê duyệt.
                </p>
              )}
            </div>
          </div>

          <div className="flex shrink-0 items-center justify-end gap-2.5 border-t border-slate-200/80 bg-[#F8FAFC] px-5 py-3">
            <Button variant="secondary" onClick={onClose} disabled={submitting}>
              Hủy
            </Button>
            <Button
              type="submit"
              variant={config.buttonVariant}
              disabled={submitting}
              className={config.buttonClass}
              data-testid="btn-confirm-approval-decision"
            >
              {submitting && <Loader2 className="h-4 w-4 animate-spin" />}
              <span>{config.confirmLabel}</span>
            </Button>
          </div>
        </form>
      </div>
    </div>
  );
};
