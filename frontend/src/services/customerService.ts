import { apiClient } from '@/services/apiClient';
import type { Customer } from '@/types/contract';
import type {
  CreateCustomerRequest,
  CustomerOverviewResponse,
  CustomerQueryParams,
  UpdateCustomerRequest,
  UpdateCustomerStatusRequest,
} from '@/types/customer';

export async function getCustomers(
  params: CustomerQueryParams = {},
  signal?: AbortSignal
): Promise<Customer[]> {
  const response = await apiClient.get<Customer[]>('/customers', {
    params: {
      activeOnly: params.activeOnly ?? false,
      search: params.search || undefined,
      status: params.status || undefined,
    },
    signal,
  });
  return response.data;
}

export async function getCustomerById(
  customerId: string,
  signal?: AbortSignal
): Promise<Customer> {
  const response = await apiClient.get<Customer>(`/customers/${customerId}`, {
    signal,
  });
  return response.data;
}

export async function getCustomerOverview(
  customerId: string,
  signal?: AbortSignal
): Promise<CustomerOverviewResponse> {
  const response = await apiClient.get<CustomerOverviewResponse>(
    `/customers/${customerId}/overview`,
    { signal }
  );
  return response.data;
}

export async function createCustomer(
  payload: CreateCustomerRequest
): Promise<Customer> {
  const response = await apiClient.post<Customer>('/customers', payload);
  return response.data;
}

export async function updateCustomer(
  customerId: string,
  payload: UpdateCustomerRequest
): Promise<Customer> {
  const response = await apiClient.put<Customer>(
    `/customers/${customerId}`,
    payload
  );
  return response.data;
}

export async function updateCustomerStatus(
  customerId: string,
  payload: UpdateCustomerStatusRequest
): Promise<Customer> {
  const response = await apiClient.patch<Customer>(
    `/customers/${customerId}/status`,
    payload
  );
  return response.data;
}
