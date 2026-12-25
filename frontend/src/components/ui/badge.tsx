import * as React from 'react';
import { cva, type VariantProps } from 'class-variance-authority';
import { cn } from '@/lib/utils';
import type { ContractStatus } from '@/types/contract';

const badgeVariants = cva(
  'inline-flex items-center gap-1.5 rounded-md px-2 py-0.5 text-[11px] font-medium whitespace-nowrap ring-1 ring-inset transition-colors',
  {
    variants: {
      variant: {
        default: 'bg-blue-50/80 text-blue-700 ring-blue-200/80',
        Draft: 'bg-slate-100/90 text-slate-700 ring-slate-200/90',
        Submitted: 'bg-amber-50/90 text-amber-800 ring-amber-200/80',
        InReview: 'bg-amber-50/90 text-amber-800 ring-amber-200/80',
        UnderReview: 'bg-sky-50/90 text-sky-800 ring-sky-200/80',
        RevisionRequested: 'bg-rose-50/90 text-rose-700 ring-rose-200/80',
        NeedsRevision: 'bg-rose-50/90 text-rose-700 ring-rose-200/80',
        Approved: 'bg-emerald-50/90 text-emerald-800 ring-emerald-200/80',
        Active: 'bg-emerald-50/90 text-emerald-800 ring-emerald-200/80',
        Effective: 'bg-emerald-50/90 text-emerald-800 ring-emerald-200/80',
        Superseded: 'bg-slate-100 text-slate-600 ring-slate-300/80',
        Reconciled: 'bg-sky-50/90 text-sky-800 ring-sky-200/80',
        PeriodLocked: 'bg-indigo-50/90 text-indigo-800 ring-indigo-200/80',
        Rejected: 'bg-red-50/90 text-red-700 ring-red-200/80',
        Expired: 'bg-slate-100 text-slate-600 ring-slate-300/80',
        Cancelled: 'bg-slate-100 text-slate-600 ring-slate-300/80',
        ESign: 'bg-violet-50/90 text-violet-800 ring-violet-200/80',
        Issued: 'bg-sky-50/90 text-sky-800 ring-sky-200/80',
        Locked: 'bg-red-50/90 text-red-700 ring-red-200/80',
        Inactive: 'bg-slate-100 text-slate-600 ring-slate-200/90',
      },
    },
    defaultVariants: {
      variant: 'default',
    },
  }
);

const BADGE_DOT_COLOR: Record<string, string> = {
  default: 'bg-[#1D4ED8]',
  Draft: 'bg-slate-400',
  Submitted: 'bg-[#D97706]',
  InReview: 'bg-[#D97706]',
  UnderReview: 'bg-[#0284C7]',
  RevisionRequested: 'bg-rose-500',
  NeedsRevision: 'bg-rose-500',
  Approved: 'bg-[#16A34A]',
  Active: 'bg-[#16A34A]',
  Effective: 'bg-[#16A34A]',
  Superseded: 'bg-slate-400',
  Reconciled: 'bg-[#0284C7]',
  PeriodLocked: 'bg-indigo-600',
  Rejected: 'bg-[#DC2626]',
  Expired: 'bg-slate-400',
  Cancelled: 'bg-slate-400',
  ESign: 'bg-[#7C3AED]',
  Issued: 'bg-[#0284C7]',
  Locked: 'bg-[#DC2626]',
  Inactive: 'bg-slate-400',
};

export const CONTRACT_STATUS_LABELS: Record<ContractStatus, string> = {
  Draft: 'Bản nháp',
  Submitted: 'Đã gửi duyệt',
  UnderReview: 'Đang thẩm định',
  RevisionRequested: 'Yêu cầu chỉnh sửa',
  Approved: 'Đã phê duyệt',
  Active: 'Đang hiệu lực',
  Rejected: 'Từ chối',
  Expired: 'Hết hiệu lực',
  Cancelled: 'Đã hủy',
};

export function getContractStatusLabel(status?: string | null): string {
  if (!status) return 'Không xác định';
  if (status in CONTRACT_STATUS_LABELS) {
    return CONTRACT_STATUS_LABELS[status as ContractStatus];
  }
  return status;
}

export function getContractBadgeVariant(
  status?: string | null
): BadgeProps['variant'] {
  const validVariants = [
    'Draft',
    'Submitted',
    'UnderReview',
    'RevisionRequested',
    'Approved',
    'Active',
    'Rejected',
    'Expired',
    'Cancelled',
    'Locked',
    'Inactive',
  ];
  if (status && validVariants.includes(status)) {
    return status as BadgeProps['variant'];
  }
  return 'default';
}

export interface BadgeProps
  extends React.HTMLAttributes<HTMLSpanElement>,
    VariantProps<typeof badgeVariants> {}

function Badge({ className, variant, children, ...props }: BadgeProps) {
  const dotClass = BADGE_DOT_COLOR[variant ?? 'default'] ?? 'bg-slate-400';
  return (
    <span className={cn(badgeVariants({ variant }), className)} {...props}>
      <span
        aria-hidden="true"
        className={cn('h-1.5 w-1.5 shrink-0 rounded-full', dotClass)}
      />
      <span>{children}</span>
    </span>
  );
}

export { Badge, badgeVariants };
