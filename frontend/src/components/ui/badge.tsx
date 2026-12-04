import * as React from 'react';
import { cva, type VariantProps } from 'class-variance-authority';
import { cn } from '@/lib/utils';
import type { ContractStatus } from '@/types/contract';

const badgeVariants = cva(
  'inline-flex items-center rounded-md px-2.5 py-0.5 text-xs font-medium whitespace-nowrap transition-colors',
  {
    variants: {
      variant: {
        default: 'bg-blue-50 text-blue-700',
        Draft: 'bg-slate-100 text-slate-700',
        Submitted: 'bg-amber-50 text-amber-800',
        InReview: 'bg-amber-50 text-amber-800',
        UnderReview: 'bg-sky-50 text-sky-800',
        RevisionRequested: 'bg-rose-50 text-rose-700',
        NeedsRevision: 'bg-rose-50 text-rose-700',
        Approved: 'bg-emerald-50 text-emerald-800',
        Active: 'bg-green-50 text-green-800',
        Rejected: 'bg-red-50 text-red-700',
        Expired: 'bg-slate-200 text-slate-700',
        Cancelled: 'bg-slate-200 text-slate-700',
        ESign: 'bg-violet-50 text-violet-800',
        Issued: 'bg-sky-50 text-sky-800',
        Locked: 'bg-red-50 text-red-700',
        Inactive: 'bg-slate-100 text-slate-600',
      },
    },
    defaultVariants: {
      variant: 'default',
    },
  }
);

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

function Badge({ className, variant, ...props }: BadgeProps) {
  return (
    <span className={cn(badgeVariants({ variant }), className)} {...props} />
  );
}

export { Badge, badgeVariants };
