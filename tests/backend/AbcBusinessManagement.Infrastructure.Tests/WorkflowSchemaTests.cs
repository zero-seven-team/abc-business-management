using AbcBusinessManagement.Domain.Constants;
using AbcBusinessManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace AbcBusinessManagement.Infrastructure.Tests;

public sealed class WorkflowSchemaTests(PostgresFixture database) : IClassFixture<PostgresFixture>
{
    private static readonly Guid ContractDocumentTypeId = Guid.Parse("33333333-3333-3333-3333-333333333301");
    private static readonly Guid DefaultContractWorkflowId = Guid.Parse("44444444-4444-4444-4444-444444444401");
    private static readonly Guid SalesUserId = Guid.Parse("22222222-2222-2222-2222-222222222202");
    private static readonly Guid LegalUserId = Guid.Parse("22222222-2222-2222-2222-222222222205");
    private static readonly Guid ManagementUserId = Guid.Parse("22222222-2222-2222-2222-222222222206");
    [Fact]
    public async Task MigrationSeedsFourDocumentTypesDefaultTwoStepWorkflowAndSecondDirector()
    {
        await using var context = database.CreateContext();

        var docTypes = await context.DocumentTypes.AsNoTracking().OrderBy(x => x.Code).ToListAsync();
        Assert.Equal(4, docTypes.Count);
        Assert.Contains(docTypes, x => x.Code == DocumentTypeCodes.Contract && x.CodePrefix == "HD");
        Assert.Contains(docTypes, x => x.Code == DocumentTypeCodes.Addendum && x.CodePrefix == "PL");
        Assert.Contains(docTypes, x => x.Code == DocumentTypeCodes.PriceList && x.CodePrefix == "BG");
        Assert.Contains(docTypes, x => x.Code == DocumentTypeCodes.PaymentStatement && x.CodePrefix == "BTT");

        var users = await context.Users.AsNoTracking().ToListAsync();
        Assert.True(users.Count >= 7);
        Assert.Contains(users, u =>
            u.EmployeeCode == "BGD-002" &&
            u.Username == "lan.nguyen" &&
            u.Role == RoleConstants.Management &&
            u.Status == User.ActiveStatus);

        var activeContractWorkflow = await context.WorkflowDefinitions
            .AsNoTracking()
            .Include(x => x.Steps)
            .SingleAsync(x => x.DocumentTypeId == ContractDocumentTypeId && x.IsActive);

        Assert.Equal(1, activeContractWorkflow.Version);
        var orderedSteps = activeContractWorkflow.Steps.OrderBy(s => s.StepOrder).ToList();
        Assert.Equal(2, orderedSteps.Count);
        Assert.Equal(RoleConstants.Legal, orderedSteps[0].RequiredRole);
        Assert.Equal(LegalUserId, orderedSteps[0].DefaultAssigneeUserId);
        Assert.Equal(RoleConstants.Management, orderedSteps[1].RequiredRole);
        Assert.Equal(ManagementUserId, orderedSteps[1].DefaultAssigneeUserId);
    }

