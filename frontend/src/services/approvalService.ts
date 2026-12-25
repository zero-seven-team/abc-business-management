import { apiClient } from '@/services/apiClient';
import type { PagedResult } from '@/types/common';
import type {
  ApprovalActionResult,
  ApprovalDecisionRequest,
  DocumentApprovalProgress,
  PendingApprovalItem,
  PendingApprovalQueryParams,
  WorkflowInstance,
} from '@/types/workflow';

export const APPROVALS_UPDATED_EVENT = 'abc:approvals-updated';

export function notifyApprovalsUpdated(): void {
  if (typeof window !== 'undefined') {
    window.dispatchEvent(new CustomEvent(APPROVALS_UPDATED_EVENT));
  }
}

export async function getPendingApprovals(
  params: PendingApprovalQueryParams = {},
  signal?: AbortSignal
): Promise<PagedResult<PendingApprovalItem>> {
  const response = await apiClient.get<PagedResult<PendingApprovalItem>>(
    '/approvals/pending',
    {
      params: {
        documentTypeCode: params.documentTypeCode || undefined,
        search: params.search || undefined,
        page: params.page ?? 1,
        pageSize: params.pageSize ?? 10,
      },
      signal,
    }
  );
  return response.data;
}

export async function getWorkflowInstanceById(
  instanceId: string,
  signal?: AbortSignal
): Promise<WorkflowInstance> {
  const response = await apiClient.get<WorkflowInstance>(
    `/approvals/instances/${instanceId}`,
    { signal }
  );
  return response.data;
}

export async function getWorkflowInstancesByDocument(
  documentTypeCode: string,
  documentId: string,
  signal?: AbortSignal
): Promise<WorkflowInstance[]> {
  const response = await apiClient.get<WorkflowInstance[]>(
    '/approvals/by-document',
    {
      params: { documentTypeCode, documentId },
      signal,
    }
  );
  return response.data;
}

export async function getDocumentApprovalProgress(
  documentTypeCode: string,
  documentId: string,
  signal?: AbortSignal
): Promise<DocumentApprovalProgress> {
  const response = await apiClient.get<DocumentApprovalProgress>(
    '/approvals/progress',
    {
      params: { documentTypeCode, documentId },
      signal,
    }
  );
  return response.data;
}

export async function approveWorkflowStep(
  instanceId: string,
  stepInstanceId: string,
  payload: ApprovalDecisionRequest = {}
): Promise<ApprovalActionResult> {
  const response = await apiClient.post<ApprovalActionResult>(
    `/approvals/instances/${instanceId}/steps/${stepInstanceId}/approve`,
    payload
  );
  notifyApprovalsUpdated();
  return response.data;
}

export async function rejectWorkflowStep(
  instanceId: string,
  stepInstanceId: string,
  payload: ApprovalDecisionRequest
): Promise<ApprovalActionResult> {
  const response = await apiClient.post<ApprovalActionResult>(
    `/approvals/instances/${instanceId}/steps/${stepInstanceId}/reject`,
    payload
  );
  notifyApprovalsUpdated();
  return response.data;
}

export async function requestRevisionWorkflowStep(
  instanceId: string,
  stepInstanceId: string,
  payload: ApprovalDecisionRequest
): Promise<ApprovalActionResult> {
  const response = await apiClient.post<ApprovalActionResult>(
    `/approvals/instances/${instanceId}/steps/${stepInstanceId}/request-revision`,
    payload
  );
  notifyApprovalsUpdated();
  return response.data;
}
