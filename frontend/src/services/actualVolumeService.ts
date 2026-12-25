import { apiClient } from '@/services/apiClient';
import type { PagedResult } from '@/types/common';
import type {
  ActualVolumeDetail,
  ActualVolumeQueryParams,
  ActualVolumeSummary,
  ActualVolumeTransitionRequest,
  ContractSuggestedServicesResponse,
  CreateActualVolumeRequest,
  ReopenActualVolumeDraftRequest,
  UnlockActualVolumeRequest,
  UpdateActualVolumeRequest,
} from '@/types/actualVolume';

export async function getActualVolumes(
  params?: ActualVolumeQueryParams,
  signal?: AbortSignal
): Promise<PagedResult<ActualVolumeSummary>> {
  const response = await apiClient.get<PagedResult<ActualVolumeSummary>>(
    '/actual-volumes',
    {
      params,
      signal,
    }
  );
  return response.data;
}

export async function getActualVolumeById(
  id: string,
  signal?: AbortSignal
): Promise<ActualVolumeDetail> {
  const response = await apiClient.get<ActualVolumeDetail>(
    `/actual-volumes/${id}`,
    { signal }
  );
  return response.data;
}

export async function getSuggestedServicesForContract(
  contractId: string,
  asOfDate?: string,
  signal?: AbortSignal
): Promise<ContractSuggestedServicesResponse> {
  const response = await apiClient.get<ContractSuggestedServicesResponse>(
    `/actual-volumes/contracts/${contractId}/suggested-services`,
    {
      params: { asOfDate: asOfDate || undefined },
      signal,
    }
  );
  return response.data;
}

export async function createActualVolume(
  payload: CreateActualVolumeRequest
): Promise<ActualVolumeDetail> {
  const response = await apiClient.post<ActualVolumeDetail>(
    '/actual-volumes',
    payload
  );
  return response.data;
}

export async function updateActualVolume(
  id: string,
  payload: UpdateActualVolumeRequest
): Promise<ActualVolumeDetail> {
  const response = await apiClient.put<ActualVolumeDetail>(
    `/actual-volumes/${id}`,
    payload
  );
  return response.data;
}

export async function deleteActualVolume(id: string): Promise<void> {
  await apiClient.delete(`/actual-volumes/${id}`);
}

export async function reconcileActualVolume(
  id: string,
  payload?: ActualVolumeTransitionRequest
): Promise<ActualVolumeDetail> {
  const response = await apiClient.post<ActualVolumeDetail>(
    `/actual-volumes/${id}/reconcile`,
    payload ?? {}
  );
  return response.data;
}

export async function reopenActualVolumeDraft(
  id: string,
  payload: ReopenActualVolumeDraftRequest
): Promise<ActualVolumeDetail> {
  const response = await apiClient.post<ActualVolumeDetail>(
    `/actual-volumes/${id}/reopen-draft`,
    payload
  );
  return response.data;
}

export async function lockActualVolume(
  id: string,
  payload?: ActualVolumeTransitionRequest
): Promise<ActualVolumeDetail> {
  const response = await apiClient.post<ActualVolumeDetail>(
    `/actual-volumes/${id}/lock`,
    payload ?? {}
  );
  return response.data;
}

export async function unlockActualVolume(
  id: string,
  payload: UnlockActualVolumeRequest
): Promise<ActualVolumeDetail> {
  const response = await apiClient.post<ActualVolumeDetail>(
    `/actual-volumes/${id}/unlock`,
    payload
  );
  return response.data;
}
