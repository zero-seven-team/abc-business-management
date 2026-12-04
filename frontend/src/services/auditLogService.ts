import { apiClient } from '@/services/apiClient';
import type { PagedResult } from '@/types/common';
import type { AuditLogItem, AuditLogQueryParams } from '@/types/auditLog';

export async function getAuditLogs(
  params: AuditLogQueryParams = {},
  signal?: AbortSignal
): Promise<PagedResult<AuditLogItem>> {
  const response = await apiClient.get<PagedResult<AuditLogItem>>(
    '/audit-logs',
    {
      params: {
        entityType: params.entityType || undefined,
        entityId: params.entityId || undefined,
        action: params.action || undefined,
        actor: params.actor || undefined,
        search: params.search || undefined,
        fromDate: params.fromDate || undefined,
        toDate: params.toDate || undefined,
        page: params.page ?? 1,
        pageSize: params.pageSize ?? 20,
      },
      signal,
    }
  );
  return response.data;
}
