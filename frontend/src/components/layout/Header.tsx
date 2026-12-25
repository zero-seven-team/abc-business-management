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
import { NotificationBell } from '@/components/layout/NotificationBell';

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
  if (pathname === '/price-lists/new') {
    return {
      section: 'Bảng giá dịch vụ',
      sectionTo: '/price-lists',
      current: 'Tạo bảng giá mới',
    };
  }
  if (/^\/price-lists\/[^/]+\/edit$/.test(pathname)) {
    return {
      section: 'Bảng giá dịch vụ',
      sectionTo: '/price-lists',
      current: 'Chỉnh sửa bảng giá',
    };
  }
  if (/^\/price-lists\/[^/]+$/.test(pathname)) {
    return {
      section: 'Bảng giá dịch vụ',
      sectionTo: '/price-lists',
      current: 'Chi tiết bảng giá',
    };
  }
  if (pathname.startsWith('/price-lists')) {
    return {
      section: 'Bảng giá dịch vụ',
      current: 'Danh sách bảng giá',
    };
  }
  if (pathname === '/actual-volumes/new') {
    return {
      section: 'Sản lượng thực tế',
      sectionTo: '/actual-volumes',
      current: 'Ghi nhận kỳ mới',
    };
  }
  if (/^\/actual-volumes\/[^/]+\/edit$/.test(pathname)) {
    return {
      section: 'Sản lượng thực tế',
      sectionTo: '/actual-volumes',
      current: 'Chỉnh sửa sản lượng',
    };
  }
  if (/^\/actual-volumes\/[^/]+$/.test(pathname)) {
    return {
      section: 'Sản lượng thực tế',
      sectionTo: '/actual-volumes',
      current: 'Chi tiết kỳ sản lượng',
    };
  }
  if (pathname.startsWith('/actual-volumes')) {
    return {
      section: 'Sản lượng thực tế',
      current: 'Danh sách kỳ sản lượng',
    };
  }
  if (/^\/customers\/[^/]+$/.test(pathname)) {
    return {
      section: 'Khách hàng & Đối tác',
      sectionTo: '/customers',
      current: 'Hồ sơ khách hàng',
    };
  }
  if (pathname.startsWith('/customers')) {
    return {
      section: 'Khách hàng & Đối tác',
      current: 'Danh mục khách hàng',
    };
  }
  if (pathname.startsWith('/approvals')) {
    return {
      section: 'Phê duyệt',
      current: 'Chờ tôi duyệt',
    };
  }
  if (pathname.startsWith('/notifications')) {
    return {
      section: 'Trang chủ',
      sectionTo: '/',
      current: 'Thông báo của tôi',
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
  if (pathname.startsWith('/admin/workflows')) {
    return {
      section: 'Quản trị hệ thống',
      current: 'Loại hồ sơ & Quy trình duyệt',
    };
  }
  if (pathname.startsWith('/admin/outbox')) {
    return {
      section: 'Quản trị hệ thống',
      current: 'Giám sát sự kiện',
    };
  }
  return {
    section: 'Không gian làm việc',
    current: 'Tổng quan nghiệp vụ',
  };
}

function shouldShowQuickSearch(pathname: string): boolean {
  if (pathname === '/') return true;
  if (pathname === '/contracts/new') return true;
  if (/^\/contracts\/[^/]+(\/edit)?$/.test(pathname)) return true;
  return false;
}

interface HeaderProps {
  onOpenMenu?: () => void;
}

export const Header: React.FC<HeaderProps> = ({ onOpenMenu }) => {
  const location = useLocation();
  const navigate = useNavigate();
  const { user, logout } = useAuth();
  const breadcrumb = getBreadcrumbMeta(location.pathname);
  const showQuickSearch = shouldShowQuickSearch(location.pathname);

  const [searchTerm, setSearchTerm] = useState('');
  const [menuOpen, setMenuOpen] = useState(false);
  const dropdownRef = useRef<HTMLDivElement>(null);

  useEffect(() => {
    setSearchTerm('');
    setMenuOpen(false);
  }, [location.pathname]);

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
    <header className="sticky top-0 z-20 flex h-14 w-full items-center justify-between gap-3 border-b border-slate-200/90 bg-[#FFFFFF] px-4 sm:px-6">
      <div className="flex min-w-0 flex-1 items-center gap-2 overflow-hidden">
        <button
          type="button"
          aria-label="Mở menu điều hướng"
          onClick={onOpenMenu}
          className="flex h-8 w-8 shrink-0 items-center justify-center rounded-lg text-slate-600 hover:bg-slate-100 md:hidden"
        >
          <Menu className="h-4.5 w-4.5" strokeWidth={1.75} />
        </button>

        {/* Dynamic Breadcrumb */}
        <nav
          aria-label="Breadcrumb"
          className="flex min-w-0 items-center gap-1.5 text-xs whitespace-nowrap"
        >
          <Link
            to="/"
            className="flex h-7 w-7 shrink-0 items-center justify-center rounded-md text-slate-400 transition-colors hover:bg-slate-100 hover:text-slate-700"
            title="Về trang chủ"
          >
            <Home className="h-4 w-4" strokeWidth={1.65} />
          </Link>
          <ChevronRight
            className="hidden h-3.5 w-3.5 shrink-0 text-slate-300 sm:inline"
            strokeWidth={1.75}
          />
          {breadcrumb.sectionTo ? (
            <Link
              to={breadcrumb.sectionTo}
              className="hidden font-normal text-slate-500 whitespace-nowrap transition-colors hover:text-[#1D4ED8] sm:inline"
            >
              {breadcrumb.section}
            </Link>
          ) : (
            <span className="hidden font-normal text-slate-500 whitespace-nowrap sm:inline">
              {breadcrumb.section}
            </span>
          )}
          <span className="hidden text-slate-300 sm:inline">/</span>
          <span className="truncate font-medium text-slate-800 whitespace-nowrap">
            {breadcrumb.current}
          </span>
        </nav>
      </div>

      {/* Center Search Bar — chỉ hiện ở Trang chủ và màn hình Chi tiết/Biểu mẫu để tránh lặp thanh tìm kiếm */}
      {showQuickSearch && (
        <form
          onSubmit={handleQuickSearchSubmit}
          className="hidden w-60 shrink-0 items-center lg:flex xl:w-80"
        >
          <div className="relative w-full">
            <Search
              className="pointer-events-none absolute left-3 top-1/2 h-4 w-4 -translate-y-1/2 text-slate-400"
              strokeWidth={1.65}
            />
            <input
              type="search"
              value={searchTerm}
              onChange={(e) => setSearchTerm(e.target.value)}
              placeholder="Tìm nhanh mã hợp đồng, khách hàng..."
              aria-label="Tìm kiếm nhanh hợp đồng"
              className="h-8.5 w-full rounded-lg border border-slate-200/90 bg-[#F8FAFC] pl-9 pr-3 text-xs text-slate-800 placeholder:text-slate-400 transition-colors focus:border-[#1D4ED8] focus:bg-white focus:outline-none focus:ring-2 focus:ring-[#1D4ED8]/15"
            />
          </div>
        </form>
      )}

      {/* Right Actions: Notification Bell + User Profile */}
      <div className="flex shrink-0 items-center gap-1.5 whitespace-nowrap">
        <NotificationBell />

        <div
          ref={dropdownRef}
          className="relative flex shrink-0 items-center whitespace-nowrap"
        >
          <button
            type="button"
            onClick={() => setMenuOpen((prev) => !prev)}
            data-testid="header-user-profile"
            aria-expanded={menuOpen}
            className="flex cursor-pointer items-center gap-2 rounded-lg py-1 pl-1.5 pr-2 transition-colors hover:bg-slate-100 whitespace-nowrap"
          >
            <div className="flex h-7.5 w-7.5 shrink-0 items-center justify-center rounded-full border border-blue-200/80 bg-blue-50 text-[11px] font-semibold text-[#1D4ED8]">
              {getInitials(user?.fullName)}
            </div>
            <div className="hidden text-left whitespace-nowrap sm:block">
              <div className="text-xs font-medium leading-tight text-slate-900 whitespace-nowrap">
                {user?.fullName || 'Người dùng'}
              </div>
              <div className="mt-0.5 flex items-center gap-1 text-[11px] leading-tight text-slate-500 whitespace-nowrap">
                <span>{roleMeta.shortTitle}</span>
                {user?.employeeCode && (
                  <span className="font-mono text-[10.5px] text-slate-400">
                    {user.employeeCode}
                  </span>
                )}
              </div>
            </div>
            <ChevronDown
              className="h-3.5 w-3.5 shrink-0 text-slate-400"
              strokeWidth={1.75}
            />
          </button>

          {menuOpen && (
            <div
              role="menu"
              className="absolute right-0 top-12 z-30 w-64 rounded-xl border border-slate-200/90 bg-white p-2 shadow-[0_8px_24px_rgba(15,23,42,0.08)]"
            >
              <div className="rounded-lg bg-[#F8FAFC] px-3 py-2.5">
                <div className="flex items-center gap-2 text-xs font-medium text-slate-900">
                  <UserIcon
                    className="h-3.5 w-3.5 text-slate-400"
                    strokeWidth={1.65}
                  />
                  <span className="truncate">{user?.fullName}</span>
                </div>
                <div className="mt-1 truncate text-[11px] text-slate-500">
                  {user?.email}
                </div>
                <div className="mt-1.5 flex items-center gap-1.5 text-[11px] font-normal text-slate-600">
                  <Building2
                    className="h-3.5 w-3.5 shrink-0 text-slate-400"
                    strokeWidth={1.65}
                  />
                  <span className="truncate">
                    {user?.department || roleMeta.defaultDepartment}
                  </span>
                </div>
              </div>

              <div className="my-1.5 h-px bg-slate-200/80" />

              <button
                type="button"
                role="menuitem"
                data-testid="btn-logout"
                onClick={() => {
                  setMenuOpen(false);
                  logout();
                }}
                className="flex w-full cursor-pointer items-center gap-2 rounded-lg px-3 py-2 text-xs font-medium text-[#DC2626] transition-colors hover:bg-red-50"
              >
                <LogOut className="h-4 w-4" strokeWidth={1.65} />
                <span>Đăng xuất</span>
              </button>
            </div>
          )}
        </div>
      </div>
    </header>
  );
};
