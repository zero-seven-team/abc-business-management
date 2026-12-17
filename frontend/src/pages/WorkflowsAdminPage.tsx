import React, { useCallback, useEffect, useMemo, useState } from 'react';
import axios from 'axios';
import {
  ArrowDown,
  ArrowUp,
  CheckCircle2,
  Edit3,
  FileCog,
  GitBranch,
  Info,
  Loader2,
  Plus,
  Power,
  Trash2,
  UserCheck,
  X,
} from 'lucide-react';
import { Button } from '@/components/ui/button';
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card';
import { Badge } from '@/components/ui/badge';
import { Alert } from '@/components/ui/alert';
import { Input } from '@/components/ui/input';
import { Label } from '@/components/ui/label';
import { Select } from '@/components/ui/select';
import { Textarea } from '@/components/ui/textarea';
import {
  activateWorkflowDefinition,
  createDocumentType,
  createWorkflowDefinition,
  getDocumentTypes,
  getEligibleAssignees,
  getWorkflowDefinitions,
  updateDocumentType,
  updateWorkflowDefinition,
} from '@/services/workflowService';
import {
  extractProblemDetails,
  flattenProblemErrors,
} from '@/services/apiClient';
import {
  ROLE_LIST,
  getRoleMetadata,
  type UserRole,
} from '@/types/auth';
import {
  normalizeWorkflowSteps,
  validateWorkflowSteps,
  type DocumentTypeItem,
  type WorkflowAssigneeOption,
  type WorkflowDefinition,
  type WorkflowStepDefinitionInput,
} from '@/types/workflow';
import { cn, formatDateTimeVN } from '@/lib/utils';

const DOC_TYPE_DRAFT_KEY = 'abc_doc_type_form_draft_v1';
const WORKFLOW_DRAFT_KEY = 'abc_workflow_def_form_draft_v1';

interface DocTypeFormState {
  code: string;
  name: string;
  codePrefix: string;
  requiresApproval: boolean;
  requiresESign: boolean;
  isActive: boolean;
  description: string;
}

const INITIAL_DOC_TYPE_FORM: DocTypeFormState = {
  code: '',
  name: '',
  codePrefix: '',
  requiresApproval: true,
  requiresESign: false,
  isActive: true,
  description: '',
};

interface WorkflowFormState {
  documentTypeId: string;
  name: string;
  description: string;
  activateImmediately: boolean;
  steps: WorkflowStepDefinitionInput[];
}

function createEmptyStep(stepOrder: number): WorkflowStepDefinitionInput {
  return {
    stepOrder,
    stepName: '',
    requiredRole: stepOrder === 1 ? 'Legal' : 'Management',
    defaultAssigneeUserId: null,
    allowReassign: true,
  };
}

