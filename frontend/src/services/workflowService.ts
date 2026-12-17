import { apiClient } from '@/services/apiClient';
import type {
  CreateDocumentTypeRequest,
  CreateWorkflowDefinitionRequest,
  DocumentTypeItem,
  UpdateDocumentTypeRequest,
  UpdateWorkflowDefinitionRequest,
  WorkflowAssigneeOption,
  WorkflowDefinition,
} from '@/types/workflow';

export async function getDocumentTypes(
  activeOnly = false,
  signal?: AbortSignal
): Promise<DocumentTypeItem[]> {
  const response = await apiClient.get<DocumentTypeItem[]>('/document-types', {
    params: { activeOnly },
    signal,
  });
  return response.data;
}

export async function createDocumentType(
  payload: CreateDocumentTypeRequest
): Promise<DocumentTypeItem> {
  const response = await apiClient.post<DocumentTypeItem>(
    '/document-types',
    payload
  );
  return response.data;
}

export async function updateDocumentType(
  id: string,
  payload: UpdateDocumentTypeRequest
): Promise<DocumentTypeItem> {
  const response = await apiClient.put<DocumentTypeItem>(
    `/document-types/${id}`,
    payload
  );
  return response.data;
}

export async function getWorkflowDefinitions(
  params: { documentTypeCode?: string; activeOnly?: boolean } = {},
  signal?: AbortSignal
): Promise<WorkflowDefinition[]> {
  const response = await apiClient.get<WorkflowDefinition[]>(
    '/workflow-definitions',
    {
      params: {
        documentTypeCode: params.documentTypeCode || undefined,
        activeOnly: params.activeOnly ?? false,
      },
      signal,
    }
  );
  return response.data;
}

export async function getWorkflowDefinitionById(
  id: string,
  signal?: AbortSignal
): Promise<WorkflowDefinition> {
  const response = await apiClient.get<WorkflowDefinition>(
    `/workflow-definitions/${id}`,
    { signal }
  );
  return response.data;
}

export async function getEligibleAssignees(
  role?: string,
  signal?: AbortSignal
): Promise<WorkflowAssigneeOption[]> {
  const response = await apiClient.get<WorkflowAssigneeOption[]>(
    '/workflow-definitions/assignees',
    {
      params: { role: role || undefined },
      signal,
    }
  );
  return response.data;
}

export async function createWorkflowDefinition(
  payload: CreateWorkflowDefinitionRequest
): Promise<WorkflowDefinition> {
  const response = await apiClient.post<WorkflowDefinition>(
    '/workflow-definitions',
    payload
  );
  return response.data;
}

export async function updateWorkflowDefinition(
  id: string,
  payload: UpdateWorkflowDefinitionRequest
): Promise<WorkflowDefinition> {
  const response = await apiClient.put<WorkflowDefinition>(
    `/workflow-definitions/${id}`,
    payload
  );
  return response.data;
}

export async function activateWorkflowDefinition(
  id: string
): Promise<WorkflowDefinition> {
  const response = await apiClient.patch<WorkflowDefinition>(
    `/workflow-definitions/${id}/activate`
  );
  return response.data;
}
