import { apiClient } from '@/services/apiClient';
import type { PagedResult } from '@/types/common';
import type {
  CreatePriceListRequest,
  CreatePriceListVersionRequest,
  PriceListDetail,
  PriceListQueryParams,
  PriceListSummary,
  ServiceCatalogResponse,
  SubmitPriceListRequest,
  SubmitPriceListResponse,
  UpdatePriceListRequest,
} from '@/types/priceList';

export async function getPriceLists(
  params?: PriceListQueryParams,
  signal?: AbortSignal
): Promise<PagedResult<PriceListSummary>> {
  const response = await apiClient.get<PagedResult<PriceListSummary>>(
    '/price-lists',
    {
      params,
      signal,
    }
  );
  return response.data;
}

export async function getPriceListServiceCatalog(
  signal?: AbortSignal
): Promise<ServiceCatalogResponse> {
  const response = await apiClient.get<ServiceCatalogResponse>(
    '/price-lists/service-catalog',
    { signal }
  );
  return response.data;
}

export async function getPriceListById(
  id: string,
  signal?: AbortSignal
): Promise<PriceListDetail> {
  const response = await apiClient.get<PriceListDetail>(`/price-lists/${id}`, {
    signal,
  });
  return response.data;
}

export async function createPriceList(
  payload: CreatePriceListRequest
): Promise<PriceListDetail> {
  const response = await apiClient.post<PriceListDetail>('/price-lists', payload);
  return response.data;
}

export async function updatePriceList(
  id: string,
  payload: UpdatePriceListRequest
): Promise<PriceListDetail> {
  const response = await apiClient.put<PriceListDetail>(
    `/price-lists/${id}`,
    payload
  );
  return response.data;
}

export async function deletePriceList(id: string): Promise<void> {
  await apiClient.delete(`/price-lists/${id}`);
}

export async function submitPriceList(
  id: string,
  payload: SubmitPriceListRequest | undefined,
  idempotencyKey: string
): Promise<SubmitPriceListResponse> {
  const response = await apiClient.post<SubmitPriceListResponse>(
    `/price-lists/${id}/submit`,
    payload ?? {},
    {
      headers: {
        'Idempotency-Key': idempotencyKey,
      },
    }
  );
  return response.data;
}

export async function createPriceListNewVersion(
  id: string,
  payload?: CreatePriceListVersionRequest
): Promise<PriceListDetail> {
  const response = await apiClient.post<PriceListDetail>(
    `/price-lists/${id}/new-version`,
    payload ?? {}
  );
  return response.data;
}
