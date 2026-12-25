export type UserRole =
  | 'Sales'
  | 'Operations'
  | 'Accounting'
  | 'Legal'
  | 'Management'
  | 'Admin';

export type UserStatus = 'Active' | 'Locked';

export interface UserProfile {
  id: string;
  employeeCode: string;
  username: string;
  fullName: string;
  email: string;
  role: UserRole;
  department: string;
  status: UserStatus;
  createdAt: string;
  updatedAt?: string | null;
}

export interface LoginRequest {
  username: string;
  password: string;
}

export interface LoginResponse {
  accessToken: string;
  tokenType: string;
  expiresAt: string;
  user: UserProfile;
}

export interface RoleMetadata {
  role: UserRole | 'System';
  label: string;
  shortTitle: string;
  defaultDepartment: string;
  departmentCode: string;
  badgeClass: string;
  sidebarChipClass: string;
}

export const SYSTEM_ROLE_METADATA: RoleMetadata = {
  role: 'System',
  label: 'Hệ thống tự động',
  shortTitle: 'Tác vụ hệ thống',
  defaultDepartment: 'Hệ thống tự động',
  departmentCode: 'HT',
  badgeClass: 'bg-slate-100 text-slate-700',
  sidebarChipClass: 'bg-slate-500/20 text-slate-300',
};

export const ROLE_LIST: UserRole[] = [
  'Sales',
  'Operations',
  'Accounting',
  'Legal',
  'Management',
  'Admin',
];

export const ROLE_METADATA: Record<UserRole, RoleMetadata> = {
  Sales: {
    role: 'Sales',
    label: 'Phòng Kinh doanh',
    shortTitle: 'Chuyên viên Kinh doanh',
    defaultDepartment: 'Phòng Kinh doanh',
    departmentCode: 'KD',
    badgeClass: 'bg-blue-50 text-blue-700',
    sidebarChipClass: 'bg-blue-500/20 text-blue-300',
  },
  Operations: {
    role: 'Operations',
    label: 'Phòng Khai thác',
    shortTitle: 'Chuyên viên Khai thác',
    defaultDepartment: 'Phòng Khai thác',
    departmentCode: 'KT',
    badgeClass: 'bg-sky-50 text-sky-800',
    sidebarChipClass: 'bg-sky-500/20 text-sky-300',
  },
  Accounting: {
    role: 'Accounting',
    label: 'Phòng Kế toán',
    shortTitle: 'Chuyên viên Kế toán',
    defaultDepartment: 'Phòng Kế toán',
    departmentCode: 'KE',
    badgeClass: 'bg-emerald-50 text-emerald-800',
    sidebarChipClass: 'bg-emerald-500/20 text-emerald-300',
  },
  Legal: {
    role: 'Legal',
    label: 'Phòng Pháp chế',
    shortTitle: 'Chuyên viên Pháp chế',
    defaultDepartment: 'Phòng Pháp chế',
    departmentCode: 'PC',
    badgeClass: 'bg-violet-50 text-violet-800',
    sidebarChipClass: 'bg-violet-500/20 text-violet-300',
  },
  Management: {
    role: 'Management',
    label: 'Ban Giám đốc',
    shortTitle: 'Ban Giám đốc',
    defaultDepartment: 'Ban Giám đốc',
    departmentCode: 'BGD',
    badgeClass: 'bg-amber-50 text-amber-800',
    sidebarChipClass: 'bg-amber-500/20 text-amber-300',
  },
  Admin: {
    role: 'Admin',
    label: 'Quản trị hệ thống',
    shortTitle: 'Quản trị viên',
    defaultDepartment: 'Quản trị hệ thống',
    departmentCode: 'QT',
    badgeClass: 'bg-slate-200 text-slate-800',
    sidebarChipClass: 'bg-indigo-500/20 text-indigo-300',
  },
};

export function getRoleMetadata(role?: string | null): RoleMetadata {
  if (!role) return ROLE_METADATA.Sales;
  const trimmed = role.trim();
  if (trimmed.toLowerCase() === 'system') {
    return SYSTEM_ROLE_METADATA;
  }
  if (trimmed in ROLE_METADATA) {
    return ROLE_METADATA[trimmed as UserRole];
  }
  return ROLE_METADATA.Sales;
}

export function getInitials(fullName?: string | null): string {
  if (!fullName) return 'ND';
  const parts = fullName.trim().split(/\s+/).filter(Boolean);
  if (parts.length === 0) return 'ND';
  if (parts.length === 1) return parts[0].slice(0, 2).toUpperCase();
  return (parts[0][0] + parts[parts.length - 1][0]).toUpperCase();
}
