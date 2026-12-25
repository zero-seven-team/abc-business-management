import React, { useEffect, useState } from 'react';
import { NavLink, useLocation } from 'react-router-dom';
import {
  Activity,
  Bell,
  Home,
  Users,
  FileText,
  FilePlus2,
  Files,
  History,
  Settings,
  ChevronDown,
  Building2,
  ClipboardCheck,
  GitBranch,
  PackageCheck,
  ReceiptText,
  ShieldCheck,
  X,
} from 'lucide-react';
import { AbcBrandMark } from '@/components/brand/AbcBrandMark';
import { cn } from '@/lib/utils';
import { useAuth } from '@/context/AuthContext';
import { getRoleMetadata } from '@/types/auth';
import {
  APPROVALS_UPDATED_EVENT,
  getPendingApprovals,
} from '@/services/approvalService';
import {
  NOTIFICATIONS_UPDATED_EVENT,
  getUnreadNotificationCount,
} from '@/services/notificationService';
import { formatUnreadBadgeCount } from '@/types/notification';

interface SidebarProps {
  open?: boolean;
  onClose?: () => void;
}

export const Sidebar: React.FC<SidebarProps> = ({ open = false, onClose }) => {
  const location = useLocation();
  const { user, hasRole } = useAuth();
  const isContractSection = location.pathname.startsWith('/contracts');
  const isAdminSection = location.pathname.startsWith('/admin');
  const [contractsOpen, setContractsOpen] = useState<boolean>(true);
  const [adminOpen, setAdminOpen] = useState<boolean>(() => isAdminSection);

  useEffect(() => {
    if (isAdminSection) {
      setAdminOpen(true);
    }
  }, [isAdminSection]);
  const [pendingApprovalCount, setPendingApprovalCount] = useState<number>(0);
  const [unreadNotificationCount, setUnreadNotificationCount] =
    useState<number>(0);

  const canCreateContract = hasRole('Sales', 'Admin');
  const canViewAuditLogs = hasRole('Management', 'Admin');
  const isAdmin = hasRole('Admin');
  const roleMeta = getRoleMetadata(user?.role);

  useEffect(() => {
    if (!user) {
      setPendingApprovalCount(0);
      setUnreadNotificationCount(0);
      return;
    }

    let cancelled = false;
    const fetchApprovalCount = () => {
      getPendingApprovals({ page: 1, pageSize: 1 })
        .then((res) => {
          if (!cancelled) {
            setPendingApprovalCount(res.totalItems);
          }
        })
        .catch(() => {
          // Không chặn điều hướng nếu tải đếm chờ duyệt lỗi tạm thời
        });
    };

    const fetchNotificationCount = () => {
      getUnreadNotificationCount()
        .then((res) => {
          if (!cancelled) {
            setUnreadNotificationCount(res.unreadCount);
          }
        })
        .catch(() => {
          // Không chặn điều hướng nếu tải đếm thông báo lỗi tạm thời
        });
    };

    fetchApprovalCount();
    fetchNotificationCount();

    const handleApprovalRefresh = () => {
      fetchApprovalCount();
      fetchNotificationCount();
    };
    const handleNotificationRefresh = () => {
      fetchNotificationCount();
    };

    window.addEventListener(APPROVALS_UPDATED_EVENT, handleApprovalRefresh);
    window.addEventListener(
      NOTIFICATIONS_UPDATED_EVENT,
      handleNotificationRefresh
    );
    return () => {
      cancelled = true;
      window.removeEventListener(
        APPROVALS_UPDATED_EVENT,
        handleApprovalRefresh
      );
      window.removeEventListener(
        NOTIFICATIONS_UPDATED_EVENT,
        handleNotificationRefresh
      );
    };
  }, [user, location.pathname]);

  const unreadBadgeText = formatUnreadBadgeCount(unreadNotificationCount);

  return (
    <aside
      className={cn(
        'fixed inset-y-0 left-0 z-40 w-[240px] shrink-0 flex-col bg-[#0F172A] text-slate-300 select-none md:flex',
        open ? 'flex' : 'hidden'
      )}
      aria-label="Thanh điều hướng chính"
    >
      {/* Brand Logo */}
      <div className="flex h-14 shrink-0 items-center gap-2.5 border-b border-white/[0.08] px-4">
        <AbcBrandMark className="h-8 w-8" />
        <div className="min-w-0 flex-1">
          <div className="truncate text-[13.5px] font-semibold leading-tight text-white">
            ABC Logistics
          </div>
          <div className="truncate text-[11px] font-normal leading-tight text-slate-400">
            Quản trị kinh doanh
          </div>
        </div>
        <button
          type="button"
          aria-label="Đóng menu"
          onClick={onClose}
          className="rounded-md p-1 text-slate-400 hover:bg-slate-800 hover:text-white md:hidden"
        >
          <X className="h-4 w-4" strokeWidth={1.75} />
        </button>
      </div>

      {/* Navigation */}
      <div className="sidebar-scroll flex-1 overflow-y-auto px-3 py-2.5">
        <div>
          <div className="mb-1 px-2.5 text-[11px] font-medium text-slate-400">
            Không gian làm việc
          </div>

          <nav className="sidebar-scroll space-y-0.5">
            {/* Trang chủ - Tổng quan công việc */}
            <NavLink
              to="/"
              end
              className={({ isActive }) =>
                cn(
                  'flex h-8.5 items-center gap-2.5 rounded-lg px-2.5 text-[13px] font-medium transition-colors whitespace-nowrap',
                  isActive
                    ? 'bg-[#1D4ED8] text-white shadow-[inset_0_1px_0_rgba(255,255,255,0.14)]'
                    : 'text-slate-300 hover:bg-white/[0.06] hover:text-white'
                )
              }
            >
              <Home className="h-4 w-4 shrink-0" strokeWidth={1.65} />
              <span>Tổng quan công việc</span>
            </NavLink>

            {/* Quản lý hợp đồng */}
            <div className="space-y-0.5">
              <button
                type="button"
                onClick={() => setContractsOpen((prev) => !prev)}
                className={cn(
                  'flex h-8.5 w-full cursor-pointer items-center justify-between rounded-lg px-2.5 text-[13px] font-medium transition-colors whitespace-nowrap',
                  isContractSection
                    ? 'bg-white/[0.08] text-white'
                    : 'text-slate-300 hover:bg-white/[0.06] hover:text-white'
                )}
              >
                <span className="flex items-center gap-2.5">
                  <FileText className="h-4 w-4 shrink-0" strokeWidth={1.65} />
                  <span>Quản lý hợp đồng</span>
                </span>
                <ChevronDown
                  className={cn(
                    'h-3.5 w-3.5 text-slate-400 transition-transform duration-150',
                    contractsOpen && 'rotate-180'
                  )}
                  strokeWidth={1.75}
                />
              </button>

              {contractsOpen && (
                <div className="ml-4 space-y-0.5 border-l border-white/[0.08] pl-2.5 pt-0.5">
                  <NavLink
                    to="/contracts"
                    end
                    className={({ isActive }) =>
                      cn(
                        'flex h-8 items-center gap-2 rounded-lg px-2.5 text-xs font-medium transition-colors whitespace-nowrap',
                        isActive
                          ? 'bg-[#1D4ED8] text-white shadow-[inset_0_1px_0_rgba(255,255,255,0.14)]'
                          : 'text-slate-400 hover:bg-white/[0.06] hover:text-slate-100'
                      )
                    }
                  >
                    <Files className="h-3.5 w-3.5 shrink-0" strokeWidth={1.65} />
                    <span>Danh sách hợp đồng</span>
                  </NavLink>

                  {canCreateContract && (
                    <NavLink
                      to="/contracts/new"
                      className={({ isActive }) =>
                        cn(
                          'flex h-8 items-center gap-2 rounded-lg px-2.5 text-xs font-medium transition-colors whitespace-nowrap',
                          isActive
                            ? 'bg-[#1D4ED8] text-white shadow-[inset_0_1px_0_rgba(255,255,255,0.14)]'
                            : 'text-slate-400 hover:bg-white/[0.06] hover:text-slate-100'
                        )
                      }
                    >
                      <FilePlus2
                        className="h-3.5 w-3.5 shrink-0"
                        strokeWidth={1.65}
                      />
                      <span>Tạo hợp đồng mới</span>
                    </NavLink>
                  )}
                </div>
              )}
            </div>

            {/* Bảng giá dịch vụ */}
            <NavLink
              to="/price-lists"
              className={({ isActive }) =>
                cn(
                  'flex h-8.5 items-center gap-2.5 rounded-lg px-2.5 text-[13px] font-medium transition-colors whitespace-nowrap',
                  isActive
                    ? 'bg-[#1D4ED8] text-white shadow-[inset_0_1px_0_rgba(255,255,255,0.14)]'
                    : 'text-slate-300 hover:bg-white/[0.06] hover:text-white'
                )
              }
            >
              <ReceiptText className="h-4 w-4 shrink-0" strokeWidth={1.65} />
              <span>Bảng giá dịch vụ</span>
            </NavLink>

            {/* Sản lượng thực tế */}
            <NavLink
              to="/actual-volumes"
              className={({ isActive }) =>
                cn(
                  'flex h-8.5 items-center gap-2.5 rounded-lg px-2.5 text-[13px] font-medium transition-colors whitespace-nowrap',
                  isActive
                    ? 'bg-[#1D4ED8] text-white shadow-[inset_0_1px_0_rgba(255,255,255,0.14)]'
                    : 'text-slate-300 hover:bg-white/[0.06] hover:text-white'
                )
              }
            >
              <PackageCheck className="h-4 w-4 shrink-0" strokeWidth={1.65} />
              <span>Sản lượng thực tế</span>
            </NavLink>

            {/* Chờ tôi duyệt */}
            <NavLink
              to="/approvals"
              className={({ isActive }) =>
                cn(
                  'flex h-8.5 items-center justify-between gap-2 rounded-lg px-2.5 text-[13px] font-medium transition-colors whitespace-nowrap',
                  isActive
                    ? 'bg-[#1D4ED8] text-white shadow-[inset_0_1px_0_rgba(255,255,255,0.14)]'
                    : 'text-slate-300 hover:bg-white/[0.06] hover:text-white'
                )
              }
            >
              <span className="flex items-center gap-2.5">
                <ClipboardCheck
                  className="h-4 w-4 shrink-0"
                  strokeWidth={1.65}
                />
                <span>Chờ tôi duyệt</span>
              </span>
              {pendingApprovalCount > 0 && (
                <span
                  data-testid="sidebar-pending-approval-badge"
                  className="rounded-full bg-amber-500/20 px-1.5 py-0.5 font-mono text-[10.5px] font-semibold text-amber-300 tabular-nums"
                >
                  {pendingApprovalCount}
                </span>
              )}
            </NavLink>

            {/* Thông báo */}
            <NavLink
              to="/notifications"
              className={({ isActive }) =>
                cn(
                  'flex h-8.5 items-center justify-between gap-2 rounded-lg px-2.5 text-[13px] font-medium transition-colors whitespace-nowrap',
                  isActive
                    ? 'bg-[#1D4ED8] text-white shadow-[inset_0_1px_0_rgba(255,255,255,0.14)]'
                    : 'text-slate-300 hover:bg-white/[0.06] hover:text-white'
                )
              }
            >
              <span className="flex items-center gap-2.5">
                <Bell className="h-4 w-4 shrink-0" strokeWidth={1.65} />
                <span>Thông báo</span>
              </span>
              {unreadBadgeText && (
                <span
                  data-testid="sidebar-unread-notification-badge"
                  className="rounded-full bg-rose-500/25 px-1.5 py-0.5 font-mono text-[10.5px] font-semibold text-rose-200 tabular-nums"
                >
                  {unreadBadgeText}
                </span>
              )}
            </NavLink>

            {/* Khách hàng & Đối tác */}
            <NavLink
              to="/customers"
              className={({ isActive }) =>
                cn(
                  'flex h-8.5 items-center gap-2.5 rounded-lg px-2.5 text-[13px] font-medium transition-colors whitespace-nowrap',
                  isActive
                    ? 'bg-[#1D4ED8] text-white shadow-[inset_0_1px_0_rgba(255,255,255,0.14)]'
                    : 'text-slate-300 hover:bg-white/[0.06] hover:text-white'
                )
              }
            >
              <Users className="h-4 w-4 shrink-0" strokeWidth={1.65} />
              <span>Khách hàng &amp; Đối tác</span>
            </NavLink>

            {/* Giám sát — Ban Giám đốc & Quản trị */}
            {canViewAuditLogs && (
              <div className="space-y-0.5 pt-2.5">
                <div className="mb-1 px-2.5 text-[11px] font-medium text-slate-400">
                  Giám sát
                </div>
                <NavLink
                  to="/audit-logs"
                  className={({ isActive }) =>
                    cn(
                      'flex h-8.5 items-center gap-2.5 rounded-lg px-2.5 text-[13px] font-medium transition-colors whitespace-nowrap',
                      isActive
                        ? 'bg-[#1D4ED8] text-white shadow-[inset_0_1px_0_rgba(255,255,255,0.14)]'
                        : 'text-slate-300 hover:bg-white/[0.06] hover:text-white'
                    )
                  }
                >
                  <History className="h-4 w-4 shrink-0" strokeWidth={1.65} />
                  <span>Nhật ký hệ thống</span>
                </NavLink>
              </div>
            )}

            {/* Hệ thống / Quản trị — Chỉ Quản trị hệ thống */}
            {isAdmin && (
              <div className="space-y-0.5 pt-2.5">
                <div className="mb-1 px-2.5 text-[11px] font-medium text-slate-400">
                  Hệ thống
                </div>
                <button
                  type="button"
                  onClick={() => setAdminOpen((prev) => !prev)}
                  className={cn(
                    'flex h-8.5 w-full cursor-pointer items-center justify-between rounded-lg px-2.5 text-[13px] font-medium transition-colors whitespace-nowrap',
                    isAdminSection
                      ? 'bg-white/[0.08] text-white'
                      : 'text-slate-300 hover:bg-white/[0.06] hover:text-white'
                  )}
                >
                  <span className="flex items-center gap-2.5">
                    <Settings className="h-4 w-4 shrink-0" strokeWidth={1.65} />
                    <span>Quản trị</span>
                  </span>
                  <ChevronDown
                    className={cn(
                      'h-3.5 w-3.5 text-slate-400 transition-transform duration-150',
                      adminOpen && 'rotate-180'
                    )}
                    strokeWidth={1.75}
                  />
                </button>
                {adminOpen && (
                  <div className="ml-4 space-y-0.5 border-l border-white/[0.08] pl-2.5 pt-0.5">
                    <NavLink
                      to="/admin/users"
                      className={({ isActive }) =>
                        cn(
                          'flex h-8 items-center gap-2 rounded-lg px-2.5 text-xs font-medium transition-colors whitespace-nowrap',
                          isActive
                            ? 'bg-[#1D4ED8] text-white shadow-[inset_0_1px_0_rgba(255,255,255,0.14)]'
                            : 'text-slate-400 hover:bg-white/[0.06] hover:text-slate-100'
                        )
                      }
                    >
                      <ShieldCheck
                        className="h-3.5 w-3.5 shrink-0"
                        strokeWidth={1.65}
                      />
                      <span>Người dùng &amp; Phân quyền</span>
                    </NavLink>
                    <NavLink
                      to="/admin/workflows"
                      className={({ isActive }) =>
                        cn(
                          'flex h-8 items-center gap-2 rounded-lg px-2.5 text-xs font-medium transition-colors whitespace-nowrap',
                          isActive
                            ? 'bg-[#1D4ED8] text-white shadow-[inset_0_1px_0_rgba(255,255,255,0.14)]'
                            : 'text-slate-400 hover:bg-white/[0.06] hover:text-slate-100'
                        )
                      }
                    >
                      <GitBranch
                        className="h-3.5 w-3.5 shrink-0"
                        strokeWidth={1.65}
                      />
                      <span>Loại hồ sơ &amp; Quy trình</span>
                    </NavLink>
                    <NavLink
                      to="/admin/outbox"
                      className={({ isActive }) =>
                        cn(
                          'flex h-8 items-center gap-2 rounded-lg px-2.5 text-xs font-medium transition-colors whitespace-nowrap',
                          isActive
                            ? 'bg-[#1D4ED8] text-white shadow-[inset_0_1px_0_rgba(255,255,255,0.14)]'
                            : 'text-slate-400 hover:bg-white/[0.06] hover:text-slate-100'
                        )
                      }
                    >
                      <Activity
                        className="h-3.5 w-3.5 shrink-0"
                        strokeWidth={1.65}
                      />
                      <span>Giám sát sự kiện</span>
                    </NavLink>
                  </div>
                )}
              </div>
            )}
          </nav>
        </div>
      </div>

      {/* Department Info */}
      <div className="shrink-0 border-t border-white/[0.08] p-2.5">
        <div
          className="flex items-center justify-between gap-2 rounded-lg border border-white/[0.08] bg-white/[0.04] px-2.5 py-2"
          data-testid="sidebar-department-badge"
        >
          <div className="flex min-w-0 items-center gap-2 text-xs font-medium text-slate-200">
            <Building2
              className="h-3.5 w-3.5 shrink-0 text-slate-400"
              strokeWidth={1.65}
            />
            <span className="truncate">
              {user?.department || roleMeta.defaultDepartment}
            </span>
          </div>
          <span
            className={cn(
              'shrink-0 rounded px-1.5 py-0.5 font-mono text-[10px] font-medium',
              roleMeta.sidebarChipClass
            )}
          >
            {roleMeta.departmentCode}
          </span>
        </div>
      </div>
    </aside>
  );
};
