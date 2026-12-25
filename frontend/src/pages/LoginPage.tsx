import React, { useEffect, useState } from 'react';
import { useLocation, useNavigate, useSearchParams } from 'react-router-dom';
import { useForm } from 'react-hook-form';
import { zodResolver } from '@hookform/resolvers/zod';
import { z } from 'zod';
import {
  Eye,
  EyeOff,
  Loader2,
  Lock,
  LogIn,
  User,
} from 'lucide-react';
import { AbcBrandMark } from '@/components/brand/AbcBrandMark';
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
      {/* Cột trái (5/12): Cổng nội bộ ABC Logistics */}
      <div className="relative hidden flex-col justify-between overflow-hidden bg-[#0F172A] p-10 text-slate-200 lg:col-span-5 lg:flex">
        {/* Lưới tọa độ kỹ thuật cực nhạt */}
        <svg
          aria-hidden="true"
          className="pointer-events-none absolute inset-0 h-full w-full opacity-[0.04]"
        >
          <defs>
            <pattern
              id="abc-ledger-grid"
              width="32"
              height="32"
              patternUnits="userSpaceOnUse"
            >
              <path
                d="M 32 0 L 0 0 0 32"
                fill="none"
                stroke="#FFFFFF"
                strokeWidth="1"
              />
            </pattern>
          </defs>
          <rect width="100%" height="100%" fill="url(#abc-ledger-grid)" />
        </svg>

        <div className="relative flex items-center gap-3">
          <AbcBrandMark className="h-9 w-9" />
          <div>
            <div className="text-[15px] font-semibold leading-tight text-white">
              ABC Logistics
            </div>
            <div className="text-xs text-slate-400">
              Hệ thống quản trị kinh doanh
            </div>
          </div>
        </div>

        <div className="relative space-y-8">
          <div className="space-y-2.5">
            <h1 className="text-[26px] font-semibold leading-snug text-white">
              Cổng điều hành hợp đồng &amp; đối tác
            </h1>
            <p className="max-w-sm text-[13px] leading-relaxed text-slate-400">
              Không gian làm việc nội bộ phục vụ khởi tạo hồ sơ, quản lý khách
              hàng và đối soát chứng từ vận tải.
            </p>
          </div>

          <div className="rounded-xl border border-white/[0.08] bg-white/[0.03]">
            <div className="flex items-center justify-between border-b border-white/[0.08] px-4 py-2.5">
              <span className="text-xs font-medium text-slate-300">
                Phạm vi nghiệp vụ
              </span>
              <span className="font-mono text-[11px] text-slate-500">
                ABC-PORTAL
              </span>
            </div>

            <div className="divide-y divide-white/[0.06] text-xs">
              <div className="flex items-baseline gap-3 px-4 py-3">
                <span className="font-mono text-[11px] text-slate-500">01</span>
                <div className="min-w-0">
                  <div className="font-medium text-slate-100">
                    Hồ sơ hợp đồng dịch vụ
                  </div>
                  <div className="mt-0.5 text-[11px] text-slate-400">
                    Soạn thảo, hiệu đính điều khoản và lưu trữ tài liệu đính kèm
                  </div>
                </div>
              </div>

              <div className="flex items-baseline gap-3 px-4 py-3">
                <span className="font-mono text-[11px] text-slate-500">02</span>
                <div className="min-w-0">
                  <div className="font-medium text-slate-100">
                    Danh mục khách hàng doanh nghiệp
                  </div>
                  <div className="mt-0.5 text-[11px] text-slate-400">
                    Quản lý mã khách hàng, mã số thuế và đại diện pháp luật
                  </div>
                </div>
              </div>

              <div className="flex items-baseline gap-3 px-4 py-3">
                <span className="font-mono text-[11px] text-slate-500">03</span>
                <div className="min-w-0">
                  <div className="font-medium text-slate-100">
                    Phân quyền &amp; nhật ký đối soát
                  </div>
                  <div className="mt-0.5 text-[11px] text-slate-400">
                    Kiểm soát truy cập theo phòng ban và truy vết lịch sử thay đổi
                  </div>
                </div>
              </div>
            </div>

            <div className="flex flex-wrap items-center justify-between gap-2 border-t border-white/[0.08] px-4 py-2.5 text-[11px] text-slate-400">
              <span>Khối đơn vị áp dụng</span>
              <span className="font-mono text-[11px] text-slate-300">
                KD · KT · KE · PC · BGD
              </span>
            </div>
          </div>
        </div>

        <div className="relative border-t border-white/[0.08] pt-5 text-xs text-slate-500">
          © {new Date().getFullYear()} Công ty TNHH Giao nhận Vận tải ABC
          Logistics · Truy cập nội bộ
        </div>
      </div>

      {/* Cột phải (7/12): Form đăng nhập */}
      <div className="flex flex-col items-center justify-center px-6 py-10 lg:col-span-7">
        <div className="w-full max-w-[400px] space-y-6">
          {/* Brand mobile */}
          <div className="flex items-center justify-center gap-2.5 lg:hidden">
            <AbcBrandMark className="h-9 w-9" />
            <div>
              <div className="text-sm font-semibold text-slate-900">
                ABC Logistics
              </div>
              <div className="text-xs text-slate-500">Quản trị kinh doanh</div>
            </div>
          </div>

          <div className="rounded-xl border border-slate-200/90 bg-white p-7 shadow-[0_1px_3px_rgba(15,23,42,0.04)] sm:p-8">
            <div className="space-y-1">
              <h2 className="text-xl font-semibold leading-snug text-slate-900">
                Đăng nhập
              </h2>
              <p className="text-xs text-slate-500">
                Sử dụng tài khoản nội bộ được phòng Quản trị cấp
              </p>
            </div>

            <div className="mt-5 space-y-3">
              {reason === 'expired' && !serverError && (
                <Alert variant="warning" data-testid="session-expired-alert">
                  Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại để tiếp
                  tục.
                </Alert>
              )}

              {reason === 'revoked' && !serverError && (
                <Alert variant="warning" data-testid="session-revoked-alert">
                  Thông tin tài khoản hoặc phân quyền đã được quản trị viên cập
                  nhật. Vui lòng đăng nhập lại.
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
                  <User
                    className="pointer-events-none absolute left-3 top-1/2 h-4 w-4 -translate-y-1/2 text-slate-400"
                    strokeWidth={1.65}
                  />
                  <Input
                    id="username"
                    autoComplete="username"
                    placeholder="Tên đăng nhập hoặc email công ty"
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
                  <Lock
                    className="pointer-events-none absolute left-3 top-1/2 h-4 w-4 -translate-y-1/2 text-slate-400"
                    strokeWidth={1.65}
                  />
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
                    className="absolute right-2.5 top-1/2 -translate-y-1/2 cursor-pointer rounded-md p-1 text-slate-400 transition-colors hover:bg-slate-100 hover:text-slate-700"
                  >
                    {showPassword ? (
                      <EyeOff className="h-4 w-4" strokeWidth={1.65} />
                    ) : (
                      <Eye className="h-4 w-4" strokeWidth={1.65} />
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
                className="mt-2 h-10 w-full"
              >
                {submitting ? (
                  <Loader2 className="h-4 w-4 animate-spin" />
                ) : (
                  <LogIn className="h-4 w-4" strokeWidth={1.75} />
                )}
                <span>{submitting ? 'Đang xác thực…' : 'Đăng nhập'}</span>
              </Button>
            </form>
          </div>

          <p className="text-balance text-center text-xs text-slate-500">
            Cần cấp lại mật khẩu hoặc điều chỉnh phân quyền? Liên hệ Quản trị hệ
            thống.
          </p>
        </div>
      </div>
    </div>
  );
};
