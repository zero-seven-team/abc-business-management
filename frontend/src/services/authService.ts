import { apiClient } from '@/services/apiClient';
import type {
  LoginRequest,
  LoginResponse,
  UserProfile,
} from '@/types/auth';

export async function loginWithCredentials(
  payload: LoginRequest
): Promise<LoginResponse> {
  const response = await apiClient.post<LoginResponse>('/auth/login', payload);
  return response.data;
}

export async function getCurrentUserProfile(
  signal?: AbortSignal
): Promise<UserProfile> {
  const response = await apiClient.get<UserProfile>('/auth/me', { signal });
  return response.data;
}
