import React, { useCallback, useEffect, useState } from 'react';
import axios from 'axios';
import {
  AlertTriangle,
  CheckCircle2,
  ChevronLeft,
  ChevronRight,
  Edit3,
  Eye,
  EyeOff,
  Loader2,
  Lock,
  Plus,
  Search,
  Unlock,
  UserCheck,
  UserX,
  Users,
  X,
} from 'lucide-react';
import { Button } from '@/components/ui/button';
import { Card, CardContent } from '@/components/ui/card';
import { Badge } from '@/components/ui/badge';
import { Alert } from '@/components/ui/alert';
import { Input } from '@/components/ui/input';
import { Label } from '@/components/ui/label';
import { Select } from '@/components/ui/select';
import { Textarea } from '@/components/ui/textarea';
import { useAuth } from '@/context/AuthContext';
import {
  createUser,
  getUsers,
  updateUser,
  updateUserStatus,
} from '@/services/userService';
import { extractProblemDetails } from '@/services/apiClient';
import {
  ROLE_LIST,
  ROLE_METADATA,
  getRoleMetadata,
  type UserProfile,
  type UserRole,
} from '@/types/auth';
import { cn, formatDateVN } from '@/lib/utils';

interface UserFormState {
  employeeCode: string;
  username: string;
  fullName: string;
  email: string;
  role: UserRole;
  department: string;
  password: string;
}

const INITIAL_USER_FORM: UserFormState = {
  employeeCode: '',
  username: '',
  fullName: '',
  email: '',
  role: 'Sales',
  department: ROLE_METADATA.Sales.defaultDepartment,
  password: '',
};

const EMPLOYEE_CODE_PATTERN = /^[A-Z0-9-]{3,30}$/;
const USERNAME_PATTERN = /^[a-z0-9._-]{3,50}$/;
const EMAIL_PATTERN = /^[^@\s]+@[^@\s]+\.[^@\s]+$/;

function isStrongPassword(password: string): boolean {
  if (password.length < 8 || password.length > 100) return false;
  return /[A-Z]/.test(password) && /[a-z]/.test(password) && /[0-9]/.test(password);
}

