import type { StepAssigneeOverrideInput, WorkflowInstance } from '@/types/workflow';
import type { BadgeProps } from '@/components/ui/badge';

export type PriceListScopeType = 'Contract' | 'Customer';

export type ServiceCategoryCode =
  | 'CONTAINER_OPS'
  | 'TRANSPORT'
  | 'WAREHOUSING'
  | 'HANDLING';

export type UnitOfMeasureCode =
  | 'CONTAINER'
  | 'TON'
  | 'TRIP'
  | 'STORAGE_DAY'
  | 'EQUIPMENT_HOUR';

export type PriceListStatus =
  | 'Draft'
  | 'Submitted'
  | 'UnderReview'
  | 'RevisionRequested'
  | 'Rejected'
  | 'Approved'
  | 'Effective'
  | 'Superseded'
  | 'Expired';

export interface PriceListItemInput {
  serviceCode: string;
  serviceName: string;
  unitOfMeasure: string;
  unitPrice: number;
  vatRate: number;
  description?: string | null;
}

export interface CreatePriceListRequest {
  name: string;
  scopeType: PriceListScopeType;
  customerId: string;
  contractId?: string | null;
  serviceCategory: string;
  validFrom: string;
  validTo: string;
  notes?: string | null;
  items: PriceListItemInput[];
}

export interface UpdatePriceListRequest extends CreatePriceListRequest {
  expectedRowVersion?: number | null;
}

export interface CreatePriceListVersionRequest {
  name?: string | null;
  validFrom?: string | null;
  validTo?: string | null;
  notes?: string | null;
}

export interface SubmitPriceListRequest {
  note?: string | null;
  stepAssignees?: StepAssigneeOverrideInput[];
}

export interface SubmitPriceListResponse {
  priceListId: string;
  priceListCode: string;
  priceListStatus: string;
  isIdempotentReplay: boolean;
  workflowInstance: WorkflowInstance;
}

export interface PriceListQueryParams {
  search?: string;
  customerId?: string;
  contractId?: string;
  scopeType?: string;
  serviceCategory?: string;
  status?: string;
  page?: number;
  pageSize?: number;
  sortBy?: string;
  sortDir?: string;
}

export interface PriceListItem {
  id: string;
  serviceCode: string;
  serviceName: string;
  unitOfMeasure: string;
  unitDisplayName: string;
  unitPrice: number;
  vatRate: number;
  description?: string | null;
  sortOrder: number;
}

export interface PriceListVersionSummary {
  id: string;
  priceListCode: string;
  name: string;
  versionNumber: number;
  validFrom: string;
  validTo: string;
  status: PriceListStatus;
  isReferencedByBilling: boolean;
  createdAt: string;
  effectiveAt?: string | null;
  supersededAt?: string | null;
}

export interface PriceListSummary {
  id: string;
  priceListCode: string;
  name: string;
  scopeType: PriceListScopeType;
  customerId: string;
  customerCode: string;
  customerName: string;
  contractId?: string | null;
  contractCode?: string | null;
  serviceCategory: string;
  serviceCategoryName: string;
  versionNumber: number;
  validFrom: string;
  validTo: string;
  currency: string;
  status: PriceListStatus;
  itemCount: number;
  isReferencedByBilling: boolean;
  createdBy: string;
  createdAt: string;
  currentStepOrder?: number | null;
  totalSteps?: number | null;
  currentStepName?: string | null;
  currentAssigneeName?: string | null;
}

export interface PriceListDetail {
  id: string;
  priceListCode: string;
  name: string;
  scopeType: PriceListScopeType;
  customerId: string;
  customerCode: string;
  customerName: string;
  contractId?: string | null;
  contractCode?: string | null;
  contractName?: string | null;
  serviceCategory: string;
  serviceCategoryName: string;
  versionNumber: number;
  parentPriceListId?: string | null;
  rootPriceListId: string;
  appliedAddendumId?: string | null;
  validFrom: string;
  validTo: string;
  currency: string;
  status: PriceListStatus;
  isReferencedByBilling: boolean;
  notes?: string | null;
  createdBy: string;
  updatedBy?: string | null;
  createdAt: string;
  updatedAt?: string | null;
  approvedAt?: string | null;
  effectiveAt?: string | null;
  supersededAt?: string | null;
  rowVersion: number;
  canEdit: boolean;
  canDelete: boolean;
  canSubmit: boolean;
  canCreateNewVersion: boolean;
  items: PriceListItem[];
  versions: PriceListVersionSummary[];
}

export interface ServiceCatalogOption {
  code: string;
  name: string;
}

export interface StandardServiceTemplate {
  serviceCode: string;
  serviceName: string;
  serviceCategory: string;
  serviceCategoryName: string;
  unitOfMeasure: string;
  unitDisplayName: string;
  defaultVatRate: number;
}

export interface ServiceCatalogResponse {
  serviceCategories: ServiceCatalogOption[];
  unitsOfMeasure: ServiceCatalogOption[];
  standardServices: StandardServiceTemplate[];
}

export const SERVICE_CATEGORY_LABELS: Record<string, string> = {
  CONTAINER_OPS: 'Khai thác Container & Cảng',
  TRANSPORT: 'Vận chuyển hàng hóa',
  WAREHOUSING: 'Lưu kho & bãi',
  HANDLING: 'Bốc xếp & vận hành thiết bị',
};

export const UNIT_OF_MEASURE_LABELS: Record<string, string> = {
  CONTAINER: 'Container',
  TON: 'Tấn hàng',
  TRIP: 'Chuyến',
  STORAGE_DAY: 'Ngày lưu kho',
  EQUIPMENT_HOUR: 'Giờ thiết bị',
};

export const PRICE_LIST_SCOPE_LABELS: Record<PriceListScopeType, string> = {
  Contract: 'Theo hợp đồng',
  Customer: 'Theo khách hàng',
};

export const PRICE_LIST_STATUS_LABELS: Record<PriceListStatus, string> = {
  Draft: 'Bản nháp',
  Submitted: 'Đã gửi duyệt',
  UnderReview: 'Đang thẩm định',
  RevisionRequested: 'Yêu cầu chỉnh sửa',
  Rejected: 'Từ chối',
  Approved: 'Đã phê duyệt',
  Effective: 'Đang hiệu lực',
  Superseded: 'Đã thay thế',
  Expired: 'Hết hiệu lực',
};

export function getPriceListStatusLabel(status?: string | null): string {
  if (!status) return 'Không xác định';
  return PRICE_LIST_STATUS_LABELS[status as PriceListStatus] ?? status;
}

export function getPriceListBadgeVariant(
  status?: string | null
): BadgeProps['variant'] {
  switch (status) {
    case 'Draft':
    case 'Submitted':
    case 'UnderReview':
    case 'RevisionRequested':
    case 'Rejected':
    case 'Approved':
    case 'Effective':
    case 'Superseded':
    case 'Expired':
      return status;
    default:
      return 'default';
  }
}

export function getServiceCategoryLabel(code?: string | null): string {
  if (!code) return '—';
  return SERVICE_CATEGORY_LABELS[code.toUpperCase()] ?? code;
}

export function getUnitOfMeasureLabel(code?: string | null): string {
  if (!code) return '—';
  return UNIT_OF_MEASURE_LABELS[code.toUpperCase()] ?? code;
}
