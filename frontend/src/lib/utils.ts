import { type ClassValue, clsx } from 'clsx';
import { twMerge } from 'tailwind-merge';

const VIETNAM_TIMEZONE = 'Asia/Ho_Chi_Minh';
const DATE_ONLY_PATTERN = /^(\d{4})-(\d{2})-(\d{2})$/;

export function cn(...inputs: ClassValue[]) {
  return twMerge(clsx(inputs));
}

export function formatCurrencyVND(amount: number): string {
  return new Intl.NumberFormat('vi-VN').format(amount) + ' ₫';
}

export function formatDateVN(dateStr?: string | null): string {
  if (!dateStr) return '—';
  const trimmed = dateStr.trim();
  const dateOnlyMatch = DATE_ONLY_PATTERN.exec(trimmed);
  if (dateOnlyMatch) {
    const [, year, month, day] = dateOnlyMatch;
    return `${day}/${month}/${year}`;
  }

  const date = new Date(trimmed);
  if (Number.isNaN(date.getTime())) return dateStr;
  return new Intl.DateTimeFormat('vi-VN', {
    day: '2-digit',
    month: '2-digit',
    year: 'numeric',
    timeZone: VIETNAM_TIMEZONE,
  }).format(date);
}

export function formatDateTimeVN(dateStr?: string | null): string {
  if (!dateStr) return '—';
  const trimmed = dateStr.trim();
  if (DATE_ONLY_PATTERN.test(trimmed)) {
    return formatDateVN(trimmed);
  }

  const date = new Date(trimmed);
  if (Number.isNaN(date.getTime())) return dateStr;
  return new Intl.DateTimeFormat('vi-VN', {
    day: '2-digit',
    month: '2-digit',
    year: 'numeric',
    hour: '2-digit',
    minute: '2-digit',
    hour12: false,
    timeZone: VIETNAM_TIMEZONE,
  }).format(date);
}

export function getVietnamTodayDateOnly(now: Date = new Date()): string {
  const parts = new Intl.DateTimeFormat('en-CA', {
    year: 'numeric',
    month: '2-digit',
    day: '2-digit',
    timeZone: VIETNAM_TIMEZONE,
  }).formatToParts(now);

  const year = parts.find((p) => p.type === 'year')?.value ?? '1970';
  const month = parts.find((p) => p.type === 'month')?.value ?? '01';
  const day = parts.find((p) => p.type === 'day')?.value ?? '01';
  return `${year}-${month}-${day}`;
}

export function daysUntilVietnamDate(
  dateStr?: string | null,
  now: Date = new Date()
): number {
  if (!dateStr) return Number.POSITIVE_INFINITY;
  const trimmed = dateStr.trim();
  const targetMatch = DATE_ONLY_PATTERN.exec(trimmed);
  const todayMatch = DATE_ONLY_PATTERN.exec(getVietnamTodayDateOnly(now));
  if (!targetMatch || !todayMatch) {
    const target = new Date(trimmed);
    if (Number.isNaN(target.getTime())) return Number.POSITIVE_INFINITY;
    return Math.ceil((target.getTime() - now.getTime()) / (1000 * 60 * 60 * 24));
  }

  const targetUtc = Date.UTC(
    Number(targetMatch[1]),
    Number(targetMatch[2]) - 1,
    Number(targetMatch[3])
  );
  const todayUtc = Date.UTC(
    Number(todayMatch[1]),
    Number(todayMatch[2]) - 1,
    Number(todayMatch[3])
  );

  return Math.round((targetUtc - todayUtc) / (1000 * 60 * 60 * 24));
}

export function stripEmployeeCodePrefix(actorDisplay?: string | null): string {
  if (!actorDisplay) return '';
  const trimmed = actorDisplay.trim();
  const sepIndex = trimmed.indexOf('|');
  if (sepIndex <= 0) return trimmed;
  const name = trimmed.slice(sepIndex + 1).trim();
  return name || trimmed;
}
