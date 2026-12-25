import React from 'react';
import { SubmitDocumentModal } from '@/components/approvals/SubmitDocumentModal';
import { submitContract } from '@/services/contractService';
import type { SubmitContractResponse } from '@/types/workflow';

export interface SubmitContractModalProps {
  open: boolean;
  contractId: string;
  contractCode: string;
  contractName: string;
  onClose: () => void;
  onSubmitted: (result: SubmitContractResponse) => void;
}

export const SubmitContractModal: React.FC<SubmitContractModalProps> = ({
  open,
  contractId,
  contractCode,
  contractName,
  onClose,
  onSubmitted,
}) => {
  return (
    <SubmitDocumentModal<SubmitContractResponse>
      open={open}
      documentTypeCode="CONTRACT"
      documentId={contractId}
      documentCode={contractCode}
      documentTitle={contractName}
      modalTitle="Gửi duyệt hợp đồng"
      onSubmitDocument={(payload, idempotencyKey) =>
        submitContract(contractId, payload, idempotencyKey)
      }
      onClose={onClose}
      onSubmitted={onSubmitted}
    />
  );
};
