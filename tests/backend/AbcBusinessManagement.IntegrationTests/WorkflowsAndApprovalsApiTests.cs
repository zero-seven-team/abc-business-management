using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using AbcBusinessManagement.Application.Common.Models;
using AbcBusinessManagement.Application.DTOs.AuditLogs;
using AbcBusinessManagement.Application.DTOs.Contracts;
using AbcBusinessManagement.Application.DTOs.Workflows;
using AbcBusinessManagement.Domain.Constants;
using Microsoft.EntityFrameworkCore;

namespace AbcBusinessManagement.IntegrationTests;

[Collection(ApiCollection.Name)]
public sealed class WorkflowsAndApprovalsApiTests(ApiDatabaseFixture fixture)
{
    private static readonly Guid ContractDocumentTypeId = Guid.Parse("33333333-3333-3333-3333-333333333301");
    private static readonly Guid DefaultContractWorkflowId = Guid.Parse("44444444-4444-4444-4444-444444444401");
    private static readonly Guid SalesUserId = Guid.Parse("22222222-2222-2222-2222-222222222202");
    private static readonly Guid AccountingUserId = Guid.Parse("22222222-2222-2222-2222-222222222204");
    private static readonly Guid LegalUserId = Guid.Parse("22222222-2222-2222-2222-222222222205");
    private static readonly Guid ManagementUserId = Guid.Parse("22222222-2222-2222-2222-222222222206");
    private static readonly Guid SecondManagementUserId = Guid.Parse("22222222-2222-2222-2222-222222222207");
    private static async Task<ContractDto> CreateSubmittableContractAsync(
        HttpClient salesClient,
        string name)
    {
        var created = await TestData.CreateContractAsync(salesClient, name);
        await UploadSamplePdfAsync(salesClient, created.Id, "ho-so-hop-dong.pdf");
        return created;
    }

    private static async Task UploadSamplePdfAsync(
        HttpClient client,
        Guid contractId,
        string fileName)
    {
        var pdfBytes = Encoding.ASCII.GetBytes("%PDF-1.4\n%ABC Logistics Sprint 03 test\n%%EOF\n");
        using var form = new MultipartFormDataContent();
        var content = new ByteArrayContent(pdfBytes);
        content.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
        form.Add(content, "files", fileName);

        var uploadResp = await client.PostAsync($"/api/contracts/{contractId}/attachments", form);
        Assert.Equal(HttpStatusCode.Created, uploadResp.StatusCode);
    }

    private static async Task<HttpResponseMessage> PostSubmitWithKeyAsync(
        HttpClient client,
        Guid contractId,
        string? idempotencyKey,
        SubmitContractRequest? body = null)
    {
        using var req = new HttpRequestMessage(HttpMethod.Post, $"/api/contracts/{contractId}/submit");
        if (!string.IsNullOrWhiteSpace(idempotencyKey))
        {
            req.Headers.Add("Idempotency-Key", idempotencyKey);
        }

        if (body is not null)
        {
            req.Content = JsonContent.Create(body);
        }

        return await client.SendAsync(req);
    }

    private async Task RestoreDefaultContractWorkflowAsync(HttpClient adminClient, params Guid[] deleteDefinitionIds)
    {
        var activateResp = await adminClient.PatchAsync(
            $"/api/workflow-definitions/{DefaultContractWorkflowId}/activate",
            null);
        activateResp.EnsureSuccessStatusCode();

        if (deleteDefinitionIds.Length > 0)
        {
            await using var db = fixture.CreateDbContext();
            var usedDefIds = await db.WorkflowInstances
                .AsNoTracking()
                .Where(w => deleteDefinitionIds.Contains(w.WorkflowDefinitionId))
                .Select(w => w.WorkflowDefinitionId)
                .Distinct()
                .ToListAsync();

            var removable = deleteDefinitionIds.Except(usedDefIds).ToArray();
            if (removable.Length > 0)
            {
                await db.WorkflowDefinitions
                    .Where(w => removable.Contains(w.Id))
                    .ExecuteDeleteAsync();
            }
        }
    }

