import React from 'react';
import { cn } from '@/lib/utils';

interface AbcBrandMarkProps {
  className?: string;
}

/**
 * Biểu trưng hình học đơn sắc cho ABC Logistics:
 * ba thanh khối container ghép trục vận tải hướng tiến.
 */
export const AbcBrandMark: React.FC<AbcBrandMarkProps> = ({ className }) => {
  return (
    <svg
      viewBox="0 0 32 32"
      fill="none"
      xmlns="http://www.w3.org/2000/svg"
      aria-hidden="true"
      className={cn('h-8 w-8 shrink-0', className)}
    >
      <rect width="32" height="32" rx="7" fill="#1D4ED8" />
      <path d="M7 9.5H20.5L23.5 13H7V9.5Z" fill="#FFFFFF" />
      <path d="M7 14.75H25L22.5 18.25H7V14.75Z" fill="#93C5FD" />
      <path d="M7 20H16.5L19.5 23.5H7V20Z" fill="#FFFFFF" />
      <rect x="21.5" y="20" width="3.5" height="3.5" rx="0.75" fill="#FFFFFF" />
    </svg>
  );
};
