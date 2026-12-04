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
