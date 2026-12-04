import { apiClient } from '@/services/apiClient';
import type { UserProfile } from '@/types/auth';
import type { PagedResult } from '@/types/common';
import type {
  CreateUserRequest,
  UpdateUserRequest,
  UpdateUserStatusRequest,
  UserQueryParams,
} from '@/types/user';

export async function getUsers(
  params: UserQueryParams = {},
  signal?: AbortSignal
): Promise<PagedResult<UserProfile>> {
  const response = await apiClient.get<PagedResult<UserProfile>>('/users', {
    params: {
      search: params.search || undefined,
      role: params.role || undefined,
      status: params.status || undefined,
      page: params.page ?? 1,
      pageSize: params.pageSize ?? 10,
    },
    signal,
  });
  return response.data;
}

export async function createUser(
  payload: CreateUserRequest
): Promise<UserProfile> {
  const response = await apiClient.post<UserProfile>('/users', payload);
  return response.data;
}

export async function updateUser(
  userId: string,
  payload: UpdateUserRequest
): Promise<UserProfile> {
  const response = await apiClient.put<UserProfile>(`/users/${userId}`, payload);
  return response.data;
}

export async function updateUserStatus(
  userId: string,
  payload: UpdateUserStatusRequest
): Promise<UserProfile> {
  const response = await apiClient.patch<UserProfile>(
    `/users/${userId}/status`,
    payload
  );
  return response.data;
}
