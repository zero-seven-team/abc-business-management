import React, { useEffect, useMemo, useState } from 'react';
import axios from 'axios';
import { GitBranch, Loader2, Send, UserCheck, X } from 'lucide-react';
import { Button } from '@/components/ui/button';
import { Alert } from '@/components/ui/alert';
import { Label } from '@/components/ui/label';
import { Select } from '@/components/ui/select';
import { Textarea } from '@/components/ui/textarea';
import {
  getEligibleAssignees,
  getWorkflowDefinitions,
} from '@/services/workflowService';
import { notifyApprovalsUpdated } from '@/services/approvalService';
import { extractProblemDetails } from '@/services/apiClient';
import { getRoleMetadata, type UserRole } from '@/types/auth';
import {
  createIdempotencyKey,
  getDocumentTypeLabel,
  type StepAssigneeOverrideInput,
  type WorkflowAssigneeOption,
  type WorkflowDefinition,
} from '@/types/workflow';
import { cn } from '@/lib/utils';

export interface SubmitDocumentPayload {
  note?: string | null;
  stepAssignees: StepAssigneeOverrideInput[];
}

export interface SubmitDocumentModalProps<TResult = unknown> {
  open: boolean;
  documentTypeCode: string;
  documentId: string;
  documentCode: string;
  documentTitle: string;
  modalTitle?: string;
  onSubmitDocument: (
    payload: SubmitDocumentPayload,
    idempotencyKey: string
  ) => Promise<TResult>;
  onClose: () => void;
  onSubmitted: (result: TResult) => void;
}

