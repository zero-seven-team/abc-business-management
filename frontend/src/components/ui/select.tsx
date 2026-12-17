import * as React from 'react';
import { ChevronDown } from 'lucide-react';
import { cn } from '@/lib/utils';

export interface SelectProps
  extends React.SelectHTMLAttributes<HTMLSelectElement> {
  hasError?: boolean;
  wrapperClassName?: string;
}

const Select = React.forwardRef<HTMLSelectElement, SelectProps>(
  ({ className, wrapperClassName, children, hasError, ...props }, ref) => {
    return (
      <div
        className={cn(
          'relative inline-flex items-center',
          wrapperClassName ?? 'w-full'
        )}
      >
        <select
          ref={ref}
          className={cn(
            'abc-select block h-10 w-full cursor-pointer appearance-none truncate rounded-lg border bg-white py-2 pl-3 pr-8 text-sm leading-normal text-slate-900 transition-colors focus-visible:outline-none disabled:cursor-not-allowed disabled:bg-slate-50 disabled:text-slate-500',
            hasError
              ? 'border-[#DC2626] focus-visible:border-[#DC2626] focus-visible:ring-2 focus-visible:ring-[#DC2626]/15'
              : 'border-slate-200/90 focus-visible:border-[#1D4ED8] focus-visible:ring-2 focus-visible:ring-[#1D4ED8]/15',
            className
          )}
          {...props}
        >
          {children}
        </select>
        <ChevronDown
          aria-hidden="true"
          className="pointer-events-none absolute right-2.5 top-1/2 h-3.5 w-3.5 -translate-y-1/2 text-slate-400"
          strokeWidth={1.75}
        />
      </div>
    );
  }
);
Select.displayName = 'Select';

export { Select };
