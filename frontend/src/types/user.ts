import type { UserRole, UserStatus } from '@/types/auth';

export interface UserQueryParams {
  search?: string;
  role?: string;
  status?: string;
  page?: number;
  pageSize?: number;
}

export interface CreateUserRequest {
  employeeCode: string;
  username: string;
  fullName: string;
  email: string;
  password: string;
  role: UserRole;
  department?: string;
}

export interface UpdateUserRequest {
  fullName: string;
  email: string;
  role: UserRole;
  department?: string;
  newPassword?: string;
}

export interface UpdateUserStatusRequest {
  status: UserStatus;
  note?: string;
}
