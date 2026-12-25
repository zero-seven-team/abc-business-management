import type { Customer } from '@/types/contract';

export interface CustomerQueryParams {
  activeOnly?: boolean;
  search?: string;
  status?: string;
}

export interface CreateCustomerRequest {
  customerCode: string;
  companyName: string;
  taxCode: string;
  legalRepresentative: string;
  contactPerson: string;
  contactEmail: string;
  contactPhone: string;
  address: string;
}

export interface UpdateCustomerRequest extends CreateCustomerRequest {
  note?: string;
}

export interface UpdateCustomerStatusRequest {
  status: 'Active' | 'Inactive';
  note?: string;
}

export interface CustomerOverviewMetrics {
  totalContracts: number;
  activeContracts: number;
  expiringSoonContracts: number;
  totalActiveContractValue: number;
  totalPriceLists: number;
  effectivePriceLists: number;
  totalActualVolumeRecords: number;
  lockedVolumeRecords: number;
}

export interface CustomerOverviewResponse {
  customer: Customer;
  metrics: CustomerOverviewMetrics;
}

export function getCustomerFormDraftKey(customerId?: string | null): string {
  return customerId
    ? `abc_customer_edit_draft_${customerId}`
    : 'abc_customer_create_draft';
}
