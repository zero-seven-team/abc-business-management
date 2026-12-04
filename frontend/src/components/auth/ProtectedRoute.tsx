import React from 'react';
import { Navigate, useLocation, useNavigate } from 'react-router-dom';
import { Loader2, ShieldAlert, ArrowLeft } from 'lucide-react';
import { useAuth } from '@/context/AuthContext';
import type { UserRole } from '@/types/auth';
import { Button } from '@/components/ui/button';
import { Card, CardContent } from '@/components/ui/card';

interface ProtectedRouteProps {
  children: React.ReactNode;
  allowedRoles?: UserRole[];
}

export const ProtectedRoute: React.FC<ProtectedRouteProps> = ({
  children,
  allowedRoles,
}) => {
  const { isAuthenticated, isInitializing, user } = useAuth();
  const location = useLocation();
  const navigate = useNavigate();

  if (isInitializing) {
    return (
      <div className="flex min-h-screen items-center justify-center bg-[#F8FAFC]">
        <div className="flex items-center gap-2.5 rounded-xl border border-[#E2E8F0] bg-white px-5 py-3.5 text-sm font-medium text-slate-600 shadow-xs">
          <Loader2 className="h-4 w-4 animate-spin text-[#1D4ED8]" />
          <span>Đang kiểm tra phiên đăng nhập…</span>
        </div>
      </div>
    );
  }

  if (!isAuthenticated || !user) {
    return (
      <Navigate
        to="/login"
        replace
        state={{ from: location.pathname + location.search }}
      />
    );
  }

  if (allowedRoles && allowedRoles.length > 0 && !allowedRoles.includes(user.role)) {
    return (
      <div className="flex min-h-[60vh] items-center justify-center py-8">
        <Card className="w-full max-w-md border-[#E2E8F0]">
          <CardContent className="p-6 text-center space-y-4">
            <div className="mx-auto flex h-12 w-12 items-center justify-center rounded-full bg-red-50 text-[#DC2626]">
              <ShieldAlert className="h-6 w-6" />
            </div>
            <div className="space-y-1.5">
              <h1 className="text-lg font-bold text-slate-900">
                Không có quyền truy cập
              </h1>
              <p className="text-sm leading-relaxed text-slate-600">
                Tài khoản hiện tại không được phân quyền sử dụng chức năng này.
                Vui lòng liên hệ quản trị viên nếu bạn cần cấp quyền bổ sung.
              </p>
            </div>
            <div className="pt-1">
              <Button onClick={() => navigate('/')}>
                <ArrowLeft className="h-4 w-4" />
                Quay về trang chủ
              </Button>
            </div>
          </CardContent>
        </Card>
      </div>
    );
  }

  return <>{children}</>;
};