    [Fact]
    public async Task DocumentTypes_CrudAndRbac_WorksEndToEnd()
    {
        using var adminClient = await fixture.CreateAuthenticatedClientAsync("admin", "Admin@123");
        using var salesClient = fixture.CreateSalesClient();
        using var legalClient = await fixture.CreateAuthenticatedClientAsync("dung.pham", "Legal@123");

        // Mọi vai trò đều xem được danh mục loại hồ sơ
        var salesGet = await salesClient.GetAsync("/api/document-types?activeOnly=true");
        Assert.Equal(HttpStatusCode.OK, salesGet.StatusCode);
        var seededTypes = await salesGet.Content.ReadFromJsonAsync<List<DocumentTypeResponse>>(TestData.Json);
        Assert.NotNull(seededTypes);
        Assert.Contains(seededTypes, x => x.Code == "CONTRACT" && x.ActiveWorkflowDefinitionId != null);

        // Chặn non-Admin tạo loại hồ sơ (403)
        var nonAdminCreate = await legalClient.PostAsJsonAsync("/api/document-types", new CreateDocumentTypeRequest
        {
            Code = "UNAUTHORIZED_TYPE",
            Name = "Không có quyền",
            CodePrefix = "UN",
            RequiresApproval = true
        });
        Assert.Equal(HttpStatusCode.Forbidden, nonAdminCreate.StatusCode);

        // Trùng code không phân biệt hoa thường -> 409 DOCUMENT_TYPE_CODE_EXISTS
        var duplicateResp = await adminClient.PostAsJsonAsync("/api/document-types", new CreateDocumentTypeRequest
        {
            Code = "contract",
            Name = "Trùng hợp đồng",
            CodePrefix = "HD2",
            RequiresApproval = true
        });
        Assert.Equal(HttpStatusCode.Conflict, duplicateResp.StatusCode);
        var dupProblem = await duplicateResp.Content.ReadFromJsonAsync<ProblemDto>(TestData.Json);
        Assert.Equal("DOCUMENT_TYPE_CODE_EXISTS", dupProblem!.ErrorCode);

        // Admin tạo mới + cập nhật thành công và dọn trong finally
        var uniqueCode = $"TEST_DOC_{Guid.NewGuid().ToString("N")[..8].ToUpperInvariant()}";
        Guid? createdId = null;
        try
        {
            var createResp = await adminClient.PostAsJsonAsync("/api/document-types", new CreateDocumentTypeRequest
            {
                Code = uniqueCode,
                Name = "Lệnh dịch vụ kiểm thử",
                CodePrefix = "LDV",
                RequiresApproval = true,
                RequiresESign = false,
                Description = "Loại hồ sơ phục vụ kiểm thử tự động PB-08."
            });
            Assert.Equal(HttpStatusCode.Created, createResp.StatusCode);
            var created = await createResp.Content.ReadFromJsonAsync<DocumentTypeResponse>(TestData.Json);
            Assert.NotNull(created);
            createdId = created.Id;
            Assert.Equal(uniqueCode, created.Code);

            var updateResp = await adminClient.PutAsJsonAsync($"/api/document-types/{created.Id}", new UpdateDocumentTypeRequest
            {
                Name = "Lệnh dịch vụ đã cập nhật",
                CodePrefix = "LDV2",
                RequiresApproval = true,
                RequiresESign = true,
                IsActive = true,
                Description = "Đã bật ký điện tử."
            });
            Assert.Equal(HttpStatusCode.OK, updateResp.StatusCode);
            var updated = await updateResp.Content.ReadFromJsonAsync<DocumentTypeResponse>(TestData.Json);
            Assert.Equal("Lệnh dịch vụ đã cập nhật", updated!.Name);
            Assert.True(updated.RequiresESign);
            Assert.Equal(uniqueCode, updated.Code);
        }
        finally
        {
            if (createdId.HasValue)
            {
                await using var db = fixture.CreateDbContext();
                await db.DocumentTypes.Where(x => x.Id == createdId.Value).ExecuteDeleteAsync();
            }
        }
    }

    [Fact]
    public async Task WorkflowDefinitions_ValidationActivationAndSnapshotIsolation_WorksEndToEnd()
    {
        using var adminClient = await fixture.CreateAuthenticatedClientAsync("admin", "Admin@123");
        using var salesClient = fixture.CreateSalesClient();
        using var managerClient = await fixture.CreateAuthenticatedClientAsync("huy.vo", "Director@123");

        // Non-Admin bị chặn 403
        var forbiddenResp = await managerClient.PostAsJsonAsync("/api/workflow-definitions", new CreateWorkflowDefinitionRequest
        {
            DocumentTypeId = ContractDocumentTypeId,
            Name = "Không được phép",
            ActivateImmediately = false,
            Steps =
            [
                new WorkflowStepDefinitionInput { StepOrder = 1, StepName = "Duyệt", RequiredRole = RoleConstants.Management }
            ]
        });
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenResp.StatusCode);

        // Chặn steps rỗng hoặc stepOrder nhảy cóc (422 INVALID_WORKFLOW_STEPS)
        var gapStepsResp = await adminClient.PostAsJsonAsync("/api/workflow-definitions", new CreateWorkflowDefinitionRequest
        {
            DocumentTypeId = ContractDocumentTypeId,
            Name = "Quy trình lỗi thứ tự",
            ActivateImmediately = false,
            Steps =
            [
                new WorkflowStepDefinitionInput { StepOrder = 1, StepName = "Bước 1", RequiredRole = RoleConstants.Legal },
                new WorkflowStepDefinitionInput { StepOrder = 3, StepName = "Bước 3", RequiredRole = RoleConstants.Management }
            ]
        });
        Assert.Equal(HttpStatusCode.UnprocessableEntity, gapStepsResp.StatusCode);
        var gapProblem = await gapStepsResp.Content.ReadFromJsonAsync<ProblemDto>(TestData.Json);
        Assert.Equal("INVALID_WORKFLOW_STEPS", gapProblem!.ErrorCode);

        // Chặn gán defaultAssigneeUserId sai role (422 INVALID_STEP_ASSIGNEE)
        var wrongRoleResp = await adminClient.PostAsJsonAsync("/api/workflow-definitions", new CreateWorkflowDefinitionRequest
        {
            DocumentTypeId = ContractDocumentTypeId,
            Name = "Quy trình sai vai trò người duyệt",
            ActivateImmediately = false,
            Steps =
            [
                new WorkflowStepDefinitionInput
                {
                    StepOrder = 1,
                    StepName = "Rà soát pháp chế",
                    RequiredRole = RoleConstants.Legal,
                    DefaultAssigneeUserId = SalesUserId // Sales != Legal
                }
            ]
        });
        Assert.Equal(HttpStatusCode.UnprocessableEntity, wrongRoleResp.StatusCode);
        var wrongRoleProblem = await wrongRoleResp.Content.ReadFromJsonAsync<ProblemDto>(TestData.Json);
        Assert.Equal("INVALID_STEP_ASSIGNEE", wrongRoleProblem!.ErrorCode);

        // Kiểm tra GET /assignees trả đủ cả 2 tài khoản Management (huy.vo & lan.nguyen)
        var mgmtAssignees = await salesClient.GetFromJsonAsync<List<WorkflowAssigneeOptionResponse>>(
            "/api/workflow-definitions/assignees?role=Management",
            TestData.Json);
        Assert.NotNull(mgmtAssignees);
        Assert.Contains(mgmtAssignees, u => u.Id == ManagementUserId);
        Assert.Contains(mgmtAssignees, u => u.Id == SecondManagementUserId);

