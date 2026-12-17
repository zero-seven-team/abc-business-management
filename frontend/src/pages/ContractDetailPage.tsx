import React, { useEffect, useState } from 'react';
import { useNavigate, useParams } from 'react-router-dom';
import axios from 'axios';
import {
  ArrowLeft,
  Building2,
  Calendar,
  Clock,
  Download,
  Edit3,
  FileText,
  Loader2,
  Lock,
  Paperclip,
  User as UserIcon,
} from 'lucide-react';
import { Button } from '@/components/ui/button';
import {
  Card,
  CardContent,
  CardHeader,
  CardTitle,
} from '@/components/ui/card';
import {
  Badge,
  getContractBadgeVariant,
  getContractStatusLabel,
} from '@/components/ui/badge';
import { Alert } from '@/components/ui/alert';
import { useAuth } from '@/context/AuthContext';
import {
  downloadContractAttachment,
  getContractById,
} from '@/services/contractService';
import { extractProblemDetails } from '@/services/apiClient';
import {
  isContractEditableStatus,
  type ContractDetail,
} from '@/types/contract';
import { formatFileSize } from '@/lib/contractSchema';
import {
  formatCurrencyVND,
  formatDateTimeVN,
  formatDateVN,
} from '@/lib/utils';

export const ContractDetailPage: React.FC = () => {
  const { id } = useParams<{ id: string }>();
  const navigate = useNavigate();
  const { hasRole } = useAuth();
  const canManageContracts = hasRole('Sales', 'Admin');

  const [contract, setContract] = useState<ContractDetail | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [downloadingId, setDownloadingId] = useState<string | null>(null);
  const [downloadError, setDownloadError] = useState<string | null>(null);

  useEffect(() => {
    if (!id) {
      setError('Không xác định được mã định danh hợp đồng.');
      setLoading(false);
      return;
    }

    const controller = new AbortController();
    setLoading(true);
    setError(null);

    getContractById(id, controller.signal)
      .then((data) => setContract(data))
      .catch((err) => {
        if (axios.isCancel(err)) return;
        const problem = extractProblemDetails(err);
        setError(problem.detail || problem.title);
      })
      .finally(() => {
        if (!controller.signal.aborted) setLoading(false);
      });

    return () => controller.abort();
  }, [id]);

  const handleDownload = async (attachmentId: string, fileName: string) => {
    if (!contract) return;
    setDownloadError(null);
    setDownloadingId(attachmentId);
    try {
      await downloadContractAttachment(contract.id, attachmentId, fileName);
    } catch (err) {
      const problem = extractProblemDetails(err);
      setDownloadError(problem.detail || problem.title);
    } finally {
      setDownloadingId(null);
    }
  };

  if (loading) {
    return (
      <div className="flex items-center justify-center gap-2 py-20 text-xs text-slate-500">
        <Loader2 className="h-4 w-4 animate-spin text-[#1D4ED8]" />
        <span>Đang tải chi tiết hợp đồng…</span>
      </div>
    );
  }

  if (error || !contract) {
    return (
      <div className="space-y-4">
        <Alert variant="danger" title="Không thể hiển thị hồ sơ hợp đồng">
          {error || 'Không tìm thấy hợp đồng theo yêu cầu.'}
        </Alert>
        <Button variant="secondary" onClick={() => navigate('/contracts')}>
          <ArrowLeft className="h-4 w-4" />
          Quay về danh sách hợp đồng
        </Button>
      </div>
    );
  }

  const isEditable = isContractEditableStatus(contract.status);

  return (
    <div className="space-y-4">
      {/* Top Heading */}
      <div className="flex flex-col gap-3 sm:flex-row sm:items-start sm:justify-between">
        <div className="min-w-0 space-y-1.5">
          <div className="flex flex-wrap items-center gap-2">
            <span className="rounded-md bg-blue-50/80 px-2 py-0.5 font-mono text-xs font-medium text-[#1D4ED8] ring-1 ring-inset ring-blue-200/80">
              {contract.contractCode}
            </span>
            <Badge variant={getContractBadgeVariant(contract.status)}>
              {getContractStatusLabel(contract.status)}
            </Badge>
          </div>
          <h1 className="text-xl font-semibold leading-snug text-slate-900">
            {contract.contractName}
          </h1>
        </div>

        <Button
          variant="secondary"
          size="sm"
          onClick={() => navigate('/contracts')}
          className="shrink-0"
        >
          <ArrowLeft className="h-3.5 w-3.5" />
          <span>Danh sách hợp đồng</span>
        </Button>
      </div>

      {/* 2-Column Layout: 8/12 main + 4/12 sticky */}
      <div className="grid grid-cols-1 items-start gap-5 lg:grid-cols-12">
        {/* Cột chính (8/12) */}
        <div className="space-y-4 lg:col-span-8">
          {/* Thông tin thương mại & Khách hàng */}
          <Card>
            <CardHeader className="border-b border-slate-200/80 px-5 py-3">
              <CardTitle className="text-[15px]">
                Thông tin thương mại &amp; Khách hàng
              </CardTitle>
            </CardHeader>
            <CardContent className="grid grid-cols-1 gap-4 p-5 text-xs sm:grid-cols-2">
              <div className="sm:col-span-2 rounded-lg border border-slate-200/80 bg-[#F8FAFC] p-3.5">
                <div className="flex items-start gap-2.5">
                  <Building2 className="mt-0.5 h-4 w-4 shrink-0 text-slate-400" strokeWidth={1.65} />
                  <div className="min-w-0 flex-1 space-y-1">
                    <div className="font-medium text-slate-900">
                      <span className="font-mono text-[#1D4ED8]">
                        {contract.customerCode}
                      </span>{' '}
                      — {contract.customerName}
                    </div>
                    <div className="flex flex-wrap gap-x-4 gap-y-1 text-[11px] text-slate-600">
                      {contract.customerTaxCode && (
                        <span>
                          Mã số thuế:{' '}
                          <strong className="font-mono font-medium text-slate-800">
                            {contract.customerTaxCode}
                          </strong>
                        </span>
                      )}
                      {contract.customerLegalRepresentative && (
                        <span>
                          Người đại diện:{' '}
                          <strong className="font-medium text-slate-800">
                            {contract.customerLegalRepresentative}
                          </strong>
                        </span>
                      )}
                      {contract.customerContactPerson && (
                        <span>
                          Liên hệ:{' '}
                          <strong className="font-medium text-slate-800">
                            {contract.customerContactPerson}
                          </strong>
                        </span>
                      )}
                    </div>
                    {contract.customerAddress && (
                      <div className="text-[11px] text-slate-500">
                        Địa chỉ: {contract.customerAddress}
                      </div>
                    )}
                  </div>
                </div>
              </div>

              <div>
                <div className="text-slate-500">Thời hạn hiệu lực</div>
                <div className="mt-1 flex items-center gap-1.5 font-mono text-xs font-medium text-slate-900 tabular-nums">
                  <Calendar className="h-3.5 w-3.5 text-slate-400" strokeWidth={1.65} />
                  <span>
                    {formatDateVN(contract.effectiveFrom)} –{' '}
                    {formatDateVN(contract.effectiveTo)}
                  </span>
                </div>
              </div>

              <div>
                <div className="text-slate-500">Giá trị hợp đồng</div>
                <div className="mt-1 font-mono text-base font-semibold text-slate-900 tabular-nums">
                  {formatCurrencyVND(contract.contractValue)}{' '}
                  <span className="font-sans text-xs font-normal text-slate-500">
                    {contract.currency || 'VND'}
                  </span>
                </div>
              </div>
            </CardContent>
          </Card>

          {/* Điều khoản thanh toán & dịch vụ */}
          <Card>
            <CardHeader className="border-b border-slate-200/80 px-5 py-3">
              <CardTitle className="text-[15px]">
                Điều khoản thanh toán &amp; dịch vụ
              </CardTitle>
            </CardHeader>
            <CardContent className="space-y-4 p-5 text-xs">
              <div>
                <div className="font-medium text-slate-700">
                  Điều khoản thanh toán
                </div>
                <p className="mt-1.5 whitespace-pre-line rounded-lg border border-slate-200/80 bg-[#F8FAFC] p-3 leading-relaxed text-slate-700">
                  {contract.paymentTerms}
                </p>
              </div>

              <div>
                <div className="font-medium text-slate-700">
                  Điều khoản dịch vụ
                </div>
                <p className="mt-1.5 whitespace-pre-line rounded-lg border border-slate-200/80 bg-[#F8FAFC] p-3 leading-relaxed text-slate-700">
                  {contract.serviceTerms}
                </p>
              </div>
            </CardContent>
          </Card>

          {/* Tệp đính kèm */}
          <Card>
            <CardHeader className="border-b border-slate-200/80 px-5 py-3">
              <CardTitle className="flex items-center gap-2 text-[15px]">
                <Paperclip className="h-4 w-4 text-slate-400" strokeWidth={1.65} />
                <span>Tệp đính kèm</span>
                <span className="font-mono text-xs font-normal text-slate-400 tabular-nums">
                  {contract.attachments.length}
                </span>
              </CardTitle>
            </CardHeader>
            <CardContent className="space-y-3 p-5">
              {downloadError && (
                <Alert variant="danger">{downloadError}</Alert>
              )}

              {contract.attachments.length === 0 ? (
                <div className="rounded-lg border border-dashed border-slate-200 bg-[#F8FAFC] p-6 text-center text-xs text-slate-500">
                  Chưa có tệp đính kèm nào cho hợp đồng này
                </div>
              ) : (
                <ul className="divide-y divide-slate-200/70 rounded-lg border border-slate-200/80">
                  {contract.attachments.map((att) => (
                    <li
                      key={att.id}
                      className="flex flex-col gap-2.5 px-4 py-3 sm:flex-row sm:items-center sm:justify-between"
                    >
                      <div className="flex min-w-0 items-start gap-2.5">
                        <div className="flex h-8 w-8 shrink-0 items-center justify-center rounded-md border border-slate-200/80 bg-slate-50 text-slate-500">
                          <FileText className="h-4 w-4" strokeWidth={1.65} />
                        </div>
                        <div className="min-w-0">
                          <div className="truncate text-xs font-medium text-slate-900">
                            {att.fileName}
                          </div>
                          <div className="mt-0.5 text-[11px] text-slate-500 tabular-nums">
                            {formatFileSize(att.fileSize)} · Tải lên bởi{' '}
                            {att.uploadedBy} lúc {formatDateTimeVN(att.uploadedAt)}
                          </div>
                        </div>
                      </div>

                      <Button
                        variant="secondary"
                        size="sm"
                        disabled={downloadingId === att.id}
                        onClick={() => void handleDownload(att.id, att.fileName)}
                        className="shrink-0"
                      >
                        {downloadingId === att.id ? (
                          <Loader2 className="h-3.5 w-3.5 animate-spin" />
                        ) : (
                          <Download className="h-3.5 w-3.5" />
                        )}
                        <span>Tải xuống</span>
                      </Button>
                    </li>
                  ))}
                </ul>
              )}
            </CardContent>
          </Card>
        </div>

        {/* Cột phụ (4/12 sticky) */}
        <div className="space-y-4 lg:sticky lg:top-6 lg:col-span-4">
          {/* Thẻ Tác vụ hợp đồng */}
          <Card>
            <CardHeader className="border-b border-[#E2E8F0] py-3.5 px-5">
              <CardTitle className="text-sm">Thao tác hồ sơ</CardTitle>
            </CardHeader>
            <CardContent className="space-y-3 p-4">
              {canManageContracts && isEditable ? (
                <Button
                  className="w-full"
                  onClick={() => navigate(`/contracts/${contract.id}/edit`)}
                  data-testid="btn-edit-contract"
                >
                  <Edit3 className="h-4 w-4" />
                  <span>Chỉnh sửa hợp đồng</span>
                </Button>
              ) : (
                <div className="rounded-lg border border-[#E2E8F0] bg-[#F8FAFC] p-3 text-xs text-slate-600">
                  <div className="flex items-start gap-2">
                    <Lock className="mt-0.5 h-4 w-4 shrink-0 text-slate-400" />
                    <div className="leading-relaxed">
                      {!canManageContracts ? (
                        <span>
                          Tài khoản hiện tại chỉ có quyền xem thông tin và tải
                          tệp đính kèm hợp đồng.
                        </span>
                      ) : (
                        <span>
                          Hợp đồng đang ở trạng thái{' '}
                          <strong>
                            {getContractStatusLabel(contract.status)}
                          </strong>
                          . Chỉ được phép chỉnh sửa khi hợp đồng ở trạng thái{' '}
                          <strong>Bản nháp</strong> hoặc{' '}
                          <strong>Yêu cầu chỉnh sửa</strong>.
                        </span>
                      )}
                    </div>
                  </div>
                </div>
              )}
            </CardContent>
          </Card>

          {/* Thẻ Thông tin kiểm toán */}
          <Card>
            <CardHeader className="border-b border-[#E2E8F0] py-3.5 px-5">
              <CardTitle className="text-sm">Lịch sử cập nhật</CardTitle>
            </CardHeader>
            <CardContent className="space-y-3 p-4 text-xs">
              <div className="space-y-1">
                <div className="flex items-center gap-1.5 text-[11px] text-slate-500">
                  <UserIcon className="h-3.5 w-3.5" />
                  <span>Người khởi tạo</span>
                </div>
                <div className="font-semibold text-slate-900">
                  {contract.createdBy}
                </div>
                <div className="flex items-center gap-1 text-[11px] text-slate-500">
                  <Clock className="h-3 w-3" />
                  <span>{formatDateTimeVN(contract.createdAt)}</span>
                </div>
              </div>

              <div className="h-px bg-[#E2E8F0]" />

              <div className="space-y-1">
                <div className="flex items-center gap-1.5 text-[11px] text-slate-500">
                  <UserIcon className="h-3.5 w-3.5" />
                  <span>Cập nhật gần nhất</span>
                </div>
                <div className="font-semibold text-slate-900">
                  {contract.updatedBy || contract.createdBy}
                </div>
                <div className="flex items-center gap-1 text-[11px] text-slate-500">
                  <Clock className="h-3 w-3" />
                  <span>
                    {formatDateTimeVN(contract.updatedAt || contract.createdAt)}
                  </span>
                </div>
              </div>
            </CardContent>
          </Card>
        </div>
      </div>
    </div>
  );
};
