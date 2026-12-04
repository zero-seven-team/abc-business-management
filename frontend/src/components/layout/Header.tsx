import React, { useEffect, useRef, useState } from 'react';
import { Link, useLocation, useNavigate } from 'react-router-dom';
import {
  Home,
  ChevronRight,
  Search,
  ChevronDown,
  Menu,
  LogOut,
  Building2,
  User as UserIcon,
} from 'lucide-react';
import { useAuth } from '@/context/AuthContext';
import { getInitials, getRoleMetadata } from '@/types/auth';

interface BreadcrumbMeta {
  section: string;
  sectionTo?: string;
  current: string;
}

function getBreadcrumbMeta(pathname: string): BreadcrumbMeta {
  if (pathname === '/') {
    return {
      section: 'Trang chủ',
      current: 'Tổng quan công việc',
    };
  }
  if (pathname === '/contracts/new') {
    return {
      section: 'Quản lý hợp đồng',
      sectionTo: '/contracts',
      current: 'Tạo hợp đồng mới',
    };
  }
  if (/^\/contracts\/[^/]+\/edit$/.test(pathname)) {
    return {
      section: 'Quản lý hợp đồng',
      sectionTo: '/contracts',
      current: 'Chỉnh sửa hợp đồng',
    };
  }
  if (/^\/contracts\/[^/]+$/.test(pathname)) {
    return {
      section: 'Quản lý hợp đồng',
      sectionTo: '/contracts',
      current: 'Chi tiết hợp đồng',
    };
  }
  if (pathname.startsWith('/contracts')) {
    return {
      section: 'Quản lý hợp đồng',
      current: 'Danh sách hợp đồng',
    };
  }
  if (pathname.startsWith('/customers')) {
    return {
      section: 'Khách hàng & Đối tác',
      current: 'Danh mục khách hàng',
    };
  }
  if (pathname.startsWith('/audit-logs')) {
    return {
      section: 'Giám sát hệ thống',
      current: 'Nhật ký hệ thống',
    };
  }
  if (pathname.startsWith('/admin/users')) {
    return {
      section: 'Quản trị hệ thống',
      current: 'Người dùng & Phân quyền',
    };
  }
  return {
    section: 'Không gian làm việc',
    current: 'Tổng quan nghiệp vụ',
  };
}

interface HeaderProps {
  onOpenMenu?: () => void;
}

