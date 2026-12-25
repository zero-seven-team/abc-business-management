import { apiClient } from '@/services/apiClient';
import { serializeContractDraft } from '@/lib/contractSchema';
import type { PagedResult } from '@/types/common';
import type {
  ContractDetail,
  ContractDraftResponse,
  ContractQueryParams,
  ContractSummary,
  CreateContractDraftRequest,
  Customer,
  UpdateContractRequest,
  UploadContractAttachmentsResponse,
} from '@/types/contract';
import type {
  SubmitContractRequest,
  SubmitContractResponse,
} from '@/types/workflow';

/** GET /api/customers?activeOnly=true — danh sách khách hàng đang hoạt động */
export async function getActiveCustomers(
  signal?: AbortSignal
): Promise<Customer[]> {
  const response = await apiClient.get<Customer[]>('/customers', {
    params: { activeOnly: true },
    signal,
  });
  return response.data;
}

/** GET /api/contracts — danh sách hợp đồng phân trang & bộ lọc */
export async function getContracts(
  params: ContractQueryParams = {},
  signal?: AbortSignal
): Promise<PagedResult<ContractSummary>> {
  const response = await apiClient.get<PagedResult<ContractSummary>>(
    '/contracts',
    {
      params: {
        search: params.search || undefined,
        customerId: params.customerId || undefined,
        status: params.status || undefined,
        page: params.page ?? 1,
        pageSize: params.pageSize ?? 10,
        sortBy: params.sortBy || 'createdAt',
        sortDir: params.sortDir || 'desc',
      },
      signal,
    }
  );
  return response.data;
}

/** GET /api/contracts/{id} — chi tiết hợp đồng và tệp đính kèm */
export async function getContractById(
  contractId: string,
  signal?: AbortSignal
): Promise<ContractDetail> {
  const response = await apiClient.get<ContractDetail>(
    `/contracts/${contractId}`,
    { signal }
  );
  return response.data;
}

/** POST /api/contracts — tạo hợp đồng Draft, nhận id + contractCode */
export async function createContractDraft(
  payload: CreateContractDraftRequest
): Promise<ContractDraftResponse> {
  const response = await apiClient.post<ContractDraftResponse>(
    '/contracts',
    serializeContractDraft(payload)
  );
  return response.data;
}

/** PUT /api/contracts/{id} — cập nhật hợp đồng Draft / RevisionRequested */
export async function updateContract(
  contractId: string,
  payload: UpdateContractRequest
): Promise<ContractDetail> {
  const response = await apiClient.put<ContractDetail>(
    `/contracts/${contractId}`,
    serializeContractDraft(payload)
  );
  return response.data;
}

/**
 * POST /api/contracts/{id}/attachments — tải một tệp cho hợp đồng đã tạo.
 */
export async function uploadContractAttachment(
  contractId: string,
  file: File,
  onProgress?: (percent: number) => void
): Promise<UploadContractAttachmentsResponse> {
  const formData = new FormData();
  formData.append('files', file, file.name);

  const response = await apiClient.post<UploadContractAttachmentsResponse>(
    `/contracts/${contractId}/attachments`,
    formData,
    {
      headers: { 'Content-Type': 'multipart/form-data' },
      timeout: 120000,
      onUploadProgress: (event) => {
        if (onProgress && event.total) {
          onProgress(Math.round((event.loaded * 100) / event.total));
        }
      },
    }
  );
  return response.data;
}

/**
 * GET /api/contracts/{id}/attachments/{attachmentId}/download — tải xuống tệp đính kèm kèm Bearer Token
 */
export async function downloadContractAttachment(
  contractId: string,
  attachmentId: string,
  fallbackFileName: string
): Promise<void> {
  const response = await apiClient.get<Blob>(
    `/contracts/${contractId}/attachments/${attachmentId}/download`,
    { responseType: 'blob' }
  );

  const blobUrl = window.URL.createObjectURL(response.data);
  const link = document.createElement('a');
  link.href = blobUrl;
  link.download = fallbackFileName;
  document.body.appendChild(link);
  link.click();
  link.remove();
  window.setTimeout(() => window.URL.revokeObjectURL(blobUrl), 1000);
}

/**
 * DELETE /api/contracts/{id}/attachments/{attachmentId} — xóa tệp đính kèm của hợp đồng
 */
export async function deleteContractAttachment(
  contractId: string,
  attachmentId: string
): Promise<void> {
  await apiClient.delete(
    `/contracts/${contractId}/attachments/${attachmentId}`
  );
}

/**
 * POST /api/contracts/{id}/submit — gửi duyệt hợp đồng theo quy trình động kèm Idempotency-Key
 */
export async function submitContract(
  contractId: string,
  payload: SubmitContractRequest,
  idempotencyKey: string
): Promise<SubmitContractResponse> {
  const response = await apiClient.post<SubmitContractResponse>(
    `/contracts/${contractId}/submit`,
    payload,
    {
      headers: {
        'Idempotency-Key': idempotencyKey,
      },
    }
  );
  return response.data;
}

/**
 * POST /api/contracts/{id}/clone — nhân bản hợp đồng bị từ chối (Rejected) sang bản nháp mới
 */
export async function cloneContract(
  contractId: string
): Promise<ContractDetail> {
  const response = await apiClient.post<ContractDetail>(
    `/contracts/${contractId}/clone`
  );
  return response.data;
}

/**
 * DELETE /api/contracts/{id} — xóa hợp đồng bản nháp chưa từng trình duyệt
 */
export async function deleteContractDraft(contractId: string): Promise<void> {
  await apiClient.delete(`/contracts/${contractId}`);
}