export const UsersAdminPage: React.FC = () => {
  const { user: currentUser } = useAuth();

  // Danh sách & lọc
  const [users, setUsers] = useState<UserProfile[]>([]);
  const [page, setPage] = useState(1);
  const [pageSize, setPageSize] = useState(10);
  const [totalItems, setTotalItems] = useState(0);
  const [totalPages, setTotalPages] = useState(1);
  const [searchInput, setSearchInput] = useState('');
  const [debouncedSearch, setDebouncedSearch] = useState('');
  const [roleFilter, setRoleFilter] = useState('');
  const [statusFilter, setStatusFilter] = useState('');
  const [loading, setLoading] = useState(true);
  const [listError, setListError] = useState<string | null>(null);
  const [reloadTick, setReloadTick] = useState(0);

  // KPI chính xác trên toàn hệ thống
  const [kpi, setKpi] = useState({ total: 0, active: 0, locked: 0 });

  // Thông báo kết quả thao tác
  const [toast, setToast] = useState<{
    variant: 'success' | 'danger';
    message: string;
  } | null>(null);

  // Modal Tạo / Sửa người dùng
  const [formOpen, setFormOpen] = useState(false);
  const [editingUser, setEditingUser] = useState<UserProfile | null>(null);
  const [formValues, setFormValues] = useState<UserFormState>(INITIAL_USER_FORM);
  const [formErrors, setFormErrors] = useState<Record<string, string>>({});
  const [formServerError, setFormServerError] = useState<string | null>(null);
  const [formSaving, setFormSaving] = useState(false);
  const [showPassword, setShowPassword] = useState(false);

  // Modal Khóa / Mở khóa
  const [statusTarget, setStatusTarget] = useState<UserProfile | null>(null);
  const [statusNote, setStatusNote] = useState('');
  const [statusSaving, setStatusSaving] = useState(false);
  const [statusError, setStatusError] = useState<string | null>(null);

  useEffect(() => {
    const timer = window.setTimeout(() => {
      setDebouncedSearch(searchInput.trim());
      setPage(1);
    }, 300);
    return () => window.clearTimeout(timer);
  }, [searchInput]);

  // Nạp KPI độc lập với bộ lọc
  const loadKpi = useCallback(async (signal?: AbortSignal) => {
    try {
      const [allRes, activeRes, lockedRes] = await Promise.all([
        getUsers({ page: 1, pageSize: 1 }, signal),
        getUsers({ status: 'Active', page: 1, pageSize: 1 }, signal),
        getUsers({ status: 'Locked', page: 1, pageSize: 1 }, signal),
      ]);
      setKpi({
        total: allRes.totalItems,
        active: activeRes.totalItems,
        locked: lockedRes.totalItems,
      });
    } catch {
      // Giữ KPI hiện tại nếu bị hủy hoặc lỗi mạng tạm thời
    }
  }, []);

  useEffect(() => {
    const controller = new AbortController();
    void loadKpi(controller.signal);
    return () => controller.abort();
  }, [loadKpi, reloadTick]);

  // Nạp bảng người dùng theo trang & bộ lọc
  useEffect(() => {
    const controller = new AbortController();
    setLoading(true);
    setListError(null);

    getUsers(
      {
        search: debouncedSearch || undefined,
        role: roleFilter || undefined,
        status: statusFilter || undefined,
        page,
        pageSize,
      },
      controller.signal
    )
      .then((data) => {
        setUsers(data.items);
        setTotalItems(data.totalItems);
        setTotalPages(Math.max(1, data.totalPages));
      })
      .catch((error) => {
        if (axios.isCancel(error)) return;
        const problem = extractProblemDetails(error);
        setListError(problem.detail || problem.title);
      })
      .finally(() => {
        if (!controller.signal.aborted) setLoading(false);
      });

    return () => controller.abort();
  }, [debouncedSearch, roleFilter, statusFilter, page, pageSize, reloadTick]);

  const openCreateModal = () => {
    setEditingUser(null);
    setFormValues(INITIAL_USER_FORM);
    setFormErrors({});
    setFormServerError(null);
    setShowPassword(false);
    setFormOpen(true);
  };

  const openEditModal = (target: UserProfile) => {
    setEditingUser(target);
    setFormValues({
      employeeCode: target.employeeCode,
      username: target.username,
      fullName: target.fullName,
      email: target.email,
      role: target.role,
      department: target.department,
      password: '',
    });
    setFormErrors({});
    setFormServerError(null);
    setShowPassword(false);
    setFormOpen(true);
  };

  const handleRoleChange = (nextRole: UserRole) => {
    const prevDefault = ROLE_METADATA[formValues.role].defaultDepartment;
    const shouldAutoUpdateDept =
      !formValues.department.trim() ||
      formValues.department.trim() === prevDefault;
    setFormValues((prev) => ({
      ...prev,
      role: nextRole,
      department: shouldAutoUpdateDept
        ? ROLE_METADATA[nextRole].defaultDepartment
        : prev.department,
    }));
  };

  const validateForm = (): boolean => {
    const nextErrors: Record<string, string> = {};
    const isEdit = editingUser !== null;

    if (!isEdit) {
      const empCode = formValues.employeeCode.trim().toUpperCase();
      if (!EMPLOYEE_CODE_PATTERN.test(empCode)) {
        nextErrors.employeeCode =
          'Mã nhân viên gồm 3–30 ký tự chữ in hoa, chữ số hoặc dấu gạch ngang (VD: NV-KD-002).';
      }

      const uname = formValues.username.trim().toLowerCase();
      if (!USERNAME_PATTERN.test(uname)) {
        nextErrors.username =
          'Tên đăng nhập gồm 3–50 ký tự chữ thường, chữ số hoặc dấu chấm, gạch dưới, gạch ngang.';
      }
    }

    const fullName = formValues.fullName.trim();
    if (fullName.length < 2 || fullName.length > 150) {
      nextErrors.fullName = 'Họ và tên phải có độ dài từ 2 đến 150 ký tự.';
    }

    const email = formValues.email.trim().toLowerCase();
    if (!EMAIL_PATTERN.test(email) || email.length > 150) {
      nextErrors.email = 'Địa chỉ email không hợp lệ.';
    }

    const dept = formValues.department.trim();
    if (dept.length < 2 || dept.length > 100) {
      nextErrors.department = 'Tên phòng ban phải có độ dài từ 2 đến 100 ký tự.';
    }

    if (!isEdit) {
      if (!isStrongPassword(formValues.password)) {
        nextErrors.password =
          'Mật khẩu tối thiểu 8 ký tự, gồm chữ hoa, chữ thường và chữ số.';
      }
    } else if (formValues.password.length > 0 && !isStrongPassword(formValues.password)) {
      nextErrors.password =
        'Mật khẩu mới tối thiểu 8 ký tự, gồm chữ hoa, chữ thường và chữ số.';
    }

    setFormErrors(nextErrors);
    return Object.keys(nextErrors).length === 0;
  };

  const handleSaveUser = async (event: React.FormEvent) => {
    event.preventDefault();
    setFormServerError(null);
    if (!validateForm()) return;

    setFormSaving(true);
    try {
      if (editingUser) {
        await updateUser(editingUser.id, {
          fullName: formValues.fullName.trim(),
          email: formValues.email.trim().toLowerCase(),
          role: formValues.role,
          department: formValues.department.trim(),
          newPassword: formValues.password ? formValues.password : undefined,
        });
        setToast({
          variant: 'success',
          message: `Đã cập nhật thông tin tài khoản ${editingUser.username} thành công.`,
        });
      } else {
        const created = await createUser({
          employeeCode: formValues.employeeCode.trim().toUpperCase(),
          username: formValues.username.trim().toLowerCase(),
          fullName: formValues.fullName.trim(),
          email: formValues.email.trim().toLowerCase(),
          role: formValues.role,
          department: formValues.department.trim(),
          password: formValues.password,
        });
        setToast({
          variant: 'success',
          message: `Đã tạo tài khoản ${created.username} (${created.employeeCode}) thành công.`,
        });
      }

      setFormOpen(false);
      setReloadTick((t) => t + 1);
    } catch (error) {
      const problem = extractProblemDetails(error);
      if (problem.errors) {
        const mapped: Record<string, string> = {};
        for (const [k, msgs] of Object.entries(problem.errors)) {
          const normalized = k.charAt(0).toLowerCase() + k.slice(1);
          const fieldKey = normalized === 'newPassword' ? 'password' : normalized;
          if (msgs.length > 0) mapped[fieldKey] = msgs[0];
        }
        setFormErrors((prev) => ({ ...prev, ...mapped }));
      }
      setFormServerError(problem.detail || problem.title);
    } finally {
      setFormSaving(false);
    }
  };

  const handleConfirmStatusChange = async () => {
    if (!statusTarget) return;
    setStatusError(null);
    setStatusSaving(true);

    const nextStatus = statusTarget.status === 'Active' ? 'Locked' : 'Active';
    try {
      await updateUserStatus(statusTarget.id, {
        status: nextStatus,
        note: statusNote.trim() || undefined,
      });
      setToast({
        variant: 'success',
        message:
          nextStatus === 'Locked'
            ? `Đã khóa tài khoản ${statusTarget.username}. Phiên đăng nhập hiện tại sẽ bị thu hồi.`
            : `Đã mở khóa tài khoản ${statusTarget.username}.`,
      });
      setStatusTarget(null);
      setStatusNote('');
      setReloadTick((t) => t + 1);
    } catch (error) {
      const problem = extractProblemDetails(error);
      setStatusError(problem.detail || problem.title);
    } finally {
      setStatusSaving(false);
    }
  };

  const startItem = totalItems === 0 ? 0 : (page - 1) * pageSize + 1;
  const endItem = Math.min(page * pageSize, totalItems);
  const hasFilters = Boolean(searchInput.trim() || roleFilter || statusFilter);

  return (
    <div className="space-y-4">
      {/* Header & Primary Action */}
      <div className="flex flex-col gap-3 sm:flex-row sm:items-center sm:justify-between">
        <div>
          <h1 className="text-xl font-bold tracking-tight text-slate-900">
            Người dùng &amp; Phân quyền
          </h1>
          <p className="mt-0.5 text-xs text-slate-500">
            Quản lý tài khoản nhân sự, phân quyền theo phòng ban và kiểm soát
            trạng thái truy cập.
          </p>
        </div>

        <Button
          onClick={openCreateModal}
          data-testid="btn-add-user"
          className="shrink-0 shadow-xs"
        >
          <Plus className="h-4 w-4" />
          <span>Thêm người dùng</span>
        </Button>
      </div>

      {/* 3 KPI Summary Cards */}
      <div className="grid grid-cols-1 gap-3.5 sm:grid-cols-3">
        <Card className="p-4">
          <div className="flex items-center justify-between gap-2">
            <span className="text-xs font-semibold text-slate-600 whitespace-nowrap">
              Tổng tài khoản
            </span>
            <div className="flex h-8 w-8 shrink-0 items-center justify-center rounded-lg bg-blue-50 text-[#1D4ED8]">
              <Users className="h-4 w-4" />
            </div>
          </div>
          <div className="mt-2 flex items-baseline justify-between gap-2">
            <span className="text-2xl font-bold tracking-tight text-slate-900 tabular-nums">
              {String(kpi.total).padStart(2, '0')}
            </span>
            <span className="text-xs text-slate-500 whitespace-nowrap">
              Toàn hệ thống
            </span>
          </div>
        </Card>

        <Card className="p-4">
          <div className="flex items-center justify-between gap-2">
            <span className="text-xs font-semibold text-slate-600 whitespace-nowrap">
              Đang hoạt động
            </span>
            <div className="flex h-8 w-8 shrink-0 items-center justify-center rounded-lg bg-emerald-50 text-[#16A34A]">
              <UserCheck className="h-4 w-4" />
            </div>
          </div>
          <div className="mt-2 flex items-baseline justify-between gap-2">
            <span className="text-2xl font-bold tracking-tight text-slate-900 tabular-nums">
              {String(kpi.active).padStart(2, '0')}
            </span>
            <span className="text-xs text-slate-500 whitespace-nowrap">
              Được phép truy cập
            </span>
          </div>
        </Card>

        <Card className="p-4">
          <div className="flex items-center justify-between gap-2">
            <span className="text-xs font-semibold text-slate-600 whitespace-nowrap">
              Đang bị khóa
            </span>
            <div className="flex h-8 w-8 shrink-0 items-center justify-center rounded-lg bg-red-50 text-[#DC2626]">
              <UserX className="h-4 w-4" />
            </div>
          </div>
          <div className="mt-2 flex items-baseline justify-between gap-2">
            <span className="text-2xl font-bold tracking-tight text-slate-900 tabular-nums">
              {String(kpi.locked).padStart(2, '0')}
            </span>
            <span className="text-xs text-slate-500 whitespace-nowrap">
              Tạm ngưng quyền
            </span>
          </div>
        </Card>
      </div>

      {toast && (
        <Alert variant={toast.variant}>
          <div className="flex items-center justify-between gap-4">
            <span>{toast.message}</span>
            <button
              type="button"
              onClick={() => setToast(null)}
              aria-label="Đóng thông báo"
              className="cursor-pointer rounded p-0.5 hover:bg-black/5"
            >
              <X className="h-4 w-4" />
            </button>
          </div>
        </Alert>
      )}

      {/* Filter Bar + Table Card */}
      <Card>
        <div className="flex flex-col gap-3 border-b border-[#E2E8F0] p-4 lg:flex-row lg:items-center lg:justify-between">
          <div className="relative flex-1 lg:max-w-sm">
            <Search className="pointer-events-none absolute left-3 top-1/2 h-4 w-4 -translate-y-1/2 text-slate-400" />
            <Input
              type="search"
              value={searchInput}
              onChange={(e) => setSearchInput(e.target.value)}
              placeholder="Tìm mã nhân viên, tên đăng nhập, họ tên, email..."
              className="h-9 pl-9 text-xs"
            />
          </div>

          <div className="flex flex-wrap items-center gap-2.5">
            <Select
              aria-label="Lọc theo vai trò phòng ban"
              value={roleFilter}
              onChange={(e) => {
                setRoleFilter(e.target.value);
                setPage(1);
              }}
              className="h-9 w-48 text-xs"
            >
              <option value="">Tất cả vai trò phòng ban</option>
              {ROLE_LIST.map((r) => (
                <option key={r} value={r}>
                  {ROLE_METADATA[r].label}
                </option>
              ))}
            </Select>

            <Select
              aria-label="Lọc theo trạng thái"
              value={statusFilter}
              onChange={(e) => {
                setStatusFilter(e.target.value);
                setPage(1);
              }}
              className="h-9 w-40 text-xs"
            >
              <option value="">Tất cả trạng thái</option>
              <option value="Active">Đang hoạt động</option>
              <option value="Locked">Đã khóa</option>
            </Select>

            {hasFilters && (
              <Button
                variant="ghost"
                size="sm"
                onClick={() => {
                  setSearchInput('');
                  setDebouncedSearch('');
                  setRoleFilter('');
                  setStatusFilter('');
                  setPage(1);
                }}
              >
                Xóa bộ lọc
              </Button>
            )}
          </div>
        </div>

        <CardContent className="p-0">
          {listError ? (
            <div className="p-5">
              <Alert variant="danger" title="Không tải được danh sách người dùng">
                {listError}
              </Alert>
            </div>
          ) : loading ? (
            <div className="flex items-center justify-center gap-2 py-12 text-xs text-slate-500">
              <Loader2 className="h-4 w-4 animate-spin text-[#1D4ED8]" />
              <span>Đang tải danh sách tài khoản…</span>
            </div>
          ) : users.length === 0 ? (
            <div className="py-12 text-center space-y-2">
              <Users className="mx-auto h-9 w-9 text-slate-300" />
              <div className="text-sm font-semibold text-slate-700">
                Không tìm thấy tài khoản phù hợp
              </div>
              <p className="text-xs text-slate-500">
                Thử thay đổi từ khóa tìm kiếm hoặc điều chỉnh bộ lọc vai trò,
                trạng thái.
              </p>
            </div>
          ) : (
            <>
              <div className="overflow-x-auto">
                <table className="w-full border-collapse text-left">
                  <thead>
                    <tr className="border-b border-[#E2E8F0] bg-[#F8FAFC] text-xs font-semibold text-slate-600">
                      <th className="py-2.5 pl-5 pr-3 whitespace-nowrap">
                        Mã nhân viên
                      </th>
                      <th className="py-2.5 px-3">Họ tên &amp; Email</th>
                      <th className="py-2.5 px-3 whitespace-nowrap">
                        Tên đăng nhập
                      </th>
                      <th className="py-2.5 px-3 whitespace-nowrap">
                        Vai trò &amp; Phòng ban
                      </th>
                      <th className="py-2.5 px-3 whitespace-nowrap">
                        Trạng thái
                      </th>
                      <th className="py-2.5 px-3 whitespace-nowrap">Ngày tạo</th>
                      <th className="py-2.5 pl-3 pr-5 text-right whitespace-nowrap">
                        Thao tác
                      </th>
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-[#E2E8F0] text-xs">
                    {users.map((item) => {
                      const isSelf = currentUser?.id === item.id;
                      const roleMeta = getRoleMetadata(item.role);
                      const isActive = item.status === 'Active';

                      return (
                        <tr
                          key={item.id}
                          className="transition-colors hover:bg-slate-50/80"
                        >
                          <td className="py-2.5 pl-5 pr-3 font-semibold text-slate-900 whitespace-nowrap">
                            {item.employeeCode}
                          </td>
                          <td className="py-2.5 px-3">
                            <div className="flex items-center gap-1.5 font-semibold text-slate-900">
                              <span>{item.fullName}</span>
                              {isSelf && (
                                <span className="rounded bg-blue-50 px-1.5 py-0.5 text-[10px] font-bold text-[#1D4ED8]">
                                  Bạn
                                </span>
                              )}
                            </div>
                            <div className="mt-0.5 text-[11px] text-slate-500">
                              {item.email}
                            </div>
                          </td>
                          <td className="py-2.5 px-3 font-mono text-[11px] text-slate-700 whitespace-nowrap">
                            {item.username}
                          </td>
                          <td className="py-2.5 px-3 whitespace-nowrap">
                            <span
                              className={cn(
                                'inline-flex items-center rounded-md px-2 py-0.5 text-[11px] font-semibold',
                                roleMeta.badgeClass
                              )}
                            >
                              {roleMeta.label}
                            </span>
                            <div className="mt-0.5 text-[11px] text-slate-500">
                              {item.department}
                            </div>
                          </td>
                          <td className="py-2.5 px-3 whitespace-nowrap">
                            <Badge variant={isActive ? 'Active' : 'Locked'}>
                              {isActive ? 'Đang hoạt động' : 'Đã khóa'}
                            </Badge>
                          </td>
                          <td className="py-2.5 px-3 text-slate-500 whitespace-nowrap">
                            {formatDateVN(item.createdAt)}
                          </td>
                          <td className="py-2.5 pl-3 pr-5 text-right whitespace-nowrap">
                            <div className="inline-flex items-center gap-1.5">
                              <Button
                                variant="secondary"
                                size="sm"
                                onClick={() => openEditModal(item)}
                                title="Chỉnh sửa thông tin người dùng"
                              >
                                <Edit3 className="h-3.5 w-3.5" />
                                <span>Sửa</span>
                              </Button>

                              <Button
                                variant={isActive ? 'outline' : 'secondary'}
                                size="sm"
                                disabled={isSelf}
                                title={
                                  isSelf
                                    ? 'Không thể tự khóa tài khoản đang đăng nhập'
                                    : isActive
                                      ? 'Khóa tài khoản'
                                      : 'Mở khóa tài khoản'
                                }
                                onClick={() => {
                                  setStatusTarget(item);
                                  setStatusNote('');
                                  setStatusError(null);
                                }}
                                className={cn(
                                  !isSelf && isActive && 'text-[#DC2626] hover:bg-red-50 hover:text-[#DC2626] border-red-200',
                                  !isSelf && !isActive && 'text-[#16A34A] hover:bg-emerald-50 hover:text-[#16A34A] border-emerald-200'
                                )}
                              >
                                {isActive ? (
                                  <>
                                    <Lock className="h-3.5 w-3.5" />
                                    <span>Khóa</span>
                                  </>
                                ) : (
                                  <>
                                    <Unlock className="h-3.5 w-3.5" />
                                    <span>Mở khóa</span>
                                  </>
                                )}
                              </Button>
                            </div>
                          </td>
                        </tr>
                      );
                    })}
                  </tbody>
                </table>
              </div>

              {/* Pagination Footer */}
              <div className="flex flex-col gap-3 border-t border-[#E2E8F0] px-5 py-3 text-xs text-slate-600 sm:flex-row sm:items-center sm:justify-between">
                <div className="whitespace-nowrap">
                  Hiển thị <strong className="text-slate-900">{startItem}–{endItem}</strong> trong tổng số{' '}
                  <strong className="text-slate-900">{totalItems}</strong> tài khoản
                </div>

                <div className="flex items-center gap-3">
                  <div className="flex items-center gap-1.5 whitespace-nowrap">
                    <span>Số dòng:</span>
                    <Select
                      aria-label="Số dòng mỗi trang"
                      value={String(pageSize)}
                      onChange={(e) => {
                        setPageSize(Number(e.target.value));
                        setPage(1);
                      }}
                      className="h-8 w-16 text-xs"
                    >
                      <option value="10">10</option>
                      <option value="20">20</option>
                      <option value="50">50</option>
                    </Select>
                  </div>

                  <div className="flex items-center gap-1">
                    <Button
                      variant="secondary"
                      size="sm"
                      disabled={page <= 1}
                      onClick={() => setPage((p) => Math.max(1, p - 1))}
                    >
                      <ChevronLeft className="h-3.5 w-3.5" />
                      <span>Trước</span>
                    </Button>
                    <span className="px-2 font-medium text-slate-700 whitespace-nowrap">
                      Trang {page} / {totalPages}
                    </span>
                    <Button
                      variant="secondary"
                      size="sm"
                      disabled={page >= totalPages}
                      onClick={() => setPage((p) => Math.min(totalPages, p + 1))}
                    >
                      <span>Sau</span>
                      <ChevronRight className="h-3.5 w-3.5" />
                    </Button>
                  </div>
                </div>
              </div>
            </>
          )}
        </CardContent>
      </Card>

      {/* Modal Tạo / Chỉnh sửa người dùng */}
      {formOpen && (
        <div
          role="dialog"
          aria-modal="true"
          aria-labelledby="user-modal-title"
          className="fixed inset-0 z-50 flex items-center justify-center bg-slate-900/50 p-4 backdrop-blur-[1px]"
        >
          <div className="w-full max-w-xl rounded-xl border border-[#E2E8F0] bg-white shadow-xl">
            <div className="flex items-start justify-between gap-3 border-b border-[#E2E8F0] px-6 py-4">
              <div>
                <h2
                  id="user-modal-title"
                  className="text-base font-bold text-slate-900"
                >
                  {editingUser
                    ? 'Cập nhật thông tin người dùng'
                    : 'Thêm tài khoản người dùng mới'}
                </h2>
                {editingUser ? (
                  <div className="mt-1 flex flex-wrap items-center gap-1.5">
                    <span className="rounded bg-slate-100 px-2 py-0.5 text-[11px] font-semibold text-slate-700">
                      Mã NV: {editingUser.employeeCode}
                    </span>
                    <span className="rounded bg-slate-100 px-2 py-0.5 font-mono text-[11px] text-slate-700">
                      @{editingUser.username}
                    </span>
                  </div>
                ) : (
                  <p className="mt-0.5 text-xs text-slate-500">
                    Cấp tài khoản và phân quyền phòng ban cho nhân sự mới.
                  </p>
                )}
              </div>
              <button
                type="button"
                aria-label="Đóng hộp thoại"
                onClick={() => !formSaving && setFormOpen(false)}
                className="cursor-pointer rounded-md p-1 text-slate-400 hover:bg-slate-100 hover:text-slate-700"
              >
                <X className="h-4 w-4" />
              </button>
            </div>

            <form noValidate onSubmit={handleSaveUser} className="p-6 space-y-4">
              {formServerError && (
                <Alert variant="danger">{formServerError}</Alert>
              )}

              {!editingUser && (
                <div className="grid grid-cols-1 gap-3.5 sm:grid-cols-2">
                  <div>
                    <Label htmlFor="user-employeeCode" requiredMarker>
                      Mã nhân viên
                    </Label>
                    <Input
                      id="user-employeeCode"
                      placeholder="VD: NV-KD-002"
                      value={formValues.employeeCode}
                      onChange={(e) =>
                        setFormValues((prev) => ({
                          ...prev,
                          employeeCode: e.target.value.toUpperCase(),
                        }))
                      }
                      hasError={!!formErrors.employeeCode}
                    />
                    {formErrors.employeeCode && (
                      <p className="mt-1 text-xs text-[#DC2626]">
                        {formErrors.employeeCode}
                      </p>
                    )}
                  </div>

                  <div>
                    <Label htmlFor="user-username" requiredMarker>
                      Tên đăng nhập
                    </Label>
                    <Input
                      id="user-username"
                      placeholder="VD: minh.tran"
                      value={formValues.username}
                      onChange={(e) =>
                        setFormValues((prev) => ({
                          ...prev,
                          username: e.target.value,
                        }))
                      }
                      hasError={!!formErrors.username}
                    />
                    {formErrors.username && (
                      <p className="mt-1 text-xs text-[#DC2626]">
                        {formErrors.username}
                      </p>
                    )}
                  </div>
                </div>
              )}

              <div className="grid grid-cols-1 gap-3.5 sm:grid-cols-2">
                <div>
                  <Label htmlFor="user-fullName" requiredMarker>
                    Họ và tên
                  </Label>
                  <Input
                    id="user-fullName"
                    placeholder="VD: Trần Văn Minh"
                    value={formValues.fullName}
                    onChange={(e) =>
                      setFormValues((prev) => ({
                        ...prev,
                        fullName: e.target.value,
                      }))
                    }
                    hasError={!!formErrors.fullName}
                  />
                  {formErrors.fullName && (
                    <p className="mt-1 text-xs text-[#DC2626]">
                      {formErrors.fullName}
                    </p>
                  )}
                </div>

                <div>
                  <Label htmlFor="user-email" requiredMarker>
                    Email công việc
                  </Label>
                  <Input
                    id="user-email"
                    type="email"
                    placeholder="VD: minh.tran@abclogistics.vn"
                    value={formValues.email}
                    onChange={(e) =>
                      setFormValues((prev) => ({
                        ...prev,
                        email: e.target.value,
                      }))
                    }
                    hasError={!!formErrors.email}
                  />
                  {formErrors.email && (
                    <p className="mt-1 text-xs text-[#DC2626]">
                      {formErrors.email}
                    </p>
                  )}
                </div>
              </div>

              <div className="grid grid-cols-1 gap-3.5 sm:grid-cols-2">
                <div>
                  <Label htmlFor="user-role" requiredMarker>
                    Vai trò phòng ban
                  </Label>
                  <Select
                    id="user-role"
                    value={formValues.role}
                    onChange={(e) => handleRoleChange(e.target.value as UserRole)}
                    hasError={!!formErrors.role}
                  >
                    {ROLE_LIST.map((r) => (
                      <option key={r} value={r}>
                        {ROLE_METADATA[r].label}
                      </option>
                    ))}
                  </Select>
                  {formErrors.role && (
                    <p className="mt-1 text-xs text-[#DC2626]">
                      {formErrors.role}
                    </p>
                  )}
                </div>

                <div>
                  <Label htmlFor="user-department" requiredMarker>
                    Đơn vị / Phòng ban
                  </Label>
                  <Input
                    id="user-department"
                    placeholder="VD: Phòng Kinh doanh"
                    value={formValues.department}
                    onChange={(e) =>
                      setFormValues((prev) => ({
                        ...prev,
                        department: e.target.value,
                      }))
                    }
                    hasError={!!formErrors.department}
                  />
                  {formErrors.department && (
                    <p className="mt-1 text-xs text-[#DC2626]">
                      {formErrors.department}
                    </p>
                  )}
                </div>
              </div>

              <div>
                <Label htmlFor="user-password" requiredMarker={!editingUser}>
                  {editingUser
                    ? 'Đặt lại mật khẩu mới (bỏ trống nếu giữ nguyên)'
                    : 'Mật khẩu khởi tạo'}
                </Label>
                <div className="relative">
                  <Input
                    id="user-password"
                    type={showPassword ? 'text' : 'password'}
                    placeholder="Tối thiểu 8 ký tự, gồm chữ hoa, chữ thường và số"
                    className="pr-10"
                    value={formValues.password}
                    onChange={(e) =>
                      setFormValues((prev) => ({
                        ...prev,
                        password: e.target.value,
                      }))
                    }
                    hasError={!!formErrors.password}
                  />
                  <button
                    type="button"
                    onClick={() => setShowPassword((prev) => !prev)}
                    aria-label={showPassword ? 'Ẩn mật khẩu' : 'Hiện mật khẩu'}
                    className="absolute right-2.5 top-1/2 -translate-y-1/2 cursor-pointer rounded p-1 text-slate-400 hover:text-slate-700"
                  >
                    {showPassword ? (
                      <EyeOff className="h-4 w-4" />
                    ) : (
                      <Eye className="h-4 w-4" />
                    )}
                  </button>
                </div>
                {formErrors.password && (
                  <p className="mt-1 text-xs text-[#DC2626]">
                    {formErrors.password}
                  </p>
                )}
              </div>

              <div className="flex items-center justify-end gap-2.5 border-t border-[#E2E8F0] pt-4">
                <Button
                  variant="secondary"
                  disabled={formSaving}
                  onClick={() => setFormOpen(false)}
                >
                  Hủy
                </Button>
                <Button type="submit" disabled={formSaving}>
                  {formSaving ? (
                    <Loader2 className="h-4 w-4 animate-spin" />
                  ) : (
                    <CheckCircle2 className="h-4 w-4" />
                  )}
                  <span>
                    {formSaving
                      ? 'Đang lưu…'
                      : editingUser
                        ? 'Lưu thay đổi'
                        : 'Tạo tài khoản'}
                  </span>
                </Button>
              </div>
            </form>
          </div>
        </div>
      )}

      {/* Modal Khóa / Mở khóa tài khoản */}
      {statusTarget && (
        <div
          role="dialog"
          aria-modal="true"
          aria-labelledby="user-status-modal-title"
          className="fixed inset-0 z-50 flex items-center justify-center bg-slate-900/50 p-4 backdrop-blur-[1px]"
        >
          <div className="w-full max-w-md rounded-xl border border-[#E2E8F0] bg-white p-6 shadow-xl space-y-4">
            <div className="flex items-start gap-3">
              <div
                className={cn(
                  'flex h-10 w-10 shrink-0 items-center justify-center rounded-full',
                  statusTarget.status === 'Active'
                    ? 'bg-red-50 text-[#DC2626]'
                    : 'bg-emerald-50 text-[#16A34A]'
                )}
              >
                {statusTarget.status === 'Active' ? (
                  <AlertTriangle className="h-5 w-5" />
                ) : (
                  <Unlock className="h-5 w-5" />
                )}
              </div>
              <div className="min-w-0 flex-1">
                <h2
                  id="user-status-modal-title"
                  className="text-base font-bold text-slate-900"
                >
                  {statusTarget.status === 'Active'
                    ? 'Xác nhận khóa tài khoản'
                    : 'Xác nhận mở khóa tài khoản'}
                </h2>
                <p className="mt-1 text-xs leading-relaxed text-slate-600">
                  {statusTarget.status === 'Active'
                    ? `Tài khoản ${statusTarget.fullName} (${statusTarget.username}) sẽ bị thu hồi quyền truy cập ngay lập tức.`
                    : `Khôi phục quyền đăng nhập và thao tác cho tài khoản ${statusTarget.fullName} (${statusTarget.username}).`}
                </p>
              </div>
            </div>

            {statusError && <Alert variant="danger">{statusError}</Alert>}

            <div>
              <Label htmlFor="user-status-note">Lý do / Ghi chú kiểm toán</Label>
              <Textarea
                id="user-status-note"
                rows={2}
                placeholder="Nhập lý do thay đổi trạng thái tài khoản (không bắt buộc)..."
                value={statusNote}
                onChange={(e) => setStatusNote(e.target.value)}
              />
            </div>

            <div className="flex items-center justify-end gap-2.5 pt-2">
              <Button
                variant="secondary"
                disabled={statusSaving}
                onClick={() => setStatusTarget(null)}
              >
                Hủy
              </Button>
              <Button
                variant={statusTarget.status === 'Active' ? 'danger' : 'default'}
                disabled={statusSaving}
                onClick={() => void handleConfirmStatusChange()}
              >
                {statusSaving && <Loader2 className="h-4 w-4 animate-spin" />}
                <span>
                  {statusTarget.status === 'Active'
                    ? 'Khóa tài khoản'
                    : 'Mở khóa tài khoản'}
                </span>
              </Button>
            </div>
          </div>
        </div>
      )}
    </div>
  );
};
