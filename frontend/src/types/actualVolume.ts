import type { BadgeProps } from '@/components/ui/badge';

export type ActualVolumeStatus = 'Draft' | 'Reconciled' | 'Locked';

export interface ActualVolumeItemInput {
  serviceCode: string;
  serviceName: string;
  serviceCategory: string;
  unitOfMeasure: string;
  quantity: number;
  operationDate?: string | null;
  referenceNo?: string | null;
  notes?: string | null;
  priceListItemId?: string | null;
}

export interface CreateActualVolumeRequest {
  contractId: string;
  billingPeriod: string;
  periodFrom: string;
  periodTo: string;
  notes?: string | null;
  items: ActualVolumeItemInput[];
}

export interface UpdateActualVolumeRequest {
  periodFrom: string;
  periodTo: string;
  notes?: string | null;
  expectedRowVersion?: number | null;
  items: ActualVolumeItemInput[];
}

export interface ActualVolumeTransitionRequest {
  note?: string | null;
  expectedRowVersion?: number | null;
}

export interface ReopenActualVolumeDraftRequest {
  reason: string;
  expectedRowVersion?: number | null;
}

export interface UnlockActualVolumeRequest {
  reason: string;
  expectedRowVersion?: number | null;
}

export interface ActualVolumeQueryParams {
  search?: string;
  customerId?: string;
  contractId?: string;
  billingPeriod?: string;
  status?: string;
  page?: number;
  pageSize?: number;
}

export interface ActualVolumeItem {
  id: string;
  serviceCode: string;
  serviceName: string;
  serviceCategory: string;
  serviceCategoryName: string;
  unitOfMeasure: string;
  unitDisplayName: string;
  quantity: number;
  operationDate?: string | null;
  referenceNo?: string | null;
  notes?: string | null;
  priceListItemId?: string | null;
  sortOrder: number;
}

export interface ActualVolumeSummary {
  id: string;
  volumeCode: string;
  customerId: string;
  customerCode: string;
  customerName: string;
  contractId: string;
  contractCode: string;
  contractName: string;
  billingPeriod: string;
  periodFrom: string;
  periodTo: string;
  status: ActualVolumeStatus;
  isBilled: boolean;
  itemCount: number;
  totalQuantitySummary: string;
  unlockCount: number;
  createdBy: string;
  createdAt: string;
}

export interface ActualVolumeDetail {
  id: string;
  volumeCode: string;
  customerId: string;
  customerCode: string;
  customerName: string;
  contractId: string;
  contractCode: string;
  contractName: string;
  contractStatus: string;
  billingPeriod: string;
  periodFrom: string;
  periodTo: string;
  status: ActualVolumeStatus;
  isBilled: boolean;
  notes?: string | null;
  reconciledBy?: string | null;
  reconciledAt?: string | null;
  lockedBy?: string | null;
  lockedAt?: string | null;
  unlockedBy?: string | null;
  unlockedAt?: string | null;
  unlockReason?: string | null;
  unlockCount: number;
  createdBy: string;
  updatedBy?: string | null;
  createdAt: string;
  updatedAt?: string | null;
  rowVersion: number;
  canEdit: boolean;
  canDelete: boolean;
  canReconcile: boolean;
  canReopenDraft: boolean;
  canLock: boolean;
  canUnlock: boolean;
  items: ActualVolumeItem[];
}

export type SuggestedServiceSource = 'Contract' | 'Customer' | 'Catalog';

export interface SuggestedServiceItem {
  serviceCode: string;
  serviceName: string;
  serviceCategory: string;
  serviceCategoryName: string;
  unitOfMeasure: string;
  unitDisplayName: string;
  unitPrice?: number | null;
  vatRate: number;
  priceListId?: string | null;
  priceListCode?: string | null;
  priceListItemId?: string | null;
  source: SuggestedServiceSource | string;
  sourceLabel: string;
}

export interface ContractSuggestedServicesResponse {
  contractId: string;
  contractCode: string;
  customerId: string;
  asOfDate: string;
  hasEffectivePriceList: boolean;
  items: SuggestedServiceItem[];
}

export const ACTUAL_VOLUME_STATUS_LABELS: Record<ActualVolumeStatus, string> = {
  Draft: 'Đang nhập liệu',
  Reconciled: 'Đã đối soát',
  Locked: 'Đã khóa kỳ',
};

export function getActualVolumeStatusLabel(status?: string | null): string {
  if (!status) return 'Không xác định';
  return ACTUAL_VOLUME_STATUS_LABELS[status as ActualVolumeStatus] ?? status;
}

export function getActualVolumeBadgeVariant(
  status?: string | null
): BadgeProps['variant'] {
  switch (status) {
    case 'Draft':
      return 'Draft';
    case 'Reconciled':
      return 'Reconciled';
    case 'Locked':
      return 'PeriodLocked';
    default:
      return 'default';
  }
}

export function formatQuantityVN(quantity: number): string {
  if (!Number.isFinite(quantity)) return '0';
  if (Math.abs(quantity - Math.round(quantity)) < 0.0005) {
    return new Intl.NumberFormat('vi-VN', {
      maximumFractionDigits: 0,
    }).format(Math.round(quantity));
  }
  return new Intl.NumberFormat('vi-VN', {
    minimumFractionDigits: 0,
    maximumFractionDigits: 3,
  }).format(quantity);
}

export function computeClampedPeriodBounds(
  billingPeriod: string,
  contractEffectiveFrom?: string,
  contractEffectiveTo?: string
): { periodFrom: string; periodTo: string } | null {
  const match = /^(\d{4})-(0[1-9]|1[0-2])$/.exec(billingPeriod.trim());
  if (!match) return null;

  const year = Number(match[1]);
  const month = Number(match[2]);
  const lastDay = new Date(Date.UTC(year, month, 0)).getUTCDate();
  const monthStart = `${match[1]}-${match[2]}-01`;
  const monthEnd = `${match[1]}-${match[2]}-${String(lastDay).padStart(2, '0')}`;

  const from =
    contractEffectiveFrom && contractEffectiveFrom > monthStart
      ? contractEffectiveFrom
      : monthStart;
  const to =
    contractEffectiveTo && contractEffectiveTo < monthEnd
      ? contractEffectiveTo
      : monthEnd;

  if (from > to) {
    return null;
  }

  return { periodFrom: from, periodTo: to };
}