export function SubmitDocumentModal<TResult = unknown>({
  open,
  documentTypeCode,
  documentId,
  documentCode,
  documentTitle,
  modalTitle,
  onSubmitDocument,
  onClose,
  onSubmitted,
}: SubmitDocumentModalProps<TResult>) {
  const [definition, setDefinition] = useState<WorkflowDefinition | null>(null);
  const [assignees, setAssignees] = useState<WorkflowAssigneeOption[]>([]);
  const [selectedByStep, setSelectedByStep] = useState<Record<number, string>>(
    {}
  );
  const [note, setNote] = useState('');
  const [idempotencyKey, setIdempotencyKey] = useState('');

  const [loading, setLoading] = useState(false);
  const [submitting, setSubmitting] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const docTypeLabel = getDocumentTypeLabel(documentTypeCode);

  useEffect(() => {
    if (!open) return;

    const controller = new AbortController();
    setLoading(true);
    setError(null);
    setNote('');
    setSubmitting(false);
    setIdempotencyKey(createIdempotencyKey());

    Promise.all([
      getWorkflowDefinitions(
        { documentTypeCode, activeOnly: true },
        controller.signal
      ),
      getEligibleAssignees(undefined, controller.signal),
    ])
      .then(([defs, assigneeList]) => {
        const activeDef = defs[0] ?? null;
        setDefinition(activeDef);
        setAssignees(assigneeList);

        if (activeDef) {
          const initialSelections: Record<number, string> = {};
          for (const step of activeDef.steps) {
            const hasValidDefault =
              Boolean(step.defaultAssigneeUserId) &&
              assigneeList.some(
                (a) =>
                  a.id === step.defaultAssigneeUserId &&
                  a.role === step.requiredRole
              );

            if (hasValidDefault && step.defaultAssigneeUserId) {
              initialSelections[step.stepOrder] = step.defaultAssigneeUserId;
            } else {
              const firstMatching = assigneeList.find(
                (a) => a.role === step.requiredRole
              );
              initialSelections[step.stepOrder] = firstMatching?.id ?? '';
            }
          }
          setSelectedByStep(initialSelections);
        }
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
  }, [open, documentTypeCode, documentId]);

  const assigneesByRole = useMemo(() => {
    const map = new Map<UserRole, WorkflowAssigneeOption[]>();
    for (const opt of assignees) {
      const existing = map.get(opt.role) ?? [];
      existing.push(opt);
      map.set(opt.role, existing);
    }
    return map;
  }, [assignees]);

  if (!open) return null;

  const handleSubmit = async (event: React.FormEvent) => {
    event.preventDefault();
    if (!definition || submitting) return;

    for (const step of definition.steps) {
      if (!selectedByStep[step.stepOrder]) {
        setError(
          `Vui lòng chọn người phê duyệt cho Bước ${step.stepOrder} (${step.stepName}).`
        );
        return;
      }
    }

    setSubmitting(true);
    setError(null);

    try {
      const stepAssignees = definition.steps.map((step) => ({
        stepOrder: step.stepOrder,
        assigneeUserId: selectedByStep[step.stepOrder],
      }));

      const result = await onSubmitDocument(
        {
          note: note.trim() || null,
          stepAssignees,
        },
        idempotencyKey
      );
      notifyApprovalsUpdated();
      onSubmitted(result);
    } catch (err) {
      const problem = extractProblemDetails(err);
      setError(problem.detail || problem.title);
    } finally {
      setSubmitting(false);
    }
  };

  return (
    <div
      className="fixed inset-0 z-50 flex items-center justify-center bg-slate-900/45 p-4"
      role="dialog"
      aria-modal="true"
      aria-labelledby="submit-document-modal-title"
    >
      <div className="flex max-h-[90vh] w-full max-w-xl flex-col overflow-hidden rounded-xl border border-slate-200 bg-white shadow-xl">
        <div className="flex items-center justify-between gap-2 border-b border-slate-200/80 px-5 py-3.5">
          <div className="flex items-center gap-2">
            <Send className="h-4 w-4 text-[#1D4ED8]" />
            <h2
              id="submit-document-modal-title"
              className="text-base font-semibold text-slate-900"
            >
              {modalTitle || `Gửi duyệt ${docTypeLabel.toLowerCase()}`}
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

        <form
          onSubmit={handleSubmit}
          className="flex flex-1 flex-col overflow-hidden"
        >
          <div className="flex-1 space-y-4 overflow-y-auto px-5 py-4 text-xs">
            <div className="rounded-lg border border-slate-200/80 bg-[#F8FAFC] p-3">
              <div className="font-mono text-[11px] font-medium text-[#1D4ED8]">
                {documentCode}
              </div>
              <div className="mt-0.5 font-medium text-slate-900">
                {documentTitle}
              </div>
            </div>

            {error && <Alert variant="danger">{error}</Alert>}

            {loading ? (
              <div className="flex items-center justify-center gap-2 py-8 text-xs text-slate-500">
                <Loader2 className="h-4 w-4 animate-spin text-[#1D4ED8]" />
                <span>Đang tải quy trình phê duyệt áp dụng…</span>
              </div>
            ) : !definition ? (
              <Alert variant="warning" title="Chưa có quy trình phê duyệt">
                Hệ thống chưa kích hoạt quy trình phê duyệt cho loại hồ sơ{' '}
                {docTypeLabel}. Vui lòng liên hệ Quản trị viên.
              </Alert>
            ) : (
              <>
                <div className="space-y-2.5">
                  <div className="flex items-center justify-between gap-2">
                    <div className="flex items-center gap-1.5 font-semibold text-slate-800">
                      <GitBranch className="h-3.5 w-3.5 text-[#1D4ED8]" />
                      <span>{definition.name}</span>
                    </div>
                    <span className="rounded bg-slate-100 px-1.5 py-0.5 font-mono text-[10.5px] text-slate-600">
                      v{definition.version} · {definition.steps.length} bước
                    </span>
                  </div>

                  <div className="space-y-2.5">
                    {definition.steps.map((step) => {
                      const roleMeta = getRoleMetadata(step.requiredRole);
                      const roleUsers =
                        assigneesByRole.get(step.requiredRole) ?? [];
                      return (
                        <div
                          key={step.id}
                          className="space-y-2 rounded-lg border border-slate-200/90 bg-[#F8FAFC] p-3"
                        >
                          <div className="flex flex-wrap items-center justify-between gap-2">
                            <div className="flex items-center gap-2">
                              <span className="flex h-5 w-5 items-center justify-center rounded-full bg-[#1D4ED8]/10 font-mono text-[11px] font-semibold text-[#1D4ED8]">
                                {step.stepOrder}
                              </span>
                              <span className="font-medium text-slate-900">
                                {step.stepName}
                              </span>
                            </div>
                            <span
                              className={cn(
                                'rounded px-1.5 py-0.5 text-[10.5px] font-medium',
                                roleMeta.badgeClass
                              )}
                            >
                              {roleMeta.label}
                            </span>
                          </div>

                          {step.allowReassign ? (
                            <div className="space-y-1">
                              <Label htmlFor={`submit-step-${step.stepOrder}`}>
                                Người phê duyệt bước {step.stepOrder}
                              </Label>
                              <Select
                                id={`submit-step-${step.stepOrder}`}
                                value={selectedByStep[step.stepOrder] ?? ''}
                                onChange={(e) =>
                                  setSelectedByStep((prev) => ({
                                    ...prev,
                                    [step.stepOrder]: e.target.value,
                                  }))
                                }
                                className="h-9 py-1.5 text-xs"
                                data-testid={`select-submit-assignee-step-${step.stepOrder}`}
                              >
                                <option value="">
                                  -- Chọn người phê duyệt --
                                </option>
                                {roleUsers.map((u) => (
                                  <option key={u.id} value={u.id}>
                                    {u.actorDisplay}
                                  </option>
                                ))}
                              </Select>
                            </div>
                          ) : (
                            <div className="flex items-center gap-1.5 text-[11px] text-slate-600">
                              <UserCheck className="h-3.5 w-3.5 text-slate-400" />
                              <span>
                                Cố định:{' '}
                                <strong className="font-medium text-slate-800">
                                  {step.defaultAssigneeName || 'Chưa chỉ định'}
                                </strong>
                              </span>
                            </div>
                          )}
                        </div>
                      );
                    })}
                  </div>
                </div>

                <div className="space-y-1.5">
                  <Label htmlFor="submit-document-note">
                    Ghi chú trình duyệt (tùy chọn)
                  </Label>
                  <Textarea
                    id="submit-document-note"
                    rows={3}
                    maxLength={500}
                    value={note}
                    onChange={(e) => setNote(e.target.value)}
                    placeholder="Ghi chú nội dung cần người duyệt lưu ý (nếu có)..."
                  />
                </div>
              </>
            )}
          </div>

          <div className="flex items-center justify-end gap-2.5 border-t border-slate-200/80 bg-[#F8FAFC] px-5 py-3">
            <Button variant="secondary" onClick={onClose} disabled={submitting}>
              Hủy
            </Button>
            <Button
              type="submit"
              disabled={loading || submitting || !definition}
              data-testid="btn-confirm-submit-contract"
            >
              {submitting ? (
                <Loader2 className="h-4 w-4 animate-spin" />
              ) : (
                <Send className="h-3.5 w-3.5" />
              )}
              <span>Xác nhận gửi duyệt</span>
            </Button>
          </div>
        </form>
      </div>
    </div>
  );
}