        // Kiểm chứng tách biệt Tầng 1 & Tầng 2 (TC-PB08-13):
        // H1 gửi theo v1 (2 bước), sau đó Admin kích hoạt v2 (3 bước) -> H1 vẫn giữ nguyên 2 bước, H2 chạy theo 3 bước
        Guid? newDefId = null;
        try
        {
            var contractH1 = await CreateSubmittableContractAsync(salesClient, "Hợp đồng H1 kiểm chứng snapshot v1");
            var submitH1 = await PostSubmitWithKeyAsync(salesClient, contractH1.Id, $"snap-h1-{Guid.NewGuid():N}");
            Assert.Equal(HttpStatusCode.Created, submitH1.StatusCode);
            var h1Result = await submitH1.Content.ReadFromJsonAsync<SubmitContractResponse>(TestData.Json);
            Assert.Equal(2, h1Result!.WorkflowInstance.Steps.Count);

            var createThreeStep = await adminClient.PostAsJsonAsync("/api/workflow-definitions", new CreateWorkflowDefinitionRequest
            {
                DocumentTypeId = ContractDocumentTypeId,
                Name = "Quy trình 3 bước kiểm thử động",
                Description = "Kế toán -> Pháp chế -> Ban Giám đốc",
                ActivateImmediately = false,
                Steps =
                [
                    new WorkflowStepDefinitionInput
                    {
                        StepOrder = 1,
                        StepName = "Kiểm tra tài chính kế toán",
                        RequiredRole = RoleConstants.Accounting,
                        DefaultAssigneeUserId = AccountingUserId,
                        AllowReassign = true
                    },
                    new WorkflowStepDefinitionInput
                    {
                        StepOrder = 2,
                        StepName = "Rà soát pháp chế",
                        RequiredRole = RoleConstants.Legal,
                        DefaultAssigneeUserId = LegalUserId,
                        AllowReassign = true
                    },
                    new WorkflowStepDefinitionInput
                    {
                        StepOrder = 3,
                        StepName = "Phê duyệt Ban Giám đốc",
                        RequiredRole = RoleConstants.Management,
                        DefaultAssigneeUserId = ManagementUserId,
                        AllowReassign = true
                    }
                ]
            });
            Assert.Equal(HttpStatusCode.Created, createThreeStep.StatusCode);
            var createdDef = await createThreeStep.Content.ReadFromJsonAsync<WorkflowDefinitionResponse>(TestData.Json);
            Assert.NotNull(createdDef);
            newDefId = createdDef.Id;
            Assert.False(createdDef.IsActive);
            Assert.Equal(3, createdDef.Steps.Count);

            // Kích hoạt quy trình 3 bước qua PATCH /activate
            var activateResp = await adminClient.PatchAsync($"/api/workflow-definitions/{createdDef.Id}/activate", null);
            Assert.Equal(HttpStatusCode.OK, activateResp.StatusCode);
            var activatedDef = await activateResp.Content.ReadFromJsonAsync<WorkflowDefinitionResponse>(TestData.Json);
            Assert.True(activatedDef!.IsActive);

            // H1 vẫn giữ nguyên 2 bước của v1
            var h1Instances = await salesClient.GetFromJsonAsync<List<WorkflowInstanceResponse>>(
                $"/api/approvals/by-document?documentTypeCode=CONTRACT&documentId={contractH1.Id}",
                TestData.Json);
            Assert.Single(h1Instances!);
            Assert.Equal(2, h1Instances![0].Steps.Count);

            // H2 mới gửi sẽ tự động nhận 3 bước của quy trình mới
            var contractH2 = await CreateSubmittableContractAsync(salesClient, "Hợp đồng H2 chạy theo quy trình 3 bước");
            var submitH2 = await PostSubmitWithKeyAsync(salesClient, contractH2.Id, $"snap-h2-{Guid.NewGuid():N}");
            Assert.Equal(HttpStatusCode.Created, submitH2.StatusCode);
            var h2Result = await submitH2.Content.ReadFromJsonAsync<SubmitContractResponse>(TestData.Json);
            Assert.Equal(3, h2Result!.WorkflowInstance.Steps.Count);
            Assert.Equal(RoleConstants.Accounting, h2Result.WorkflowInstance.Steps[0].RequiredRole);
        }
        finally
        {
            await RestoreDefaultContractWorkflowAsync(adminClient, newDefId.HasValue ? [newDefId.Value] : []);
        }
    }

    [Fact]
    public async Task SubmitContract_EnforcesCtr02GuardsRbacAndSequentialIdempotency()
    {
        using var salesClient = fixture.CreateSalesClient();
        using var legalClient = await fixture.CreateAuthenticatedClientAsync("dung.pham", "Legal@123");

        // 1. Chưa có tệp đính kèm -> 422 CONTRACT_ATTACHMENT_REQUIRED (CTR-02)
        var noAttachmentContract = await TestData.CreateContractAsync(salesClient, "Hợp đồng thiếu tệp đính kèm");
        var noAttResp = await PostSubmitWithKeyAsync(salesClient, noAttachmentContract.Id, $"no-att-{Guid.NewGuid():N}");
        Assert.Equal(HttpStatusCode.UnprocessableEntity, noAttResp.StatusCode);
        var noAttProblem = await noAttResp.Content.ReadFromJsonAsync<ProblemDto>(TestData.Json);
        Assert.Equal("CONTRACT_ATTACHMENT_REQUIRED", noAttProblem!.ErrorCode);

        // 2. Non-Sales/Admin (Legal) bị chặn 403 khi gọi /submit và /clone
        var legalSubmit = await PostSubmitWithKeyAsync(legalClient, noAttachmentContract.Id, "legal-submit");
        Assert.Equal(HttpStatusCode.Forbidden, legalSubmit.StatusCode);
        var legalClone = await legalClient.PostAsync($"/api/contracts/{noAttachmentContract.Id}/clone", null);
        Assert.Equal(HttpStatusCode.Forbidden, legalClone.StatusCode);

        // 3. Clone hợp đồng Draft -> 422 CONTRACT_CLONE_FORBIDDEN
        var cloneDraftResp = await salesClient.PostAsync($"/api/contracts/{noAttachmentContract.Id}/clone", null);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, cloneDraftResp.StatusCode);
        var cloneDraftProblem = await cloneDraftResp.Content.ReadFromJsonAsync<ProblemDto>(TestData.Json);
        Assert.Equal("CONTRACT_CLONE_FORBIDDEN", cloneDraftProblem!.ErrorCode);

        // 4. Chọn assignee sai vai trò -> 422 INVALID_STEP_ASSIGNEE
        await UploadSamplePdfAsync(salesClient, noAttachmentContract.Id, "du-thao.pdf");
        var wrongOverrideResp = await PostSubmitWithKeyAsync(
            salesClient,
            noAttachmentContract.Id,
            $"wrong-override-{Guid.NewGuid():N}",
            new SubmitContractRequest
            {
                StepAssignees =
                [
                    new StepAssigneeOverrideInput { StepOrder = 2, AssigneeUserId = SalesUserId }
                ]
            });
        Assert.Equal(HttpStatusCode.UnprocessableEntity, wrongOverrideResp.StatusCode);
        var wrongOverrideProblem = await wrongOverrideResp.Content.ReadFromJsonAsync<ProblemDto>(TestData.Json);
        Assert.Equal("INVALID_STEP_ASSIGNEE", wrongOverrideProblem!.ErrorCode);

        // 5. Gửi duyệt hợp lệ với chỉ định BGD-002 (lan.nguyen) + kiểm tra Idempotent Replay (201 -> 200)
        var idemKey = $"seq-idem-{Guid.NewGuid():N}";
        var validBody = new SubmitContractRequest
        {
            Note = "Trình duyệt kèm chỉ định Ban Giám đốc BGD-002",
            StepAssignees =
            [
                new StepAssigneeOverrideInput { StepOrder = 2, AssigneeUserId = SecondManagementUserId }
            ]
        };

        var firstSubmit = await PostSubmitWithKeyAsync(salesClient, noAttachmentContract.Id, idemKey, validBody);
        Assert.Equal(HttpStatusCode.Created, firstSubmit.StatusCode);
        var firstPayload = await firstSubmit.Content.ReadFromJsonAsync<SubmitContractResponse>(TestData.Json);
        Assert.NotNull(firstPayload);
        Assert.False(firstPayload.IsIdempotentReplay);
        Assert.Equal(ContractStatusConstants.Submitted, firstPayload.ContractStatus);
        Assert.Equal(SecondManagementUserId, firstPayload.WorkflowInstance.Steps[1].AssigneeUserId);

        // Gửi lại đúng Idempotency-Key -> 200 OK replay, cùng WorkflowInstanceId
        var replaySubmit = await PostSubmitWithKeyAsync(salesClient, noAttachmentContract.Id, idemKey, validBody);
        Assert.Equal(HttpStatusCode.OK, replaySubmit.StatusCode);
        var replayPayload = await replaySubmit.Content.ReadFromJsonAsync<SubmitContractResponse>(TestData.Json);
        Assert.NotNull(replayPayload);
        Assert.True(replayPayload.IsIdempotentReplay);
        Assert.Equal(firstPayload.WorkflowInstance.Id, replayPayload.WorkflowInstance.Id);

        // Gửi lại với Idempotency-Key KHÁC khi đang InProgress -> 409 WORKFLOW_ALREADY_IN_PROGRESS
        var duplicateSubmit = await PostSubmitWithKeyAsync(salesClient, noAttachmentContract.Id, $"other-key-{Guid.NewGuid():N}");
        Assert.Equal(HttpStatusCode.Conflict, duplicateSubmit.StatusCode);
        var dupProblem = await duplicateSubmit.Content.ReadFromJsonAsync<ProblemDto>(TestData.Json);
        Assert.Equal("WORKFLOW_ALREADY_IN_PROGRESS", dupProblem!.ErrorCode);

        await using var db = fixture.CreateDbContext();
        var count = await db.WorkflowInstances.CountAsync(w => w.DocumentId == noAttachmentContract.Id);
        Assert.Equal(1, count);
    }

    [Fact]
    public async Task SubmitContract_ConcurrentRequestsWithSameAndDifferentKeys_CreateExactlyOneInstance()
    {
        using var salesClient = fixture.CreateSalesClient();

        // Kịch bản A (TC-PB09-12): 5 request bắn song song cùng 1 Idempotency-Key
        var contractSameKey = await CreateSubmittableContractAsync(salesClient, "Hợp đồng concurrency submit cùng key");
        var sharedKey = $"concurrent-same-{Guid.NewGuid():N}";
        var sameKeyTasks = Enumerable.Range(0, 5)
            .Select(_ => PostSubmitWithKeyAsync(salesClient, contractSameKey.Id, sharedKey))
            .ToArray();
        var sameKeyResponses = await Task.WhenAll(sameKeyTasks);

        Assert.DoesNotContain(sameKeyResponses, r => (int)r.StatusCode >= 500);
        var createdCountSameKey = sameKeyResponses.Count(r => r.StatusCode == HttpStatusCode.Created);
        var okReplayCountSameKey = sameKeyResponses.Count(r => r.StatusCode == HttpStatusCode.OK);
        Assert.Equal(1, createdCountSameKey);
        Assert.Equal(4, okReplayCountSameKey);

        var returnedInstanceIds = new HashSet<Guid>();
        foreach (var resp in sameKeyResponses)
        {
            var payload = await resp.Content.ReadFromJsonAsync<SubmitContractResponse>(TestData.Json);
            returnedInstanceIds.Add(payload!.WorkflowInstance.Id);
        }
        Assert.Single(returnedInstanceIds);

        // Kịch bản B (TC-PB09-13): 5 request bắn song song với 5 Idempotency-Key KHÁC nhau
        var contractDiffKeys = await CreateSubmittableContractAsync(salesClient, "Hợp đồng concurrency submit khác key");
        var diffKeyTasks = Enumerable.Range(0, 5)
            .Select(i => PostSubmitWithKeyAsync(salesClient, contractDiffKeys.Id, $"concurrent-diff-{i}-{Guid.NewGuid():N}"))
            .ToArray();
        var diffKeyResponses = await Task.WhenAll(diffKeyTasks);

        Assert.DoesNotContain(diffKeyResponses, r => (int)r.StatusCode >= 500);
        Assert.Equal(1, diffKeyResponses.Count(r => r.StatusCode == HttpStatusCode.Created));
        Assert.Equal(4, diffKeyResponses.Count(r =>
            r.StatusCode == HttpStatusCode.Conflict || r.StatusCode == HttpStatusCode.UnprocessableEntity));

        await using var db = fixture.CreateDbContext();
        Assert.Equal(1, await db.WorkflowInstances.CountAsync(w => w.DocumentId == contractSameKey.Id));
        Assert.Equal(1, await db.WorkflowInstances.CountAsync(w => w.DocumentId == contractDiffKeys.Id));
    }

    [Fact]
    public async Task Approvals_FullMultiRoundLifecycle_ContextualRbacApr01To05_AndAuditTrail()
    {
        using var salesClient = fixture.CreateSalesClient();
        using var legalClient = await fixture.CreateAuthenticatedClientAsync("dung.pham", "Legal@123");
        using var managerAClient = await fixture.CreateAuthenticatedClientAsync("huy.vo", "Director@123");
        using var managerBClient = await fixture.CreateAuthenticatedClientAsync("lan.nguyen", "Director@123");
        using var adminClient = await fixture.CreateAuthenticatedClientAsync("admin", "Admin@123");

        var contract = await CreateSubmittableContractAsync(salesClient, "Hợp đồng kiểm thử toàn trình phê duyệt Sprint 03");

        // Vòng 1: Sales gửi duyệt -> Pháp chế (dung.pham) nhận Bước 1, Manager A (huy.vo) nhận Bước 2
        var round1Resp = await PostSubmitWithKeyAsync(salesClient, contract.Id, $"round1-{Guid.NewGuid():N}");
        Assert.Equal(HttpStatusCode.Created, round1Resp.StatusCode);
        var round1 = (await round1Resp.Content.ReadFromJsonAsync<SubmitContractResponse>(TestData.Json))!;
        var r1InstanceId = round1.WorkflowInstance.Id;
        var r1Step1 = round1.WorkflowInstance.Steps[0];
        var r1Step2 = round1.WorkflowInstance.Steps[1];

        // APR-03: Yêu cầu chỉnh sửa thiếu lý do hoặc lý do < 5 ký tự -> 422 COMMENT_REQUIRED
        var shortRevResp = await legalClient.PostAsJsonAsync(
            $"/api/approvals/instances/{r1InstanceId}/steps/{r1Step1.Id}/request-revision",
            new ApprovalDecisionRequest { Comment = "Sửa" });
        Assert.Equal(HttpStatusCode.UnprocessableEntity, shortRevResp.StatusCode);
        var shortRevProblem = await shortRevResp.Content.ReadFromJsonAsync<ProblemDto>(TestData.Json);
        Assert.Equal("COMMENT_REQUIRED", shortRevProblem!.ErrorCode);

        // APR-04: Pháp chế gửi yêu cầu chỉnh sửa hợp lệ -> Contract -> RevisionRequested, Bước 2 -> Skipped
        var revResp = await legalClient.PostAsJsonAsync(
            $"/api/approvals/instances/{r1InstanceId}/steps/{r1Step1.Id}/request-revision",
            new ApprovalDecisionRequest { Comment = "Đề nghị bổ sung phụ lục bảng cước chi tiết." });
        Assert.Equal(HttpStatusCode.OK, revResp.StatusCode);
        var revResult = (await revResp.Content.ReadFromJsonAsync<ApprovalActionResultResponse>(TestData.Json))!;
        Assert.Equal(ContractStatusConstants.RevisionRequested, revResult.DocumentStatus);
        Assert.Equal(WorkflowStepStatuses.Skipped, revResult.WorkflowInstance.Steps[1].Status);

        // CTR-01: Sales chỉnh sửa hợp đồng đang RevisionRequested -> 200 OK
        var updateResp = await salesClient.PutAsJsonAsync($"/api/contracts/{contract.Id}", new UpdateContractRequest
        {
            ContractName = "Hợp đồng kiểm thử toàn trình (đã bổ sung phụ lục)",
            CustomerId = TestData.ActiveCustomerId,
            EffectiveFrom = new DateOnly(2026, 11, 1),
            EffectiveTo = new DateOnly(2027, 10, 31),
            ContractValue = 150_000_000m,
            Currency = "VND",
            PaymentTerms = "Thanh toán chuyển khoản trong vòng 30 ngày kể từ ngày xuất hóa đơn.",
            ServiceTerms = "Cung cấp dịch vụ vận tải container kèm phụ lục bảng cước chi tiết."
        });
        Assert.Equal(HttpStatusCode.OK, updateResp.StatusCode);

        // Vòng 2: Sales gửi duyệt lại -> tạo WorkflowInstance mới, vẫn giữ lịch sử vòng 1
        var round2Resp = await PostSubmitWithKeyAsync(salesClient, contract.Id, $"round2-{Guid.NewGuid():N}");
        Assert.Equal(HttpStatusCode.Created, round2Resp.StatusCode);
        var round2 = (await round2Resp.Content.ReadFromJsonAsync<SubmitContractResponse>(TestData.Json))!;
        var r2InstanceId = round2.WorkflowInstance.Id;
        var r2Step1 = round2.WorkflowInstance.Steps[0];
        var r2Step2 = round2.WorkflowInstance.Steps[1];

        var allInstances = await salesClient.GetFromJsonAsync<List<WorkflowInstanceResponse>>(
            $"/api/approvals/by-document?documentTypeCode=CONTRACT&documentId={contract.Id}",
            TestData.Json);
        Assert.Equal(2, allInstances!.Count);
        Assert.Equal(r2InstanceId, allInstances[0].Id);
        Assert.Equal(r1InstanceId, allInstances[1].Id);

        // APR-02: Manager A không thể nhảy cóc duyệt Bước 2 khi Bước 1 chưa xong -> 409 APPROVAL_STEP_NOT_ACTIONABLE
        var skipStepResp = await managerAClient.PostAsJsonAsync(
            $"/api/approvals/instances/{r2InstanceId}/steps/{r2Step2.Id}/approve",
            new ApprovalDecisionRequest { Comment = "Thử duyệt nhảy bước" });
        Assert.Equal(HttpStatusCode.Conflict, skipStepResp.StatusCode);
        Assert.Equal("APPROVAL_STEP_NOT_ACTIONABLE", (await skipStepResp.Content.ReadFromJsonAsync<ProblemDto>(TestData.Json))!.ErrorCode);

        // Pháp chế duyệt Bước 1 -> Contract -> UnderReview, Bước 2 -> InProgress
        var approveStep1Resp = await legalClient.PostAsJsonAsync(
            $"/api/approvals/instances/{r2InstanceId}/steps/{r2Step1.Id}/approve",
            new ApprovalDecisionRequest { Comment = "Điều khoản pháp lý đạt yêu cầu." });
        Assert.Equal(HttpStatusCode.OK, approveStep1Resp.StatusCode);
        var step1Result = (await approveStep1Resp.Content.ReadFromJsonAsync<ApprovalActionResultResponse>(TestData.Json))!;
        Assert.Equal(ContractStatusConstants.UnderReview, step1Result.DocumentStatus);
        Assert.Equal(2, step1Result.WorkflowInstance.CurrentStepOrder);
        Assert.Equal(WorkflowStepStatuses.InProgress, step1Result.WorkflowInstance.Steps[1].Status);

        // APR-02: Pháp chế không thể duyệt lại Bước 1 đã hoàn thành -> 409
        var reApproveResp = await legalClient.PostAsJsonAsync(
            $"/api/approvals/instances/{r2InstanceId}/steps/{r2Step1.Id}/approve",
            new ApprovalDecisionRequest());
        Assert.Equal(HttpStatusCode.Conflict, reApproveResp.StatusCode);

        // APR-01 (Cốt lõi ngữ cảnh):
        // Manager B (lan.nguyen, cùng role Management!) bị chặn 403 trên cả 3 endpoint approve/reject/request-revision!
        foreach (var action in new[] { "approve", "reject", "request-revision" })
        {
            var managerBAttempt = await managerBClient.PostAsJsonAsync(
                $"/api/approvals/instances/{r2InstanceId}/steps/{r2Step2.Id}/{action}",
                new ApprovalDecisionRequest { Comment = "Thử xử lý thay người được giao" });
            Assert.Equal(HttpStatusCode.Forbidden, managerBAttempt.StatusCode);
            var prob = await managerBAttempt.Content.ReadFromJsonAsync<ProblemDto>(TestData.Json);
            Assert.Equal("APPROVAL_NOT_ASSIGNEE", prob!.ErrorCode);
        }

        // Admin và Sales cũng bị chặn 403 APPROVAL_NOT_ASSIGNEE (không role override)
        var adminAttempt = await adminClient.PostAsJsonAsync(
            $"/api/approvals/instances/{r2InstanceId}/steps/{r2Step2.Id}/approve",
            new ApprovalDecisionRequest());
        Assert.Equal(HttpStatusCode.Forbidden, adminAttempt.StatusCode);
        Assert.Equal("APPROVAL_NOT_ASSIGNEE", (await adminAttempt.Content.ReadFromJsonAsync<ProblemDto>(TestData.Json))!.ErrorCode);

        var salesAttempt = await salesClient.PostAsJsonAsync(
            $"/api/approvals/instances/{r2InstanceId}/steps/{r2Step2.Id}/approve",
            new ApprovalDecisionRequest());
        Assert.Equal(HttpStatusCode.Forbidden, salesAttempt.StatusCode);

        // Hộp thư /api/approvals/pending chỉ hiện cho đúng huy.vo, không hiện cho lan.nguyen
        var managerAPending = await managerAClient.GetFromJsonAsync<PagedResult<PendingApprovalItemResponse>>(
            $"/api/approvals/pending?search={Uri.EscapeDataString(contract.ContractCode)}",
            TestData.Json);
        Assert.Contains(managerAPending!.Items, x => x.DocumentId == contract.Id && x.StepInstanceId == r2Step2.Id);

        var managerBPending = await managerBClient.GetFromJsonAsync<PagedResult<PendingApprovalItemResponse>>(
            $"/api/approvals/pending?search={Uri.EscapeDataString(contract.ContractCode)}",
            TestData.Json);
        Assert.DoesNotContain(managerBPending!.Items, x => x.DocumentId == contract.Id);

        // Optimistic Concurrency với expectedVersion lỗi thời -> 409 CONCURRENCY_CONFLICT
        var staleVersionResp = await managerAClient.PostAsJsonAsync(
            $"/api/approvals/instances/{r2InstanceId}/steps/{r2Step2.Id}/approve",
            new ApprovalDecisionRequest { Comment = "Version cũ", ExpectedVersion = 999 });
        Assert.Equal(HttpStatusCode.Conflict, staleVersionResp.StatusCode);
        Assert.Equal("CONCURRENCY_CONFLICT", (await staleVersionResp.Content.ReadFromJsonAsync<ProblemDto>(TestData.Json))!.ErrorCode);

        // Manager A (đúng assignee) phê duyệt bước cuối -> Contract -> Approved (APR-05)
        var finalApproveResp = await managerAClient.PostAsJsonAsync(
            $"/api/approvals/instances/{r2InstanceId}/steps/{r2Step2.Id}/approve",
            new ApprovalDecisionRequest
            {
                Comment = "Ban Giám đốc đồng ý phê duyệt ký kết.",
                ExpectedVersion = step1Result.WorkflowInstance.Version
            });
        Assert.Equal(HttpStatusCode.OK, finalApproveResp.StatusCode);
        var finalResult = (await finalApproveResp.Content.ReadFromJsonAsync<ApprovalActionResultResponse>(TestData.Json))!;
        Assert.Equal(ContractStatusConstants.Approved, finalResult.DocumentStatus);
        Assert.Equal(WorkflowInstanceStatuses.Approved, finalResult.WorkflowInstance.Status);
        Assert.NotNull(finalResult.WorkflowInstance.CompletedAt);

        // Kiểm tra Audit Logs ghi đầy đủ toàn bộ chuỗi chuyển trạng thái
        var logs = await adminClient.GetFromJsonAsync<PagedResult<AuditLogResponse>>(
            $"/api/audit-logs?entityType=Contract&entityId={contract.Id}&pageSize=50",
            TestData.Json);
        var actions = logs!.Items.Select(x => x.Action).ToHashSet();
        Assert.Contains(AuditActionConstants.Actions.Submit, actions);
        Assert.Contains(AuditActionConstants.Actions.RequestRevision, actions);
        Assert.Contains(AuditActionConstants.Actions.ApproveStep, actions);
        Assert.Contains(AuditActionConstants.Actions.Approve, actions);
    }

    [Fact]
    public async Task RejectContract_EnforcesCtr04ImmutabilityAndSupportsCloneToNewDraft()
    {
        using var salesClient = fixture.CreateSalesClient();
        using var legalClient = await fixture.CreateAuthenticatedClientAsync("dung.pham", "Legal@123");
        using var adminClient = await fixture.CreateAuthenticatedClientAsync("admin", "Admin@123");

        var contract = await CreateSubmittableContractAsync(salesClient, "Hợp đồng kiểm thử từ chối và nhân bản CTR-04");
        var submitResp = await PostSubmitWithKeyAsync(salesClient, contract.Id, $"rej-{Guid.NewGuid():N}");
        Assert.Equal(HttpStatusCode.Created, submitResp.StatusCode);
        var submitted = (await submitResp.Content.ReadFromJsonAsync<SubmitContractResponse>(TestData.Json))!;
        var step1 = submitted.WorkflowInstance.Steps[0];

        // Từ chối thiếu lý do -> 422 COMMENT_REQUIRED
        var emptyReject = await legalClient.PostAsJsonAsync(
            $"/api/approvals/instances/{submitted.WorkflowInstance.Id}/steps/{step1.Id}/reject",
            new ApprovalDecisionRequest { Comment = "   " });
        Assert.Equal(HttpStatusCode.UnprocessableEntity, emptyReject.StatusCode);
        Assert.Equal("COMMENT_REQUIRED", (await emptyReject.Content.ReadFromJsonAsync<ProblemDto>(TestData.Json))!.ErrorCode);

        // Từ chối hợp lệ -> Contract -> Rejected, Bước 2 -> Skipped
        var rejectResp = await legalClient.PostAsJsonAsync(
            $"/api/approvals/instances/{submitted.WorkflowInstance.Id}/steps/{step1.Id}/reject",
            new ApprovalDecisionRequest { Comment = "Điều khoản bồi thường vi phạm quy định nội bộ công ty." });
        Assert.Equal(HttpStatusCode.OK, rejectResp.StatusCode);
        var rejectResult = (await rejectResp.Content.ReadFromJsonAsync<ApprovalActionResultResponse>(TestData.Json))!;
        Assert.Equal(ContractStatusConstants.Rejected, rejectResult.DocumentStatus);
        Assert.Equal(WorkflowStepStatuses.Skipped, rejectResult.WorkflowInstance.Steps[1].Status);

        // CTR-04: Chặn submit trực tiếp hợp đồng đã bị Rejected -> 422 CONTRACT_REJECTED_IMMUTABLE
        var resubmitRejected = await PostSubmitWithKeyAsync(salesClient, contract.Id, $"rej-retry-{Guid.NewGuid():N}");
        Assert.Equal(HttpStatusCode.UnprocessableEntity, resubmitRejected.StatusCode);
        Assert.Equal("CONTRACT_REJECTED_IMMUTABLE", (await resubmitRejected.Content.ReadFromJsonAsync<ProblemDto>(TestData.Json))!.ErrorCode);

        // CTR-04: Nhân bản tạo bản nháp mới -> 201 Created với mã hợp đồng mới & AuditLog CLONE
        var cloneResp = await salesClient.PostAsync($"/api/contracts/{contract.Id}/clone", null);
        Assert.Equal(HttpStatusCode.Created, cloneResp.StatusCode);
        var cloned = (await cloneResp.Content.ReadFromJsonAsync<ContractDetailResponse>(TestData.Json))!;
        Assert.NotEqual(contract.Id, cloned.Id);
        Assert.NotEqual(contract.ContractCode, cloned.ContractCode);
        Assert.Equal(ContractStatusConstants.Draft, cloned.Status);
        Assert.Equal(contract.ContractName, cloned.ContractName);
        Assert.Empty(cloned.Attachments);

        var cloneLogs = await adminClient.GetFromJsonAsync<PagedResult<AuditLogResponse>>(
            $"/api/audit-logs?entityType=Contract&entityId={cloned.Id}&pageSize=10",
            TestData.Json);
        Assert.Contains(cloneLogs!.Items, l => l.Action == AuditActionConstants.Actions.Clone);
    }

    [Fact]
    public async Task SingleStepDynamicWorkflow_ApprovesDirectlyFromSubmittedToApproved()
    {
        using var adminClient = await fixture.CreateAuthenticatedClientAsync("admin", "Admin@123");
        using var salesClient = fixture.CreateSalesClient();
        using var managerClient = await fixture.CreateAuthenticatedClientAsync("huy.vo", "Director@123");

        Guid? singleStepDefId = null;
        try
        {
            var createDefResp = await adminClient.PostAsJsonAsync("/api/workflow-definitions", new CreateWorkflowDefinitionRequest
            {
                DocumentTypeId = ContractDocumentTypeId,
                Name = "Quy trình động 1 bước Ban Giám đốc",
                ActivateImmediately = true,
                Steps =
                [
                    new WorkflowStepDefinitionInput
                    {
                        StepOrder = 1,
                        StepName = "Phê duyệt nhanh Ban Giám đốc",
                        RequiredRole = RoleConstants.Management,
                        DefaultAssigneeUserId = ManagementUserId,
                        AllowReassign = true
                    }
                ]
            });
            Assert.Equal(HttpStatusCode.Created, createDefResp.StatusCode);
            var createdDef = (await createDefResp.Content.ReadFromJsonAsync<WorkflowDefinitionResponse>(TestData.Json))!;
            singleStepDefId = createdDef.Id;

            var contract = await CreateSubmittableContractAsync(salesClient, "Hợp đồng quy trình động 1 bước");
            var submitResp = await PostSubmitWithKeyAsync(salesClient, contract.Id, $"one-step-{Guid.NewGuid():N}");
            Assert.Equal(HttpStatusCode.Created, submitResp.StatusCode);
            var submitted = (await submitResp.Content.ReadFromJsonAsync<SubmitContractResponse>(TestData.Json))!;
            Assert.Single(submitted.WorkflowInstance.Steps);

            var approveResp = await managerClient.PostAsJsonAsync(
                $"/api/approvals/instances/{submitted.WorkflowInstance.Id}/steps/{submitted.WorkflowInstance.Steps[0].Id}/approve",
                new ApprovalDecisionRequest { Comment = "Duyệt nhanh 1 bước." });
            Assert.Equal(HttpStatusCode.OK, approveResp.StatusCode);
            var approved = (await approveResp.Content.ReadFromJsonAsync<ApprovalActionResultResponse>(TestData.Json))!;
            Assert.Equal(ContractStatusConstants.Approved, approved.DocumentStatus);
            Assert.Equal(WorkflowInstanceStatuses.Approved, approved.WorkflowInstance.Status);
        }
        finally
        {
            await RestoreDefaultContractWorkflowAsync(adminClient, singleStepDefId.HasValue ? [singleStepDefId.Value] : []);
        }
    }

    [Fact]
    public async Task Approvals_ConcurrentApproveAndApproveVsReject_PreventRaceConditions()
    {
        using var salesClient = fixture.CreateSalesClient();
        using var legalClient = await fixture.CreateAuthenticatedClientAsync("dung.pham", "Legal@123");
        using var managerClient = await fixture.CreateAuthenticatedClientAsync("huy.vo", "Director@123");
        using var adminClient = await fixture.CreateAuthenticatedClientAsync("admin", "Admin@123");

        // Kịch bản A (TC-PB10-16): 2 request Approve bắn đồng thời vào cùng Bước 1
        var contractA = await CreateSubmittableContractAsync(salesClient, "Hợp đồng race condition 2x Approve");
        var submitA = await PostSubmitWithKeyAsync(salesClient, contractA.Id, $"race-a-{Guid.NewGuid():N}");
        var submittedA = (await submitA.Content.ReadFromJsonAsync<SubmitContractResponse>(TestData.Json))!;
        var step1A = submittedA.WorkflowInstance.Steps[0];

        var approveTasks = new[]
        {
            legalClient.PostAsJsonAsync(
                $"/api/approvals/instances/{submittedA.WorkflowInstance.Id}/steps/{step1A.Id}/approve",
                new ApprovalDecisionRequest { Comment = "Approve song song 1" }),
            legalClient.PostAsJsonAsync(
                $"/api/approvals/instances/{submittedA.WorkflowInstance.Id}/steps/{step1A.Id}/approve",
                new ApprovalDecisionRequest { Comment = "Approve song song 2" })
        };
        var approveResults = await Task.WhenAll(approveTasks);

        Assert.DoesNotContain(approveResults, r => (int)r.StatusCode >= 500);
        Assert.Equal(1, approveResults.Count(r => r.StatusCode == HttpStatusCode.OK));
        Assert.Equal(1, approveResults.Count(r => r.StatusCode == HttpStatusCode.Conflict));

        var logsA = await adminClient.GetFromJsonAsync<PagedResult<AuditLogResponse>>(
            $"/api/audit-logs?entityType=Contract&entityId={contractA.Id}&action=APPROVE_STEP&pageSize=20",
            TestData.Json);
        Assert.Single(logsA!.Items);

        // Kịch bản B (TC-PB10-17): Approve và Reject bắn đồng thời vào Bước 2
        var step2A = submittedA.WorkflowInstance.Steps[1];
        var mixedTasks = new[]
        {
            managerClient.PostAsJsonAsync(
                $"/api/approvals/instances/{submittedA.WorkflowInstance.Id}/steps/{step2A.Id}/approve",
                new ApprovalDecisionRequest { Comment = "Duyệt song song với từ chối" }),
            managerClient.PostAsJsonAsync(
                $"/api/approvals/instances/{submittedA.WorkflowInstance.Id}/steps/{step2A.Id}/reject",
                new ApprovalDecisionRequest { Comment = "Từ chối song song với duyệt" })
        };
        var mixedResults = await Task.WhenAll(mixedTasks);

        Assert.DoesNotContain(mixedResults, r => (int)r.StatusCode >= 500);
        Assert.Equal(1, mixedResults.Count(r => r.StatusCode == HttpStatusCode.OK));
        Assert.Equal(1, mixedResults.Count(r => r.StatusCode == HttpStatusCode.Conflict));

        // Đảm bảo trạng thái Contract và WorkflowInstance nhất quán 100%
        var finalContract = await salesClient.GetFromJsonAsync<ContractDetailResponse>(
            $"/api/contracts/{contractA.Id}",
            TestData.Json);
        var finalInstance = await salesClient.GetFromJsonAsync<WorkflowInstanceResponse>(
            $"/api/approvals/instances/{submittedA.WorkflowInstance.Id}",
            TestData.Json);

        Assert.NotNull(finalContract);
        Assert.NotNull(finalInstance);
        Assert.Contains(finalContract.Status, new[] { ContractStatusConstants.Approved, ContractStatusConstants.Rejected });
        Assert.Equal(finalContract.Status, finalInstance.Status);
    }
}
