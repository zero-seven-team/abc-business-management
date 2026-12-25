import { apiClient } from '@/services/apiClient';
import { notifyNotificationsUpdated } from '@/services/notificationService';
import type {
  ContractLifecycleRunResult,
  DocumentLifecycleRunResult,
  OutboxEventItem,
  OutboxEventPagedResponse,
  OutboxEventQueryParams,
  OutboxProcessBatchResult,
} from '@/types/outbox';

export async function getOutboxEvents(
  params: OutboxEventQueryParams = {},
  signal?: AbortSignal
): Promise<OutboxEventPagedResponse> {
  const response = await apiClient.get<OutboxEventPagedResponse>(
    '/admin/outbox-events',
    {
      params: {
        status: params.status || undefined,
        eventType: params.eventType || undefined,
        page: params.page ?? 1,
        pageSize: params.pageSize ?? 20,
      },
      signal,
    }
  );
  return response.data;
}

export async function retryOutboxEvent(id: string): Promise<OutboxEventItem> {
  const response = await apiClient.post<OutboxEventItem>(
    `/admin/outbox-events/${id}/retry`
  );
  return response.data;
}

export async function processOutboxNow(): Promise<OutboxProcessBatchResult> {
  const response = await apiClient.post<OutboxProcessBatchResult>(
    '/admin/outbox-events/process-now'
  );
  notifyNotificationsUpdated();
  return response.data;
}

export async function runContractLifecycleJob(): Promise<ContractLifecycleRunResult> {
  const response = await apiClient.post<ContractLifecycleRunResult>(
    '/admin/jobs/contract-lifecycle/run'
  );
  notifyNotificationsUpdated();
  return response.data;
}

export async function runDocumentLifecycleJob(
  asOfDate?: string
): Promise<DocumentLifecycleRunResult> {
  const response = await apiClient.post<DocumentLifecycleRunResult>(
    '/admin/jobs/document-lifecycle/run',
    null,
    {
      params: { asOfDate: asOfDate || undefined },
    }
  );
  notifyNotificationsUpdated();
  return response.data;
}