    [Fact]
    public async Task PartialUniqueIndex_BlocksTwoActiveWorkflowDefinitionsForSameDocumentType()
    {
        await using var context = database.CreateContext();

        context.WorkflowDefinitions.Add(new WorkflowDefinition
        {
            Id = Guid.NewGuid(),
            DocumentTypeId = ContractDocumentTypeId,
            Name = "Quy trình xung đột kích hoạt",
            Version = 99,
            IsActive = true,
            CreatedBy = "QT-HT-001 | Quản trị viên"
        });

        var exception = await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());
        var pg = Assert.IsType<PostgresException>(exception.InnerException);
        Assert.Equal(PostgresErrorCodes.UniqueViolation, pg.SqlState);
        Assert.Equal("ux_workflow_definitions_active_doc_type", pg.ConstraintName);
    }

    [Fact]
    public async Task PartialUniqueIndexes_BlockDuplicateInProgressAndDuplicateIdempotencyKey()
    {
        var docId = Guid.NewGuid();
        var firstInstanceId = Guid.NewGuid();

        await using (var setup = database.CreateContext())
        {
            setup.WorkflowInstances.Add(new WorkflowInstance
            {
                Id = firstInstanceId,
                DocumentTypeCode = DocumentTypeCodes.Contract,
                DocumentId = docId,
                DocumentCode = "HD-2026-991",
                DocumentTitle = "Hợp đồng kiểm tra ràng buộc duy nhất",
                WorkflowDefinitionId = DefaultContractWorkflowId,
                WorkflowDefinitionVersion = 1,
                Status = WorkflowInstanceStatuses.InProgress,
                CurrentStepOrder = 1,
                SubmittedByUserId = SalesUserId,
                SubmittedByName = "NV-KD-001 | Nguyễn Văn An",
                SubmittedAt = DateTime.UtcNow,
                IdempotencyKey = "idem-schema-unique-01",
                Version = 1
            });
            await setup.SaveChangesAsync();
        }

        try
        {
            // 1. Trùng active InProgress trên cùng document (khác idempotency key)
            await using (var dupActive = database.CreateContext())
            {
                dupActive.WorkflowInstances.Add(new WorkflowInstance
                {
                    Id = Guid.NewGuid(),
                    DocumentTypeCode = DocumentTypeCodes.Contract,
                    DocumentId = docId,
                    DocumentCode = "HD-2026-991",
                    DocumentTitle = "Hợp đồng kiểm tra ràng buộc duy nhất",
                    WorkflowDefinitionId = DefaultContractWorkflowId,
                    WorkflowDefinitionVersion = 1,
                    Status = WorkflowInstanceStatuses.InProgress,
                    CurrentStepOrder = 1,
                    SubmittedByUserId = SalesUserId,
                    SubmittedByName = "NV-KD-001 | Nguyễn Văn An",
                    SubmittedAt = DateTime.UtcNow,
                    IdempotencyKey = "idem-schema-unique-02",
                    Version = 1
                });

                var ex1 = await Assert.ThrowsAsync<DbUpdateException>(() => dupActive.SaveChangesAsync());
                var pg1 = Assert.IsType<PostgresException>(ex1.InnerException);
                Assert.Equal(PostgresErrorCodes.UniqueViolation, pg1.SqlState);
                Assert.Equal("ux_workflow_instances_active_document", pg1.ConstraintName);
            }

            // 2. Trùng IdempotencyKey trên cùng document (dù bản thứ 2 là Completed)
            await using (var dupKey = database.CreateContext())
            {
                dupKey.WorkflowInstances.Add(new WorkflowInstance
                {
                    Id = Guid.NewGuid(),
                    DocumentTypeCode = DocumentTypeCodes.Contract,
                    DocumentId = docId,
                    DocumentCode = "HD-2026-991",
                    DocumentTitle = "Hợp đồng kiểm tra ràng buộc duy nhất",
                    WorkflowDefinitionId = DefaultContractWorkflowId,
                    WorkflowDefinitionVersion = 1,
                    Status = WorkflowInstanceStatuses.Cancelled,
                    CurrentStepOrder = 1,
                    SubmittedByUserId = SalesUserId,
                    SubmittedByName = "NV-KD-001 | Nguyễn Văn An",
                    SubmittedAt = DateTime.UtcNow,
                    IdempotencyKey = "idem-schema-unique-01",
                    Version = 1
                });

                var ex2 = await Assert.ThrowsAsync<DbUpdateException>(() => dupKey.SaveChangesAsync());
                var pg2 = Assert.IsType<PostgresException>(ex2.InnerException);
                Assert.Equal(PostgresErrorCodes.UniqueViolation, pg2.SqlState);
                Assert.Equal("ux_workflow_instances_idempotency", pg2.ConstraintName);
            }
        }
        finally
        {
            await using var cleanup = database.CreateContext();
            await cleanup.WorkflowInstances
                .Where(x => x.Id == firstInstanceId)
                .ExecuteDeleteAsync();
        }
    }
}
