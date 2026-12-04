import React, { useEffect, useState } from 'react';
import { useLocation, useNavigate, useSearchParams } from 'react-router-dom';
import { useForm } from 'react-hook-form';
import { zodResolver } from '@hookform/resolvers/zod';
import { z } from 'zod';
import {
  Box,
  Eye,
  EyeOff,
  FileCheck2,
  History,
  Loader2,
  Lock,
  LogIn,
  ShieldCheck,
  User,
} from 'lucide-react';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { Label } from '@/components/ui/label';
import { Alert } from '@/components/ui/alert';
import { useAuth } from '@/context/AuthContext';
import { extractProblemDetails } from '@/services/apiClient';

const loginSchema = z.object({
  username: z
    .string()
    .trim()
    .min(1, 'Vui lòng nhập tên đăng nhập hoặc email.'),
  password: z.string().min(1, 'Vui lòng nhập mật khẩu.'),
});

type LoginFormValues = z.infer<typeof loginSchema>;

export const LoginPage: React.FC = () => {
  const navigate = useNavigate();
  const location = useLocation();
  const [searchParams] = useSearchParams();
  const { isAuthenticated, login } = useAuth();

  const [showPassword, setShowPassword] = useState(false);
  const [submitting, setSubmitting] = useState(false);
  const [serverError, setServerError] = useState<string | null>(null);

  const reason = searchParams.get('reason');
  const redirectTarget =
    (location.state as { from?: string } | null)?.from || '/';

  useEffect(() => {
    if (isAuthenticated) {
      navigate(redirectTarget, { replace: true });
    }
  }, [isAuthenticated, navigate, redirectTarget]);

  const {
    register,
    handleSubmit,
    formState: { errors },
  } = useForm<LoginFormValues>({
    resolver: zodResolver(loginSchema),
    defaultValues: {
      username: '',
      password: '',
    },
  });

  const onSubmit = async (values: LoginFormValues) => {
    setServerError(null);
    setSubmitting(true);
    try {
      await login({
        username: values.username.trim(),
        password: values.password,
      });
      navigate(redirectTarget, { replace: true });
    } catch (error) {
      const problem = extractProblemDetails(error);
      if (problem.errorCode === 'ACCOUNT_LOCKED') {
        setServerError(
          problem.detail ||
            'Tài khoản của bạn hiện đang bị khóa. Vui lòng liên hệ quản trị viên hệ thống.'
        );
      } else if (
        problem.status === 401 ||
        problem.errorCode === 'INVALID_CREDENTIALS'
      ) {
        setServerError(
          problem.detail || 'Tên đăng nhập hoặc mật khẩu không chính xác.'
        );
      } else {
        setServerError(problem.detail || problem.title);
      }
    } finally {
      setSubmitting(false);
    }
  };

  return (
    <div className="grid min-h-screen grid-cols-1 bg-[#F8FAFC] lg:grid-cols-12">
      {/* Cột trái (5/12): Nhận diện thương hiệu ABC Logistics */}
      <div className="hidden flex-col justify-between bg-[#0F172A] p-10 text-slate-200 lg:col-span-5 lg:flex">
        <div className="flex items-center gap-3">
          <div className="flex h-10 w-10 items-center justify-center rounded-xl bg-[#1D4ED8] text-white shadow-sm">
            <Box className="h-5 w-5" />
          </div>
          <div>
            <div className="text-base font-bold tracking-tight text-white">
              ABC LOGISTICS
            </div>
            <div className="text-xs font-medium text-slate-400">
              Hệ thống Quản trị Kinh doanh
            </div>
          </div>
        </div>

        <div className="space-y-8">
          <div className="space-y-3">
            <h1 className="text-2xl font-bold leading-snug text-white">
              Điều hành hợp đồng &amp; đối tác tập trung trên một nền tảng thống
              nhất
            </h1>
            <p className="text-sm leading-relaxed text-slate-400">
              Hỗ trợ các phòng ban Kinh doanh, Khai thác, Kế toán, Pháp chế và
              Ban Giám đốc phối hợp kiểm soát hồ sơ minh bạch và chính xác.
            </p>
          </div>

          <div className="space-y-4">
            <div className="flex items-start gap-3.5">
              <div className="flex h-9 w-9 shrink-0 items-center justify-center rounded-lg bg-blue-500/15 text-blue-400">
                <FileCheck2 className="h-4.5 w-4.5" />
              </div>
              <div>
                <div className="text-sm font-semibold text-white">
                  Quản lý vòng đời hợp đồng
                </div>
                <div className="mt-0.5 text-xs leading-relaxed text-slate-400">
                  Khởi tạo, cập nhật, lưu trữ tệp đính kèm và theo dõi trạng
                  thái hồ sơ theo thời gian thực.
                </div>
              </div>
            </div>

            <div className="flex items-start gap-3.5">
              <div className="flex h-9 w-9 shrink-0 items-center justify-center rounded-lg bg-emerald-500/15 text-emerald-400">
                <ShieldCheck className="h-4.5 w-4.5" />
              </div>
              <div>
                <div className="text-sm font-semibold text-white">
                  Minh bạch phân quyền phòng ban
                </div>
                <div className="mt-0.5 text-xs leading-relaxed text-slate-400">
                  Kiểm soát truy cập chặt chẽ theo từng vai trò nghiệp vụ từ
                  chuyên viên đến lãnh đạo doanh nghiệp.
                </div>
              </div>
            </div>

            <div className="flex items-start gap-3.5">
              <div className="flex h-9 w-9 shrink-0 items-center justify-center rounded-lg bg-amber-500/15 text-amber-400">
                <History className="h-4.5 w-4.5" />
              </div>
              <div>
                <div className="text-sm font-semibold text-white">
                  Truy vết lịch sử tập trung
                </div>
                <div className="mt-0.5 text-xs leading-relaxed text-slate-400">
                  Ghi nhận đầy đủ mọi thao tác tạo mới, chỉnh sửa và thay đổi
                  trạng thái để phục vụ đối soát.
                </div>
              </div>
            </div>
          </div>
        </div>

        <div className="border-t border-slate-800 pt-5 text-xs text-slate-500">
          © {new Date().getFullYear()} Công ty TNHH Giao nhận Vận tải ABC
          Logistics. Hệ thống nội bộ.
        </div>
      </div>

      {/* Cột phải (7/12): Form đăng nhập */}
      <div className="flex flex-col items-center justify-center px-6 py-10 lg:col-span-7">
        <div className="w-full max-w-md space-y-6">
          {/* Brand mobile */}
          <div className="flex items-center justify-center gap-2.5 lg:hidden">
            <div className="flex h-9 w-9 items-center justify-center rounded-lg bg-[#1D4ED8] text-white">
              <Box className="h-5 w-5" />
            </div>
            <div>
              <div className="text-sm font-bold text-slate-900">
                ABC LOGISTICS
              </div>
              <div className="text-xs text-slate-500">Quản trị Kinh doanh</div>
            </div>
          </div>

          <div className="rounded-xl border border-[#E2E8F0] bg-white p-8 shadow-xs">
            <div className="space-y-1.5">
              <h2 className="text-xl font-bold tracking-tight text-slate-900">
                Đăng nhập hệ thống
              </h2>
              <p className="text-xs text-slate-500">
                Sử dụng tài khoản nội bộ được cấp để truy cập không gian làm
                việc.
              </p>
            </div>

            <div className="mt-5 space-y-3">
              {reason === 'expired' && !serverError && (
                <Alert variant="warning" data-testid="session-expired-alert">
                  Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại để tiếp
                  tục.
                </Alert>
              )}

              {reason === 'locked' && !serverError && (
                <Alert variant="danger" data-testid="account-locked-alert">
                  Tài khoản của bạn đã bị khóa bởi quản trị viên. Vui lòng liên
                  hệ bộ phận Quản trị hệ thống.
                </Alert>
              )}

              {serverError && (
                <Alert variant="danger" data-testid="login-error-alert">
                  {serverError}
                </Alert>
              )}
            </div>

            <form
              noValidate
              onSubmit={handleSubmit(onSubmit)}
              className="mt-5 space-y-4"
            >
              <div>
                <Label htmlFor="username" requiredMarker>
                  Tên đăng nhập hoặc Email
                </Label>
                <div className="relative">
                  <User className="pointer-events-none absolute left-3 top-1/2 h-4 w-4 -translate-y-1/2 text-slate-400" />
                  <Input
                    id="username"
                    autoComplete="username"
                    placeholder="Nhập tên đăng nhập hoặc email công ty"
                    className="pl-9"
                    hasError={!!errors.username}
                    aria-invalid={!!errors.username}
                    {...register('username')}
                  />
                </div>
                {errors.username?.message && (
                  <p role="alert" className="mt-1.5 text-xs text-[#DC2626]">
                    {errors.username.message}
                  </p>
                )}
              </div>

              <div>
                <Label htmlFor="password" requiredMarker>
                  Mật khẩu
                </Label>
                <div className="relative">
                  <Lock className="pointer-events-none absolute left-3 top-1/2 h-4 w-4 -translate-y-1/2 text-slate-400" />
                  <Input
                    id="password"
                    type={showPassword ? 'text' : 'password'}
                    autoComplete="current-password"
                    placeholder="Nhập mật khẩu"
                    className="pl-9 pr-10"
                    hasError={!!errors.password}
                    aria-invalid={!!errors.password}
                    {...register('password')}
                  />
                  <button
                    type="button"
                    onClick={() => setShowPassword((prev) => !prev)}
                    aria-label={showPassword ? 'Ẩn mật khẩu' : 'Hiện mật khẩu'}
                    className="absolute right-2.5 top-1/2 -translate-y-1/2 cursor-pointer rounded-md p-1 text-slate-400 hover:bg-slate-100 hover:text-slate-700"
                  >
                    {showPassword ? (
                      <EyeOff className="h-4 w-4" />
                    ) : (
                      <Eye className="h-4 w-4" />
                    )}
                  </button>
                </div>
                {errors.password?.message && (
                  <p role="alert" className="mt-1.5 text-xs text-[#DC2626]">
                    {errors.password.message}
                  </p>
                )}
              </div>

              <Button
                type="submit"
                disabled={submitting}
                data-testid="btn-login-submit"
                className="mt-2 w-full"
              >
                {submitting ? (
                  <Loader2 className="h-4 w-4 animate-spin" />
                ) : (
                  <LogIn className="h-4 w-4" />
                )}
                <span>{submitting ? 'Đang xác thực…' : 'Đăng nhập'}</span>
              </Button>
            </form>
          </div>

          <p className="text-center text-xs text-slate-500">
            Cần hỗ trợ cấp lại mật khẩu hoặc phân quyền? Liên hệ Quản trị hệ
            thống.
          </p>
        </div>
      </div>
    </div>
  );
};
