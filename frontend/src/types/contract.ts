export type ContractStatus =
  | 'Draft'
  | 'Submitted'
  | 'UnderReview'
  | 'RevisionRequested'
  | 'Approved'
  | 'Active'
  | 'Rejected'
  | 'Expired'
  | 'Cancelled';

export const CONTRACT_STATUS_LIST: ContractStatus[] = [
  'Draft',
  'Submitted',
  'UnderReview',
  'RevisionRequested',
  'Approved',
  'Active',
  'Rejected',
  'Expired',
  'Cancelled',
];

export function isContractEditableStatus(status?: string | null): boolean {
  return status === 'Draft' || status === 'RevisionRequested';
}

/** Khách hàng trả về từ GET /api/customers */
export interface Customer {
  id: string;
  customerCode: string;
  companyName: string;
  taxCode: string;
  legalRepresentative?: string;
  address?: string;
  contactPerson?: string;
  contactEmail?: string;
  contactPhone?: string;
  status: 'Active' | 'Inactive' | string;
  createdAt?: string;
  updatedAt?: string | null;
}

/** Tệp đính kèm đã lưu ở Backend */
export interface ContractAttachment {
  id: string;
  contractId: string;
  fileName: string;
  contentType: string;
  fileSize: number;
  uploadedAt: string;
  uploadedBy: string;
}

/**
 * Body của POST /api/contracts.
 */
export interface CreateContractDraftRequest {
  contractName: string;
  customerId: string;
  effectiveFrom: string; // yyyy-MM-dd
  effectiveTo: string; // yyyy-MM-dd
  contractValue: string; // Decimal chính xác; service gửi dưới dạng JSON number.
  currency: 'VND';
  paymentTerms: string;
  serviceTerms: string;
}

/** Body của PUT /api/contracts/{id} */
export interface UpdateContractRequest extends CreateContractDraftRequest {
  note?: string;
}

/** Item trả về từ GET /api/contracts */
export interface ContractSummary {
  id: string;
  contractCode: string;
  contractName: string;
  customerId: string;
  customerCode: string;
  customerName: string;
  effectiveFrom: string;
  effectiveTo: string;
  contractValue: number;
  currency: string;
  status: ContractStatus;
  attachmentCount: number;
  createdBy: string;
  createdAt: string;
  updatedBy?: string | null;
  updatedAt?: string | null;
  currentStepOrder?: number | null;
  totalSteps?: number | null;
  currentStepName?: string | null;
  currentAssigneeName?: string | null;
}

/** Response của POST /api/contracts, GET /api/contracts/{id} và PUT /api/contracts/{id} */
export interface ContractDraftResponse {
  id: string;
  contractCode: string;
  contractName: string;
  customerId: string;
  customerCode: string;
  customerName: string;
  customerTaxCode?: string;
  customerLegalRepresentative?: string;
  customerContactPerson?: string;
  customerAddress?: string;
  effectiveFrom: string;
  effectiveTo: string;
  contractValue: number;
  currency: string;
  paymentTerms: string;
  serviceTerms: string;
  status: ContractStatus;
  createdBy: string;
  createdAt: string;
  updatedBy?: string | null;
  updatedAt?: string | null;
  attachments: ContractAttachment[];
}

export type ContractDetail = ContractDraftResponse;

export interface ContractQueryParams {
  search?: string;
  customerId?: string;
  status?: string;
  page?: number;
  pageSize?: number;
  sortBy?: 'createdAt' | 'contractValue' | 'effectiveFrom' | 'contractCode';
  sortDir?: 'asc' | 'desc';
}

/** Response của POST /api/contracts/{id}/attachments */
export interface UploadContractAttachmentsResponse {
  contractId: string;
  uploadedCount: number;
  attachments: ContractAttachment[];
}

export interface ProblemDetailsError {
  type?: string;
  title: string;
  status: number;
  detail?: string;
  instance?: string;
  traceId?: string;
  errorCode?: string;
  errors?: Record<string, string[]>;
}