export const Header: React.FC<HeaderProps> = ({ onOpenMenu }) => {
  const location = useLocation();
  const navigate = useNavigate();
  const { user, logout } = useAuth();
  const breadcrumb = getBreadcrumbMeta(location.pathname);

  const [searchTerm, setSearchTerm] = useState('');
  const [menuOpen, setMenuOpen] = useState(false);
  const dropdownRef = useRef<HTMLDivElement>(null);

  useEffect(() => {
    const handleOutsideClick = (event: MouseEvent) => {
      if (
        dropdownRef.current &&
        !dropdownRef.current.contains(event.target as Node)
      ) {
        setMenuOpen(false);
      }
    };
    if (menuOpen) {
      document.addEventListener('mousedown', handleOutsideClick);
    }
    return () => document.removeEventListener('mousedown', handleOutsideClick);
  }, [menuOpen]);

  const handleQuickSearchSubmit = (event: React.FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    const trimmed = searchTerm.trim();
    if (trimmed) {
      navigate(`/contracts?search=${encodeURIComponent(trimmed)}`);
    } else {
      navigate('/contracts');
    }
  };

  const roleMeta = getRoleMetadata(user?.role);

  return (
    <header className="sticky top-0 z-20 flex h-14 w-full items-center justify-between gap-4 border-b border-[#E2E8F0] bg-[#FFFFFF] px-6">
      <div className="flex min-w-0 items-center gap-2">
        <button
          type="button"
          aria-label="Mở menu điều hướng"
          onClick={onOpenMenu}
          className="flex h-8 w-8 shrink-0 items-center justify-center rounded-lg text-slate-600 hover:bg-slate-100 md:hidden"
        >
          <Menu className="h-4.5 w-4.5" />
        </button>

        {/* Dynamic Breadcrumb */}
        <nav
          aria-label="Breadcrumb"
          className="flex items-center gap-2 text-xs whitespace-nowrap"
        >
          <Link
            to="/"
            className="flex h-7 w-7 shrink-0 items-center justify-center rounded-md text-slate-400 transition-colors hover:bg-slate-100 hover:text-slate-700"
            title="Về trang chủ"
          >
            <Home className="h-4 w-4" />
          </Link>
          <ChevronRight className="h-3.5 w-3.5 shrink-0 text-slate-300" />
          {breadcrumb.sectionTo ? (
            <Link
              to={breadcrumb.sectionTo}
              className="font-medium text-slate-500 whitespace-nowrap transition-colors hover:text-[#1D4ED8]"
            >
              {breadcrumb.section}
            </Link>
          ) : (
            <span className="font-medium text-slate-500 whitespace-nowrap">
              {breadcrumb.section}
            </span>
          )}
          <span className="text-slate-300">/</span>
          <span className="font-semibold text-slate-700 whitespace-nowrap">
            {breadcrumb.current}
          </span>
        </nav>
      </div>

      {/* Center Search Bar */}
      <form
        onSubmit={handleQuickSearchSubmit}
        className="hidden w-72 items-center md:flex lg:w-96"
      >
        <div className="relative w-full">
          <Search className="pointer-events-none absolute left-3 top-1/2 h-4 w-4 -translate-y-1/2 text-slate-400" />
          <input
            type="search"
            value={searchTerm}
            onChange={(e) => setSearchTerm(e.target.value)}
            placeholder="Tìm mã hợp đồng, tên hợp đồng, khách hàng..."
            aria-label="Tìm kiếm nhanh hợp đồng"
            className="h-9 w-full rounded-lg border border-[#E2E8F0] bg-[#F8FAFC] pl-9 pr-3 text-xs text-slate-800 placeholder:text-slate-400 focus:border-[#1D4ED8] focus:bg-white focus:outline-none"
          />
        </div>
      </form>

      {/* Right User Menu */}
      <div
        ref={dropdownRef}
        className="relative flex shrink-0 items-center whitespace-nowrap"
      >
        <button
          type="button"
          onClick={() => setMenuOpen((prev) => !prev)}
          data-testid="header-user-profile"
          aria-expanded={menuOpen}
          className="flex cursor-pointer items-center gap-2.5 rounded-lg py-1 pl-1.5 pr-2 transition-colors hover:bg-slate-100 whitespace-nowrap"
        >
          <div className="flex h-8 w-8 shrink-0 items-center justify-center rounded-full bg-blue-100 text-xs font-bold text-[#1D4ED8]">
            {getInitials(user?.fullName)}
          </div>
          <div className="text-left whitespace-nowrap">
            <div className="text-xs font-bold leading-tight text-slate-900 whitespace-nowrap">
              {user?.fullName || 'Người dùng'}
            </div>
            <div className="text-[11px] leading-tight text-slate-500 whitespace-nowrap">
              {roleMeta.shortTitle}
              {user?.employeeCode ? ` (${user.employeeCode})` : ''}
            </div>
          </div>
          <ChevronDown className="ml-0.5 h-3.5 w-3.5 shrink-0 text-slate-400" />
        </button>

        {menuOpen && (
          <div
            role="menu"
            className="absolute right-0 top-12 z-30 w-64 rounded-xl border border-[#E2E8F0] bg-white p-2 shadow-lg"
          >
            <div className="rounded-lg bg-[#F8FAFC] px-3 py-2.5">
              <div className="flex items-center gap-2 text-xs font-semibold text-slate-900">
                <UserIcon className="h-3.5 w-3.5 text-slate-400" />
                <span className="truncate">{user?.fullName}</span>
              </div>
              <div className="mt-1 truncate text-[11px] text-slate-500">
                {user?.email}
              </div>
              <div className="mt-1.5 flex items-center gap-1.5 text-[11px] font-medium text-slate-600">
                <Building2 className="h-3.5 w-3.5 shrink-0 text-[#1D4ED8]" />
                <span className="truncate">
                  {user?.department || roleMeta.defaultDepartment}
                </span>
              </div>
            </div>

            <div className="my-1.5 h-px bg-[#E2E8F0]" />

            <button
              type="button"
              role="menuitem"
              data-testid="btn-logout"
              onClick={() => {
                setMenuOpen(false);
                logout();
              }}
              className="flex w-full cursor-pointer items-center gap-2 rounded-lg px-3 py-2 text-xs font-semibold text-[#DC2626] transition-colors hover:bg-red-50"
            >
              <LogOut className="h-4 w-4" />
              <span>Đăng xuất</span>
            </button>
          </div>
        )}
      </div>
    </header>
  );
};