export const WorkflowsAdminPage: React.FC = () => {
  const [documentTypes, setDocumentTypes] = useState<DocumentTypeItem[]>([]);
  const [selectedDocTypeId, setSelectedDocTypeId] = useState<string>('');
  const [definitions, setDefinitions] = useState<WorkflowDefinition[]>([]);
  const [assignees, setAssignees] = useState<WorkflowAssigneeOption[]>([]);

  const [loadingInitial, setLoadingInitial] = useState(true);
  const [loadingDefs, setLoadingDefs] = useState(false);
  const [loadError, setLoadError] = useState<string | null>(null);
  const [activatingId, setActivatingId] = useState<string | null>(null);

  const [toast, setToast] = useState<{
    variant: 'success' | 'danger';
    message: string;
  } | null>(null);

  // Modal Loại hồ sơ
  const [docModalOpen, setDocModalOpen] = useState(false);
  const [editingDocType, setEditingDocType] = useState<DocumentTypeItem | null>(
    null
  );
  const [docForm, setDocForm] = useState<DocTypeFormState>(INITIAL_DOC_TYPE_FORM);
  const [docFormDirty, setDocFormDirty] = useState(false);
  const [docSaving, setDocSaving] = useState(false);
  const [docErrors, setDocErrors] = useState<string[]>([]);
  const [confirmDiscardDoc, setConfirmDiscardDoc] = useState(false);

  // Modal Quy trình phê duyệt động
  const [wfModalOpen, setWfModalOpen] = useState(false);
  const [editingWorkflow, setEditingWorkflow] =
    useState<WorkflowDefinition | null>(null);
  const [wfForm, setWfForm] = useState<WorkflowFormState>({
    documentTypeId: '',
    name: '',
    description: '',
    activateImmediately: true,
    steps: [createEmptyStep(1)],
  });
  const [wfFormDirty, setWfFormDirty] = useState(false);
  const [wfSaving, setWfSaving] = useState(false);
  const [wfErrors, setWfErrors] = useState<string[]>([]);
  const [confirmDiscardWf, setConfirmDiscardWf] = useState(false);

  const selectedDocType = useMemo(
    () => documentTypes.find((d) => d.id === selectedDocTypeId) ?? null,
    [documentTypes, selectedDocTypeId]
  );

  const assigneesByRole = useMemo(() => {
    const map = new Map<UserRole, WorkflowAssigneeOption[]>();
    for (const role of ROLE_LIST) {
      map.set(role, []);
    }
    for (const option of assignees) {
      const list = map.get(option.role);
      if (list) list.push(option);
    }
    return map;
  }, [assignees]);

  const loadDocumentTypesAndAssignees = useCallback(
    async (signal?: AbortSignal) => {
      setLoadingInitial(true);
      setLoadError(null);
      try {
        const [typesData, assigneesData] = await Promise.all([
          getDocumentTypes(false, signal),
          getEligibleAssignees(undefined, signal),
        ]);
        setDocumentTypes(typesData);
        setAssignees(assigneesData);
        setSelectedDocTypeId((current) => {
          if (current && typesData.some((item) => item.id === current)) {
            return current;
          }
          const contractType = typesData.find((item) => item.code === 'CONTRACT');
          return contractType?.id ?? typesData[0]?.id ?? '';
        });
      } catch (err) {
        if (axios.isCancel(err)) return;
        const problem = extractProblemDetails(err);
        setLoadError(problem.detail || problem.title);
      } finally {
        if (!signal?.aborted) {
          setLoadingInitial(false);
        }
      }
    },
    []
  );

  const loadDefinitionsForType = useCallback(
    async (docTypeCode: string, signal?: AbortSignal) => {
      if (!docTypeCode) {
        setDefinitions([]);
        return;
      }
      setLoadingDefs(true);
      setLoadError(null);
      try {
        const data = await getWorkflowDefinitions(
          { documentTypeCode: docTypeCode, activeOnly: false },
          signal
        );
        setDefinitions(data);
      } catch (err) {
        if (axios.isCancel(err)) return;
        const problem = extractProblemDetails(err);
        setLoadError(problem.detail || problem.title);
      } finally {
        if (!signal?.aborted) {
          setLoadingDefs(false);
        }
      }
    },
    []
  );

  useEffect(() => {
    const controller = new AbortController();
    void loadDocumentTypesAndAssignees(controller.signal);
    return () => controller.abort();
  }, [loadDocumentTypesAndAssignees]);

  useEffect(() => {
    if (!selectedDocType) {
      setDefinitions([]);
      return;
    }
    const controller = new AbortController();
    void loadDefinitionsForType(selectedDocType.code, controller.signal);
    return () => controller.abort();
  }, [selectedDocType, loadDefinitionsForType]);

  // Chống mất dữ liệu biểu mẫu khi đóng/tải lại trình duyệt
  useEffect(() => {
    const hasUnsaved =
      (docModalOpen && docFormDirty) || (wfModalOpen && wfFormDirty);
    if (!hasUnsaved) return;
    const handleBeforeUnload = (event: BeforeUnloadEvent) => {
      event.preventDefault();
      event.returnValue = '';
    };
    window.addEventListener('beforeunload', handleBeforeUnload);
    return () => window.removeEventListener('beforeunload', handleBeforeUnload);
  }, [docModalOpen, docFormDirty, wfModalOpen, wfFormDirty]);

  // Lưu tạm form vào sessionStorage khi đang soạn
  useEffect(() => {
    if (!docModalOpen || editingDocType || !docFormDirty) return;
    try {
      sessionStorage.setItem(DOC_TYPE_DRAFT_KEY, JSON.stringify(docForm));
    } catch {
      // Bỏ qua nếu trình duyệt chặn storage
    }
  }, [docModalOpen, editingDocType, docFormDirty, docForm]);

  useEffect(() => {
    if (!wfModalOpen || editingWorkflow || !wfFormDirty) return;
    try {
      sessionStorage.setItem(WORKFLOW_DRAFT_KEY, JSON.stringify(wfForm));
    } catch {
      // Bỏ qua nếu trình duyệt chặn storage
    }
  }, [wfModalOpen, editingWorkflow, wfFormDirty, wfForm]);

  const showToast = (variant: 'success' | 'danger', message: string) => {
    setToast({ variant, message });
    window.setTimeout(() => {
      setToast((current) => (current?.message === message ? null : current));
    }, 5000);
  };

  // --- Handlers: Loại hồ sơ ---
  const openCreateDocTypeModal = () => {
    setEditingDocType(null);
    setDocErrors([]);
    setConfirmDiscardDoc(false);

    let initial = INITIAL_DOC_TYPE_FORM;
    let restored = false;
    try {
      const saved = sessionStorage.getItem(DOC_TYPE_DRAFT_KEY);
      if (saved) {
        const parsed = JSON.parse(saved) as Partial<DocTypeFormState>;
        initial = { ...INITIAL_DOC_TYPE_FORM, ...parsed };
        restored = Boolean(parsed.code || parsed.name || parsed.codePrefix);
      }
    } catch {
      initial = INITIAL_DOC_TYPE_FORM;
    }

    setDocForm(initial);
    setDocFormDirty(restored);
    setDocModalOpen(true);
  };

  const openEditDocTypeModal = (item: DocumentTypeItem) => {
    setEditingDocType(item);
    setDocErrors([]);
    setConfirmDiscardDoc(false);
    setDocForm({
      code: item.code,
      name: item.name,
      codePrefix: item.codePrefix,
      requiresApproval: item.requiresApproval,
      requiresESign: item.requiresESign,
      isActive: item.isActive,
      description: item.description ?? '',
    });
    setDocFormDirty(false);
    setDocModalOpen(true);
  };

  const requestCloseDocModal = () => {
    if (docFormDirty && !docSaving) {
      setConfirmDiscardDoc(true);
      return;
    }
    setDocModalOpen(false);
    setConfirmDiscardDoc(false);
  };

  const confirmCloseDocModal = () => {
    if (!editingDocType) {
      try {
        sessionStorage.removeItem(DOC_TYPE_DRAFT_KEY);
      } catch {
        // ignore
      }
    }
    setDocFormDirty(false);
    setConfirmDiscardDoc(false);
    setDocModalOpen(false);
  };

  const handleSaveDocType = async (event: React.FormEvent) => {
    event.preventDefault();
    const validationErrors: string[] = [];
    const code = docForm.code.trim().toUpperCase();
    const name = docForm.name.trim();
    const codePrefix = docForm.codePrefix.trim().toUpperCase();

    if (!editingDocType && !/^[A-Z0-9_]{2,50}$/.test(code)) {
      validationErrors.push(
        'Mã loại hồ sơ chỉ gồm chữ in hoa, chữ số hoặc dấu gạch dưới (2–50 ký tự).'
      );
    }
    if (!name || name.length > 150) {
      validationErrors.push('Tên loại hồ sơ không được để trống (tối đa 150 ký tự).');
    }
    if (!/^[A-Z0-9]{1,20}$/.test(codePrefix)) {
      validationErrors.push(
        'Tiền tố mã chứng từ chỉ gồm chữ in hoa hoặc chữ số (1–20 ký tự).'
      );
    }

    if (validationErrors.length > 0) {
      setDocErrors(validationErrors);
      return;
    }

    setDocSaving(true);
    setDocErrors([]);
    try {
      if (editingDocType) {
        const updated = await updateDocumentType(editingDocType.id, {
          name,
          codePrefix,
          requiresApproval: docForm.requiresApproval,
          requiresESign: docForm.requiresESign,
          isActive: docForm.isActive,
          description: docForm.description.trim() || null,
        });
        setDocumentTypes((prev) =>
          prev.map((item) => (item.id === updated.id ? updated : item))
        );
        showToast('success', `Đã cập nhật loại hồ sơ ${updated.code}.`);
      } else {
        const created = await createDocumentType({
          code,
          name,
          codePrefix,
          requiresApproval: docForm.requiresApproval,
          requiresESign: docForm.requiresESign,
          description: docForm.description.trim() || null,
        });
        try {
          sessionStorage.removeItem(DOC_TYPE_DRAFT_KEY);
        } catch {
          // ignore
        }
        setDocumentTypes((prev) => [...prev, created]);
        setSelectedDocTypeId(created.id);
        showToast('success', `Đã tạo mới loại hồ sơ ${created.code}.`);
      }
      setDocFormDirty(false);
      setDocModalOpen(false);
    } catch (err) {
      const problem = extractProblemDetails(err);
      setDocErrors(flattenProblemErrors(problem));
    } finally {
      setDocSaving(false);
    }
  };

  // --- Handlers: Quy trình phê duyệt ---
  const openCreateWorkflowModal = () => {
    const defaultDocTypeId = selectedDocType?.id || documentTypes[0]?.id || '';
    const defaultLegal = assigneesByRole.get('Legal')?.[0]?.id ?? null;
    const defaultManagement = assigneesByRole.get('Management')?.[0]?.id ?? null;

    let initial: WorkflowFormState = {
      documentTypeId: defaultDocTypeId,
      name: '',
      description: '',
      activateImmediately: true,
      steps: [
        {
          stepOrder: 1,
          stepName: 'Rà soát pháp chế',
          requiredRole: 'Legal',
          defaultAssigneeUserId: defaultLegal,
          allowReassign: true,
        },
        {
          stepOrder: 2,
          stepName: 'Phê duyệt Ban Giám đốc',
          requiredRole: 'Management',
          defaultAssigneeUserId: defaultManagement,
          allowReassign: true,
        },
      ],
    };

    let restored = false;
    try {
      const saved = sessionStorage.getItem(WORKFLOW_DRAFT_KEY);
      if (saved) {
        const parsed = JSON.parse(saved) as Partial<WorkflowFormState>;
        if (
          parsed.documentTypeId === defaultDocTypeId &&
          Array.isArray(parsed.steps) &&
          parsed.steps.length > 0
        ) {
          initial = {
            ...initial,
            ...parsed,
            steps: normalizeWorkflowSteps(parsed.steps),
          };
          restored = Boolean(parsed.name || parsed.description);
        }
      }
    } catch {
      // ignore
    }

    setEditingWorkflow(null);
    setWfErrors([]);
    setConfirmDiscardWf(false);
    setWfForm(initial);
    setWfFormDirty(restored);
    setWfModalOpen(true);
  };

  const openEditWorkflowModal = (def: WorkflowDefinition) => {
    setEditingWorkflow(def);
    setWfErrors([]);
    setConfirmDiscardWf(false);
    setWfForm({
      documentTypeId: def.documentTypeId,
      name: def.name,
      description: def.description ?? '',
      activateImmediately: def.isActive,
      steps: normalizeWorkflowSteps(
        def.steps.map((step) => ({
          stepOrder: step.stepOrder,
          stepName: step.stepName,
          requiredRole: step.requiredRole,
          defaultAssigneeUserId: step.defaultAssigneeUserId ?? null,
          allowReassign: step.allowReassign,
        }))
      ),
    });
    setWfFormDirty(false);
    setWfModalOpen(true);
  };

  const requestCloseWfModal = () => {
    if (wfFormDirty && !wfSaving) {
      setConfirmDiscardWf(true);
      return;
    }
    setWfModalOpen(false);
    setConfirmDiscardWf(false);
  };

  const confirmCloseWfModal = () => {
    if (!editingWorkflow) {
      try {
        sessionStorage.removeItem(WORKFLOW_DRAFT_KEY);
      } catch {
        // ignore
      }
    }
    setWfFormDirty(false);
    setConfirmDiscardWf(false);
    setWfModalOpen(false);
  };

  const updateWfStep = (
    index: number,
    patch: Partial<WorkflowStepDefinitionInput>
  ) => {
    setWfFormDirty(true);
    setWfForm((prev) => {
      const nextSteps = prev.steps.map((step, idx) => {
        if (idx !== index) return step;
        const updated = { ...step, ...patch };
        if (patch.requiredRole && patch.requiredRole !== step.requiredRole) {
          const validOptions = assigneesByRole.get(patch.requiredRole) ?? [];
          const stillValid = validOptions.some(
            (opt) => opt.id === updated.defaultAssigneeUserId
          );
          if (!stillValid) {
            updated.defaultAssigneeUserId = validOptions[0]?.id ?? null;
          }
        }
        return updated;
      });
      return { ...prev, steps: normalizeWorkflowSteps(nextSteps) };
    });
  };

  const addWfStep = () => {
    setWfFormDirty(true);
    setWfForm((prev) => {
      const nextOrder = prev.steps.length + 1;
      const defaultRole: UserRole =
        nextOrder === 1 ? 'Legal' : nextOrder === 2 ? 'Management' : 'Accounting';
      const defaultAssignee = assigneesByRole.get(defaultRole)?.[0]?.id ?? null;
      return {
        ...prev,
        steps: normalizeWorkflowSteps([
          ...prev.steps,
          {
            stepOrder: nextOrder,
            stepName: '',
            requiredRole: defaultRole,
            defaultAssigneeUserId: defaultAssignee,
            allowReassign: true,
          },
        ]),
      };
    });
  };

  const removeWfStep = (index: number) => {
    if (wfForm.steps.length <= 1) return;
    setWfFormDirty(true);
    setWfForm((prev) => ({
      ...prev,
      steps: normalizeWorkflowSteps(prev.steps.filter((_, idx) => idx !== index)),
    }));
  };

  const moveWfStep = (index: number, direction: -1 | 1) => {
    const target = index + direction;
    if (target < 0 || target >= wfForm.steps.length) return;
    setWfFormDirty(true);
    setWfForm((prev) => {
      const cloned = [...prev.steps];
      const [moved] = cloned.splice(index, 1);
      cloned.splice(target, 0, moved);
      return { ...prev, steps: normalizeWorkflowSteps(cloned) };
    });
  };

  const handleSaveWorkflow = async (event: React.FormEvent) => {
    event.preventDefault();
    const errors: string[] = [];
    const name = wfForm.name.trim();
    if (!name || name.length > 150) {
      errors.push('Tên quy trình phê duyệt không được để trống (tối đa 150 ký tự).');
    }
    if (!wfForm.documentTypeId) {
      errors.push('Vui lòng chọn loại hồ sơ áp dụng.');
    }
    const normalizedSteps = normalizeWorkflowSteps(
      wfForm.steps.map((s) => ({
        ...s,
        stepName: s.stepName.trim(),
        defaultAssigneeUserId: s.defaultAssigneeUserId || null,
      }))
    );
    const stepValidation = validateWorkflowSteps(normalizedSteps);
    if (stepValidation) {
      errors.push(stepValidation);
    }

    if (errors.length > 0) {
      setWfErrors(errors);
      return;
    }

    setWfSaving(true);
    setWfErrors([]);
    try {
      if (editingWorkflow) {
        const updated = await updateWorkflowDefinition(editingWorkflow.id, {
          name,
          description: wfForm.description.trim() || null,
          steps: normalizedSteps,
        });
        showToast(
          'success',
          `Đã cập nhật quy trình "${updated.name}" (v${updated.version}).`
        );
      } else {
        const created = await createWorkflowDefinition({
          documentTypeId: wfForm.documentTypeId,
          name,
          description: wfForm.description.trim() || null,
          activateImmediately: wfForm.activateImmediately,
          steps: normalizedSteps,
        });
        try {
          sessionStorage.removeItem(WORKFLOW_DRAFT_KEY);
        } catch {
          // ignore
        }
        setSelectedDocTypeId(created.documentTypeId);
        showToast(
          'success',
          `Đã tạo quy trình "${created.name}" (v${created.version})${
            created.isActive ? ' và kích hoạt áp dụng.' : '.'
          }`
        );
      }

      setWfFormDirty(false);
      setWfModalOpen(false);
      const updatedTypes = await getDocumentTypes(false);
      setDocumentTypes(updatedTypes);
      const targetDocType = updatedTypes.find(
        (item) => item.id === wfForm.documentTypeId
      );
      if (targetDocType) {
        await loadDefinitionsForType(targetDocType.code);
      }
    } catch (err) {
      const problem = extractProblemDetails(err);
      setWfErrors(flattenProblemErrors(problem));
    } finally {
      setWfSaving(false);
    }
  };

  const handleActivateDefinition = async (def: WorkflowDefinition) => {
    setActivatingId(def.id);
    try {
      const activated = await activateWorkflowDefinition(def.id);
      showToast(
        'success',
        `Đã kích hoạt quy trình "${activated.name}" (v${activated.version}) cho ${activated.documentTypeName}.`
      );
      const updatedTypes = await getDocumentTypes(false);
      setDocumentTypes(updatedTypes);
      if (selectedDocType) {
        await loadDefinitionsForType(selectedDocType.code);
      }
    } catch (err) {
      const problem = extractProblemDetails(err);
      showToast('danger', problem.detail || problem.title);
    } finally {
      setActivatingId(null);
    }
  };

  return (
    <div className="space-y-4">
      {/* Top Heading */}
      <div className="flex flex-col gap-3 sm:flex-row sm:items-center sm:justify-between">
        <div className="flex flex-wrap items-baseline gap-2.5">
          <h1 className="text-xl font-semibold leading-snug text-slate-900 whitespace-nowrap">
            Loại hồ sơ &amp; Quy trình duyệt
          </h1>
          {!loadingInitial && (
            <span className="font-mono text-xs text-slate-500 tabular-nums whitespace-nowrap">
              {documentTypes.length} loại hồ sơ
            </span>
          )}
        </div>

        <Button
          onClick={openCreateWorkflowModal}
          disabled={loadingInitial || documentTypes.length === 0}
          data-testid="btn-create-workflow"
          className="shrink-0"
        >
          <Plus className="h-4 w-4" strokeWidth={1.75} />
          <span>Tạo quy trình mới</span>
        </Button>
      </div>

      {toast && (
        <Alert
          variant={toast.variant}
          className="flex items-center justify-between gap-3"
        >
          <span>{toast.message}</span>
        </Alert>
      )}

      {loadError && (
        <Alert variant="danger" title="Không tải được cấu hình quy trình">
          {loadError}
        </Alert>
      )}

      {/* Main 2-Column Grid */}
      <div className="grid grid-cols-1 items-start gap-5 lg:grid-cols-12">
        {/* Left 4/12: Danh mục Loại hồ sơ */}
        <Card className="lg:sticky lg:top-6 lg:col-span-4">
          <CardHeader className="flex flex-row items-center justify-between gap-2 border-b border-slate-200/80 px-4 py-3">
            <CardTitle className="flex items-center gap-2 text-sm whitespace-nowrap">
              <FileCog className="h-4 w-4 text-slate-400" strokeWidth={1.65} />
              <span>Danh mục loại hồ sơ</span>
            </CardTitle>
            <Button
              variant="secondary"
              size="sm"
              onClick={openCreateDocTypeModal}
              data-testid="btn-create-doc-type"
            >
              <Plus className="h-3.5 w-3.5" />
              <span>Thêm</span>
            </Button>
          </CardHeader>

          <CardContent className="p-0">
            {loadingInitial ? (
              <div className="flex items-center justify-center gap-2 py-10 text-xs text-slate-500">
                <Loader2 className="h-4 w-4 animate-spin text-[#1D4ED8]" />
                <span>Đang tải danh mục…</span>
              </div>
            ) : documentTypes.length === 0 ? (
              <div className="px-4 py-8 text-center text-xs text-slate-500">
                Chưa có loại hồ sơ nào được cấu hình
              </div>
            ) : (
              <div className="divide-y divide-slate-200/70">
                {documentTypes.map((docType) => {
                  const isSelected = docType.id === selectedDocTypeId;
                  return (
                    <div
                      key={docType.id}
                      onClick={() => setSelectedDocTypeId(docType.id)}
                      role="button"
                      tabIndex={0}
                      onKeyDown={(e) => {
                        if (e.key === 'Enter' || e.key === ' ') {
                          e.preventDefault();
                          setSelectedDocTypeId(docType.id);
                        }
                      }}
                      data-testid={`doc-type-item-${docType.code}`}
                      className={cn(
                        'cursor-pointer px-4 py-3 transition-colors',
                        isSelected
                          ? 'bg-blue-50/60 ring-1 ring-inset ring-blue-200/80'
                          : 'hover:bg-slate-50/90'
                      )}
                    >
                      <div className="flex items-start justify-between gap-2">
                        <div className="flex min-w-0 items-center gap-2">
                          <span
                            className={cn(
                              'rounded px-1.5 py-0.5 font-mono text-[11px] font-medium whitespace-nowrap',
                              isSelected
                                ? 'bg-[#1D4ED8] text-white'
                                : 'bg-slate-100 text-slate-700'
                            )}
                          >
                            {docType.codePrefix}
                          </span>
                          <div className="min-w-0">
                            <div className="truncate text-xs font-medium text-slate-900">
                              {docType.name}
                            </div>
                            <div className="font-mono text-[10.5px] text-slate-500">
                              {docType.code}
                            </div>
                          </div>
                        </div>

                        <button
                          type="button"
                          title="Chỉnh sửa loại hồ sơ"
                          aria-label={`Chỉnh sửa ${docType.name}`}
                          onClick={(e) => {
                            e.stopPropagation();
                            openEditDocTypeModal(docType);
                          }}
                          className="shrink-0 cursor-pointer rounded-md p-1 text-slate-400 transition-colors hover:bg-white hover:text-slate-700"
                        >
                          <Edit3 className="h-3.5 w-3.5" strokeWidth={1.65} />
                        </button>
                      </div>

                      <div className="mt-2 flex flex-wrap items-center gap-1.5 text-[10.5px]">
                        {!docType.isActive && (
                          <Badge variant="Inactive">Ngưng sử dụng</Badge>
                        )}
                        {docType.requiresApproval && (
                          <span className="rounded bg-slate-100 px-1.5 py-0.5 font-medium text-slate-600">
                            Phê duyệt
                          </span>
                        )}
                        {docType.requiresESign && (
                          <span className="rounded bg-violet-50 px-1.5 py-0.5 font-medium text-violet-700">
                            Ký điện tử
                          </span>
                        )}
                        {docType.activeWorkflowName ? (
                          <span className="truncate text-emerald-700">
                            · {docType.activeWorkflowName}
                          </span>
                        ) : (
                          <span className="text-slate-400">
                            · Chưa có quy trình
                          </span>
                        )}
                      </div>
                    </div>
                  );
                })}
              </div>
            )}
          </CardContent>
        </Card>

        {/* Right 8/12: Các phiên bản quy trình của loại hồ sơ đang chọn */}
        <div className="space-y-4 lg:col-span-8">
          {selectedDocType && (
            <div className="flex flex-wrap items-center justify-between gap-2 rounded-xl border border-slate-200/90 bg-white px-4 py-3 text-xs">
              <div className="flex min-w-0 items-center gap-2 text-slate-600">
                <Info
                  className="h-4 w-4 shrink-0 text-[#0284C7]"
                  strokeWidth={1.65}
                />
                <span>
                  Cấu hình quy trình cho{' '}
                  <strong className="font-medium text-slate-900">
                    {selectedDocType.name}
                  </strong>
                  . Thay đổi chỉ áp dụng cho hồ sơ gửi duyệt mới, không ảnh hưởng
                  các hồ sơ đang trong luồng duyệt.
                </span>
              </div>
            </div>
          )}

          {loadingDefs ? (
            <Card>
              <CardContent className="flex items-center justify-center gap-2 py-14 text-xs text-slate-500">
                <Loader2 className="h-4 w-4 animate-spin text-[#1D4ED8]" />
                <span>Đang tải các phiên bản quy trình…</span>
              </CardContent>
            </Card>
          ) : definitions.length === 0 ? (
            <Card>
              <CardContent className="space-y-3 py-14 text-center">
                <GitBranch
                  className="mx-auto h-7 w-7 text-slate-300"
                  strokeWidth={1.5}
                />
                <div className="text-xs font-medium text-slate-700">
                  Chưa có quy trình phê duyệt nào cho{' '}
                  {selectedDocType?.name || 'loại hồ sơ này'}
                </div>
                <div className="text-[11px] text-slate-500">
                  Khởi tạo quy trình để thiết lập các bước thẩm định và người xử
                  lý mặc định.
                </div>
              </CardContent>
            </Card>
          ) : (
            definitions.map((def) => (
              <Card
                key={def.id}
                data-testid={`workflow-def-card-v${def.version}`}
                className={cn(
                  def.isActive && 'border-emerald-200/90 ring-1 ring-emerald-100'
                )}
              >
                <CardHeader className="flex flex-col gap-3 border-b border-slate-200/80 px-5 py-3.5 sm:flex-row sm:items-center sm:justify-between">
                  <div className="min-w-0 space-y-1">
                    <div className="flex flex-wrap items-center gap-2">
                      <span className="rounded bg-slate-100 px-1.5 py-0.5 font-mono text-[11px] font-semibold text-slate-700">
                        v{def.version}
                      </span>
                      <CardTitle className="text-[15px]">{def.name}</CardTitle>
                      {def.isActive ? (
                        <Badge variant="Active">Đang áp dụng</Badge>
                      ) : (
                        <Badge variant="Inactive">Chưa kích hoạt</Badge>
                      )}
                    </div>
                    {def.description && (
                      <p className="text-xs text-slate-500">{def.description}</p>
                    )}
                    <div className="text-[11px] text-slate-400 tabular-nums">
                      Tạo bởi {def.createdBy} lúc {formatDateTimeVN(def.createdAt)}
                      {def.updatedAt
                        ? ` · Cập nhật ${formatDateTimeVN(def.updatedAt)}`
                        : ''}
                    </div>
                  </div>

                  <div className="flex shrink-0 items-center gap-2">
                    {!def.isActive && (
                      <Button
                        size="sm"
                        disabled={activatingId === def.id}
                        onClick={() => void handleActivateDefinition(def)}
                        data-testid={`btn-activate-workflow-v${def.version}`}
                      >
                        {activatingId === def.id ? (
                          <Loader2 className="h-3.5 w-3.5 animate-spin" />
                        ) : (
                          <Power className="h-3.5 w-3.5" />
                        )}
                        <span>Kích hoạt</span>
                      </Button>
                    )}
                    <Button
                      variant="secondary"
                      size="sm"
                      onClick={() => openEditWorkflowModal(def)}
                      data-testid={`btn-edit-workflow-v${def.version}`}
                    >
                      <Edit3 className="h-3.5 w-3.5" />
                      <span>Chỉnh sửa</span>
                    </Button>
                  </div>
                </CardHeader>

                <CardContent className="p-5">
                  <div className="space-y-2.5">
                    {def.steps.map((step) => {
                      const roleMeta = getRoleMetadata(step.requiredRole);
                      return (
                        <div
                          key={step.id}
                          className="flex flex-col gap-2 rounded-lg border border-slate-200/80 bg-[#F8FAFC] px-3.5 py-2.5 sm:flex-row sm:items-center sm:justify-between"
                        >
                          <div className="flex min-w-0 items-center gap-3">
                            <span className="flex h-6 w-6 shrink-0 items-center justify-center rounded-full bg-[#1D4ED8]/10 font-mono text-xs font-semibold text-[#1D4ED8]">
                              {step.stepOrder}
                            </span>
                            <div className="min-w-0">
                              <div className="text-xs font-medium text-slate-900">
                                {step.stepName}
                              </div>
                              <div className="mt-0.5 flex flex-wrap items-center gap-x-2 gap-y-1 text-[11px] text-slate-500">
                                <span
                                  className={cn(
                                    'rounded px-1.5 py-0.5 font-medium',
                                    roleMeta.badgeClass
                                  )}
                                >
                                  {roleMeta.label}
                                </span>
                                <span className="inline-flex items-center gap-1">
                                  <UserCheck className="h-3 w-3 text-slate-400" />
                                  <span>
                                    {step.defaultAssigneeName ||
                                      'Chọn người duyệt khi gửi'}
                                  </span>
                                </span>
                              </div>
                            </div>
                          </div>

                          <span className="shrink-0 text-[11px] text-slate-500 whitespace-nowrap">
                            {step.allowReassign
                              ? 'Cho phép đổi người duyệt'
                              : 'Cố định người duyệt'}
                          </span>
                        </div>
                      );
                    })}
                  </div>
                </CardContent>
              </Card>
            ))
          )}
        </div>
      </div>

      {/* Modal 1: Tạo / Sửa Loại hồ sơ */}
      {docModalOpen && (
        <div
          className="fixed inset-0 z-50 flex items-center justify-center bg-slate-900/45 p-4"
          role="dialog"
          aria-modal="true"
          aria-labelledby="doc-type-modal-title"
        >
          <div className="flex max-h-[90vh] w-full max-w-lg flex-col overflow-hidden rounded-xl border border-slate-200 bg-white shadow-xl">
            <div className="flex items-center justify-between gap-2 border-b border-slate-200/80 px-5 py-3.5">
              <div className="flex items-center gap-2">
                <h2
                  id="doc-type-modal-title"
                  className="text-base font-semibold text-slate-900"
                >
                  {editingDocType
                    ? 'Chỉnh sửa loại hồ sơ'
                    : 'Thêm loại hồ sơ mới'}
                </h2>
                {editingDocType && (
                  <span className="rounded bg-slate-100 px-2 py-0.5 font-mono text-xs font-medium text-slate-700">
                    {editingDocType.code}
                  </span>
                )}
              </div>
              <button
                type="button"
                onClick={requestCloseDocModal}
                aria-label="Đóng hộp thoại"
                className="cursor-pointer rounded-md p-1 text-slate-400 hover:bg-slate-100 hover:text-slate-700"
              >
                <X className="h-4 w-4" />
              </button>
            </div>

            <form
              onSubmit={handleSaveDocType}
              className="flex flex-1 flex-col overflow-hidden"
            >
              <div className="flex-1 space-y-4 overflow-y-auto px-5 py-4 text-xs">
                {docErrors.length > 0 && (
                  <Alert variant="danger" title="Không thể lưu loại hồ sơ">
                    <ul className="list-disc space-y-1 pl-4">
                      {docErrors.map((err, idx) => (
                        <li key={idx}>{err}</li>
                      ))}
                    </ul>
                  </Alert>
                )}

                {!editingDocType && (
                  <div className="space-y-1.5">
                    <Label htmlFor="doc-type-code">
                      Mã loại hồ sơ <span className="text-[#DC2626]">*</span>
                    </Label>
                    <Input
                      id="doc-type-code"
                      value={docForm.code}
                      onChange={(e) => {
                        setDocFormDirty(true);
                        setDocForm((prev) => ({
                          ...prev,
                          code: e.target.value.toUpperCase(),
                        }));
                      }}
                      placeholder="VD: SERVICE_ORDER"
                      className="font-mono uppercase"
                    />
                  </div>
                )}

                <div className="grid grid-cols-1 gap-4 sm:grid-cols-3">
                  <div className="space-y-1.5 sm:col-span-2">
                    <Label htmlFor="doc-type-name">
                      Tên loại hồ sơ <span className="text-[#DC2626]">*</span>
                    </Label>
                    <Input
                      id="doc-type-name"
                      value={docForm.name}
                      onChange={(e) => {
                        setDocFormDirty(true);
                        setDocForm((prev) => ({ ...prev, name: e.target.value }));
                      }}
                      placeholder="VD: Lệnh điều động dịch vụ"
                    />
                  </div>
                  <div className="space-y-1.5">
                    <Label htmlFor="doc-type-prefix">
                      Tiền tố mã <span className="text-[#DC2626]">*</span>
                    </Label>
                    <Input
                      id="doc-type-prefix"
                      value={docForm.codePrefix}
                      onChange={(e) => {
                        setDocFormDirty(true);
                        setDocForm((prev) => ({
                          ...prev,
                          codePrefix: e.target.value.toUpperCase(),
                        }));
                      }}
                      placeholder="VD: LDV"
                      className="font-mono uppercase"
                    />
                  </div>
                </div>

                <div className="space-y-1.5">
                  <Label htmlFor="doc-type-desc">Mô tả nghiệp vụ</Label>
                  <Textarea
                    id="doc-type-desc"
                    rows={3}
                    value={docForm.description}
                    onChange={(e) => {
                      setDocFormDirty(true);
                      setDocForm((prev) => ({
                        ...prev,
                        description: e.target.value,
                      }));
                    }}
                    placeholder="Ghi chú phạm vi sử dụng của loại hồ sơ..."
                  />
                </div>

                <div className="grid grid-cols-1 gap-2.5 rounded-lg border border-slate-200/80 bg-[#F8FAFC] p-3.5 sm:grid-cols-2">
                  <label className="flex cursor-pointer items-center gap-2 text-xs text-slate-700">
                    <input
                      type="checkbox"
                      checked={docForm.requiresApproval}
                      onChange={(e) => {
                        setDocFormDirty(true);
                        setDocForm((prev) => ({
                          ...prev,
                          requiresApproval: e.target.checked,
                        }));
                      }}
                      className="h-4 w-4 rounded border-slate-300 text-[#1D4ED8]"
                    />
                    <span>Yêu cầu phê duyệt nội bộ</span>
                  </label>
                  <label className="flex cursor-pointer items-center gap-2 text-xs text-slate-700">
                    <input
                      type="checkbox"
                      checked={docForm.requiresESign}
                      onChange={(e) => {
                        setDocFormDirty(true);
                        setDocForm((prev) => ({
                          ...prev,
                          requiresESign: e.target.checked,
                        }));
                      }}
                      className="h-4 w-4 rounded border-slate-300 text-[#1D4ED8]"
                    />
                    <span>Yêu cầu ký điện tử</span>
                  </label>
                  {editingDocType && (
                    <label className="flex cursor-pointer items-center gap-2 text-xs text-slate-700 sm:col-span-2">
                      <input
                        type="checkbox"
                        checked={docForm.isActive}
                        onChange={(e) => {
                          setDocFormDirty(true);
                          setDocForm((prev) => ({
                            ...prev,
                            isActive: e.target.checked,
                          }));
                        }}
                        className="h-4 w-4 rounded border-slate-300 text-[#1D4ED8]"
                      />
                      <span>Đang sử dụng loại hồ sơ này</span>
                    </label>
                  )}
                </div>
              </div>

              <div className="flex items-center justify-end gap-2.5 border-t border-slate-200/80 bg-[#F8FAFC] px-5 py-3">
                <Button
                  variant="secondary"
                  onClick={requestCloseDocModal}
                  disabled={docSaving}
                >
                  Hủy
                </Button>
                <Button type="submit" disabled={docSaving}>
                  {docSaving && <Loader2 className="h-4 w-4 animate-spin" />}
                  <span>{editingDocType ? 'Lưu thay đổi' : 'Tạo loại hồ sơ'}</span>
                </Button>
              </div>
            </form>
          </div>
        </div>
      )}

      {/* Modal 2: Tạo / Chỉnh sửa Quy trình Phê duyệt Động */}
      {wfModalOpen && (
        <div
          className="fixed inset-0 z-50 flex items-center justify-center bg-slate-900/45 p-4"
          role="dialog"
          aria-modal="true"
          aria-labelledby="wf-modal-title"
        >
          <div className="flex max-h-[92vh] w-full max-w-3xl flex-col overflow-hidden rounded-xl border border-slate-200 bg-white shadow-xl">
            <div className="flex items-center justify-between gap-2 border-b border-slate-200/80 px-5 py-3.5">
              <div className="flex items-center gap-2">
                <h2
                  id="wf-modal-title"
                  className="text-base font-semibold text-slate-900"
                >
                  {editingWorkflow
                    ? 'Chỉnh sửa quy trình phê duyệt'
                    : 'Tạo quy trình phê duyệt mới'}
                </h2>
                {editingWorkflow && (
                  <span className="rounded bg-slate-100 px-2 py-0.5 font-mono text-xs font-medium text-slate-700">
                    {editingWorkflow.documentTypeCode} · v{editingWorkflow.version}
                  </span>
                )}
              </div>
              <button
                type="button"
                onClick={requestCloseWfModal}
                aria-label="Đóng hộp thoại"
                className="cursor-pointer rounded-md p-1 text-slate-400 hover:bg-slate-100 hover:text-slate-700"
              >
                <X className="h-4 w-4" />
              </button>
            </div>

            <form
              onSubmit={handleSaveWorkflow}
              className="flex flex-1 flex-col overflow-hidden"
            >
              <div className="flex-1 space-y-4 overflow-y-auto px-5 py-4 text-xs">
                {wfErrors.length > 0 && (
                  <Alert variant="danger" title="Không thể lưu quy trình">
                    <ul className="list-disc space-y-1 pl-4">
                      {wfErrors.map((err, idx) => (
                        <li key={idx}>{err}</li>
                      ))}
                    </ul>
                  </Alert>
                )}

                <div className="grid grid-cols-1 gap-4 sm:grid-cols-2">
                  {!editingWorkflow && (
                    <div className="space-y-1.5">
                      <Label htmlFor="wf-doc-type">
                        Loại hồ sơ áp dụng <span className="text-[#DC2626]">*</span>
                      </Label>
                      <Select
                        id="wf-doc-type"
                        value={wfForm.documentTypeId}
                        onChange={(e) => {
                          setWfFormDirty(true);
                          setWfForm((prev) => ({
                            ...prev,
                            documentTypeId: e.target.value,
                          }));
                        }}
                      >
                        {documentTypes.map((dt) => (
                          <option key={dt.id} value={dt.id}>
                            {dt.codePrefix} — {dt.name}
                          </option>
                        ))}
                      </Select>
                    </div>
                  )}

                  <div
                    className={cn(
                      'space-y-1.5',
                      editingWorkflow && 'sm:col-span-2'
                    )}
                  >
                    <Label htmlFor="wf-name">
                      Tên quy trình <span className="text-[#DC2626]">*</span>
                    </Label>
                    <Input
                      id="wf-name"
                      value={wfForm.name}
                      onChange={(e) => {
                        setWfFormDirty(true);
                        setWfForm((prev) => ({ ...prev, name: e.target.value }));
                      }}
                      placeholder="VD: Quy trình phê duyệt hợp đồng giá trị cao"
                    />
                  </div>
                </div>

                <div className="space-y-1.5">
                  <Label htmlFor="wf-desc">Mô tả quy trình</Label>
                  <Textarea
                    id="wf-desc"
                    rows={2}
                    value={wfForm.description}
                    onChange={(e) => {
                      setWfFormDirty(true);
                      setWfForm((prev) => ({
                        ...prev,
                        description: e.target.value,
                      }));
                    }}
                    placeholder="Phạm vi áp dụng hoặc ghi chú điều kiện phê duyệt..."
                  />
                </div>

                {!editingWorkflow && (
                  <label className="flex cursor-pointer items-center gap-2 rounded-lg border border-slate-200/80 bg-[#F8FAFC] px-3.5 py-2.5 text-xs text-slate-700">
                    <input
                      type="checkbox"
                      checked={wfForm.activateImmediately}
                      onChange={(e) => {
                        setWfFormDirty(true);
                        setWfForm((prev) => ({
                          ...prev,
                          activateImmediately: e.target.checked,
                        }));
                      }}
                      className="h-4 w-4 rounded border-slate-300 text-[#1D4ED8]"
                    />
                    <span>
                      Kích hoạt áp dụng ngay sau khi lưu (tự động thay thế phiên
                      bản cũ)
                    </span>
                  </label>
                )}

                {/* Trình thiết kế bước duyệt động */}
                <div className="space-y-2.5">
                  <div className="flex items-center justify-between">
                    <div className="text-xs font-semibold text-slate-800">
                      Danh sách bước phê duyệt ({wfForm.steps.length} bước)
                    </div>
                    <Button
                      variant="secondary"
                      size="sm"
                      onClick={addWfStep}
                      data-testid="btn-add-workflow-step"
                    >
                      <Plus className="h-3.5 w-3.5" />
                      <span>Thêm bước</span>
                    </Button>
                  </div>

                  <div className="space-y-3">
                    {wfForm.steps.map((step, index) => {
                      const roleOptions =
                        assigneesByRole.get(step.requiredRole) ?? [];
                      return (
                        <div
                          key={index}
                          className="space-y-3 rounded-lg border border-slate-200/90 bg-[#F8FAFC] p-3.5"
                          data-testid={`workflow-step-row-${index + 1}`}
                        >
                          <div className="flex items-center justify-between gap-2">
                            <span className="inline-flex items-center gap-1.5 font-mono text-xs font-semibold text-[#1D4ED8]">
                              <CheckCircle2 className="h-3.5 w-3.5" />
                              <span>Bước {index + 1}</span>
                            </span>

                            <div className="flex items-center gap-1">
                              <button
                                type="button"
                                disabled={index === 0}
                                onClick={() => moveWfStep(index, -1)}
                                title="Di chuyển lên"
                                className="cursor-pointer rounded p-1 text-slate-500 hover:bg-white hover:text-slate-900 disabled:cursor-not-allowed disabled:opacity-35"
                              >
                                <ArrowUp className="h-3.5 w-3.5" />
                              </button>
                              <button
                                type="button"
                                disabled={index === wfForm.steps.length - 1}
                                onClick={() => moveWfStep(index, 1)}
                                title="Di chuyển xuống"
                                className="cursor-pointer rounded p-1 text-slate-500 hover:bg-white hover:text-slate-900 disabled:cursor-not-allowed disabled:opacity-35"
                              >
                                <ArrowDown className="h-3.5 w-3.5" />
                              </button>
                              <button
                                type="button"
                                disabled={wfForm.steps.length <= 1}
                                onClick={() => removeWfStep(index)}
                                title="Xóa bước này"
                                className="cursor-pointer rounded p-1 text-slate-500 hover:bg-red-50 hover:text-[#DC2626] disabled:cursor-not-allowed disabled:opacity-35"
                              >
                                <Trash2 className="h-3.5 w-3.5" />
                              </button>
                            </div>
                          </div>

                          <div className="grid grid-cols-1 gap-3 sm:grid-cols-3">
                            <div className="space-y-1">
                              <Label htmlFor={`step-name-${index}`}>
                                Tên bước <span className="text-[#DC2626]">*</span>
                              </Label>
                              <Input
                                id={`step-name-${index}`}
                                value={step.stepName}
                                onChange={(e) =>
                                  updateWfStep(index, { stepName: e.target.value })
                                }
                                placeholder="VD: Rà soát pháp chế"
                                className="h-9 bg-white text-xs"
                              />
                            </div>

                            <div className="space-y-1">
                              <Label htmlFor={`step-role-${index}`}>
                                Vai trò phòng ban
                              </Label>
                              <Select
                                id={`step-role-${index}`}
                                value={step.requiredRole}
                                onChange={(e) =>
                                  updateWfStep(index, {
                                    requiredRole: e.target.value as UserRole,
                                  })
                                }
                                className="h-9 py-1.5 text-xs"
                              >
                                {ROLE_LIST.map((role) => (
                                  <option key={role} value={role}>
                                    {getRoleMetadata(role).label}
                                  </option>
                                ))}
                              </Select>
                            </div>

                            <div className="space-y-1">
                              <Label htmlFor={`step-assignee-${index}`}>
                                Người duyệt mặc định
                              </Label>
                              <Select
                                id={`step-assignee-${index}`}
                                value={step.defaultAssigneeUserId ?? ''}
                                onChange={(e) =>
                                  updateWfStep(index, {
                                    defaultAssigneeUserId: e.target.value || null,
                                  })
                                }
                                className="h-9 py-1.5 text-xs"
                              >
                                <option value="">Chọn khi gửi duyệt</option>
                                {roleOptions.map((opt) => (
                                  <option key={opt.id} value={opt.id}>
                                    {opt.actorDisplay}
                                  </option>
                                ))}
                              </Select>
                            </div>
                          </div>

                          <label className="flex cursor-pointer items-center gap-2 text-[11px] text-slate-600">
                            <input
                              type="checkbox"
                              checked={step.allowReassign}
                              onChange={(e) =>
                                updateWfStep(index, {
                                  allowReassign: e.target.checked,
                                })
                              }
                              className="h-3.5 w-3.5 rounded border-slate-300 text-[#1D4ED8]"
                            />
                            <span>
                              Cho phép người gửi chọn lại người xử lý cùng phòng
                              ban khi trình duyệt
                            </span>
                          </label>
                        </div>
                      );
                    })}
                  </div>
                </div>
              </div>

              <div className="flex items-center justify-end gap-2.5 border-t border-slate-200/80 bg-[#F8FAFC] px-5 py-3">
                <Button
                  variant="secondary"
                  onClick={requestCloseWfModal}
                  disabled={wfSaving}
                >
                  Hủy
                </Button>
                <Button
                  type="submit"
                  disabled={wfSaving}
                  data-testid="btn-save-workflow"
                >
                  {wfSaving && <Loader2 className="h-4 w-4 animate-spin" />}
                  <span>
                    {editingWorkflow ? 'Lưu quy trình' : 'Tạo quy trình'}
                  </span>
                </Button>
              </div>
            </form>
          </div>
        </div>
      )}

      {/* Modal xác nhận hủy thay đổi chưa lưu */}
      {(confirmDiscardDoc || confirmDiscardWf) && (
        <div
          className="fixed inset-0 z-[60] flex items-center justify-center bg-slate-900/50 p-4"
          role="alertdialog"
          aria-modal="true"
        >
          <div className="w-full max-w-md space-y-4 rounded-xl border border-slate-200 bg-white p-5 shadow-xl">
            <h3 className="text-sm font-semibold text-slate-900">
              Hủy thay đổi chưa lưu?
            </h3>
            <p className="text-xs leading-relaxed text-slate-600">
              Các thông tin vừa nhập sẽ không được lưu vào hệ thống. Bạn có chắc
              chắn muốn đóng biểu mẫu này không?
            </p>
            <div className="flex justify-end gap-2">
              <Button
                variant="secondary"
                size="sm"
                onClick={() => {
                  setConfirmDiscardDoc(false);
                  setConfirmDiscardWf(false);
                }}
              >
                Tiếp tục chỉnh sửa
              </Button>
              <Button
                variant="danger"
                size="sm"
                onClick={
                  confirmDiscardDoc ? confirmCloseDocModal : confirmCloseWfModal
                }
              >
                Hủy bỏ thay đổi
              </Button>
            </div>
          </div>
        </div>
      )}
    </div>
  );
};
