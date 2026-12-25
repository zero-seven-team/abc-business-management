using AbcBusinessManagement.Domain.Constants;
using AbcBusinessManagement.Domain.Entities;

namespace AbcBusinessManagement.Infrastructure.Persistence;

internal static class WorkflowSeedData
{
    private static readonly DateTime SeedDate = new(2026, 12, 15, 0, 0, 0, DateTimeKind.Utc);

    public static readonly Guid ContractDocTypeId = Guid.Parse("33333333-3333-3333-3333-333333333301");
    public static readonly Guid AddendumDocTypeId = Guid.Parse("33333333-3333-3333-3333-333333333302");
    public static readonly Guid PriceListDocTypeId = Guid.Parse("33333333-3333-3333-3333-333333333303");
    public static readonly Guid PaymentStatementDocTypeId = Guid.Parse("33333333-3333-3333-3333-333333333304");

    public static readonly Guid DefaultContractWorkflowId = Guid.Parse("44444444-4444-4444-4444-444444444401");
    public static readonly Guid DefaultPriceListWorkflowId = Guid.Parse("44444444-4444-4444-4444-444444444402");
    public static readonly Guid DefaultPaymentStatementWorkflowId = Guid.Parse("44444444-4444-4444-4444-444444444403");
    public static readonly Guid DefaultAddendumWorkflowId = Guid.Parse("44444444-4444-4444-4444-444444444404");

    public static readonly Guid DefaultContractStep1Id = Guid.Parse("55555555-5555-5555-5555-555555555501");
    public static readonly Guid DefaultContractStep2Id = Guid.Parse("55555555-5555-5555-5555-555555555502");
    public static readonly Guid DefaultPriceListStep1Id = Guid.Parse("55555555-5555-5555-5555-555555555503");
    public static readonly Guid DefaultPriceListStep2Id = Guid.Parse("55555555-5555-5555-5555-555555555504");
    public static readonly Guid DefaultPaymentStatementStep1Id = Guid.Parse("55555555-5555-5555-5555-555555555505");
    public static readonly Guid DefaultPaymentStatementStep2Id = Guid.Parse("55555555-5555-5555-5555-555555555506");
    public static readonly Guid DefaultAddendumStep1Id = Guid.Parse("55555555-5555-5555-5555-555555555507");
    public static readonly Guid DefaultAddendumStep2Id = Guid.Parse("55555555-5555-5555-5555-555555555508");

    private static readonly Guid OperationsUserId = Guid.Parse("22222222-2222-2222-2222-222222222203");
    private static readonly Guid AccountingUserId = Guid.Parse("22222222-2222-2222-2222-222222222204");
    private static readonly Guid LegalUserId = Guid.Parse("22222222-2222-2222-2222-222222222205");
    private static readonly Guid DirectorUserId = Guid.Parse("22222222-2222-2222-2222-222222222206");

    public static readonly DocumentType[] DocumentTypes =
    [
        new()
        {
            Id = ContractDocTypeId,
            Code = DocumentTypeCodes.Contract,
            Name = "Hợp đồng dịch vụ",
            CodePrefix = "HD",
            RequiresApproval = true,
            RequiresESign = true,
            IsActive = true,
            Description = "Hợp đồng cung cấp dịch vụ vận tải, kho bãi, bốc xếp và khai thác cảng.",
            CreatedAt = SeedDate
        },
        new()
        {
            Id = AddendumDocTypeId,
            Code = DocumentTypeCodes.Addendum,
            Name = "Phụ lục hợp đồng",
            CodePrefix = "PL",
            RequiresApproval = true,
            RequiresESign = true,
            IsActive = true,
            Description = "Phụ lục điều chỉnh đơn giá, gia hạn hoặc bổ sung điều khoản của hợp đồng đang hiệu lực.",
            CreatedAt = SeedDate
        },
        new()
        {
            Id = PriceListDocTypeId,
            Code = DocumentTypeCodes.PriceList,
            Name = "Bảng giá dịch vụ",
            CodePrefix = "BG",
            RequiresApproval = true,
            RequiresESign = false,
            IsActive = true,
            Description = "Bảng giá cước dịch vụ áp dụng theo khách hàng, hợp đồng và thời gian hiệu lực.",
            CreatedAt = SeedDate
        },
        new()
        {
            Id = PaymentStatementDocTypeId,
            Code = DocumentTypeCodes.PaymentStatement,
            Name = "Bảng thanh toán",
            CodePrefix = "BTT",
            RequiresApproval = true,
            RequiresESign = true,
            IsActive = true,
            Description = "Bảng tính phí và đối chiếu thanh toán theo kỳ dựa trên hợp đồng, bảng giá và sản lượng thực tế.",
            CreatedAt = SeedDate
        }
    ];

    public static readonly WorkflowDefinition[] WorkflowDefinitions =
    [
        new()
        {
            Id = DefaultContractWorkflowId,
            DocumentTypeId = ContractDocTypeId,
            Name = "Quy trình phê duyệt hợp đồng tiêu chuẩn",
            Version = 1,
            IsActive = true,
            Description = "Quy trình 2 bước mặc định: Phòng Pháp chế rà soát điều khoản, sau đó Ban Giám đốc phê duyệt.",
            CreatedBy = "QT-001 | Quản trị hệ thống",
            CreatedAt = SeedDate
        },
        new()
        {
            Id = DefaultPriceListWorkflowId,
            DocumentTypeId = PriceListDocTypeId,
            Name = "Quy trình phê duyệt bảng giá dịch vụ tiêu chuẩn",
            Version = 1,
            IsActive = true,
            Description = "Quy trình 2 bước mặc định: Phòng Kế toán kiểm tra đơn giá, sau đó Ban Giám đốc phê duyệt.",
            CreatedBy = "QT-001 | Quản trị hệ thống",
            CreatedAt = SeedDate
        },
        new()
        {
            Id = DefaultPaymentStatementWorkflowId,
            DocumentTypeId = PaymentStatementDocTypeId,
            Name = "Quy trình phê duyệt bảng thanh toán tiêu chuẩn",
            Version = 1,
            IsActive = true,
            Description = "Quy trình 2 bước mặc định: Phòng Khai thác đối chiếu sản lượng, sau đó Ban Giám đốc phê duyệt.",
            CreatedBy = "QT-001 | Quản trị hệ thống",
            CreatedAt = SeedDate
        },
        new()
        {
            Id = DefaultAddendumWorkflowId,
            DocumentTypeId = AddendumDocTypeId,
            Name = "Quy trình phê duyệt phụ lục hợp đồng tiêu chuẩn",
            Version = 1,
            IsActive = true,
            Description = "Quy trình 2 bước mặc định: Phòng Pháp chế rà soát điều khoản phụ lục, sau đó Ban Giám đốc phê duyệt.",
            CreatedBy = "QT-001 | Quản trị hệ thống",
            CreatedAt = SeedDate
        }
    ];

    public static readonly WorkflowStepDefinition[] WorkflowStepDefinitions =
    [
        new()
        {
            Id = DefaultContractStep1Id,
            WorkflowDefinitionId = DefaultContractWorkflowId,
            StepOrder = 1,
            StepName = "Rà soát pháp chế",
            RequiredRole = RoleConstants.Legal,
            DefaultAssigneeUserId = LegalUserId,
            AllowReassign = true,
            CreatedAt = SeedDate
        },
        new()
        {
            Id = DefaultContractStep2Id,
            WorkflowDefinitionId = DefaultContractWorkflowId,
            StepOrder = 2,
            StepName = "Phê duyệt Ban Giám đốc",
            RequiredRole = RoleConstants.Management,
            DefaultAssigneeUserId = DirectorUserId,
            AllowReassign = true,
            CreatedAt = SeedDate
        },
        new()
        {
            Id = DefaultPriceListStep1Id,
            WorkflowDefinitionId = DefaultPriceListWorkflowId,
            StepOrder = 1,
            StepName = "Kiểm tra đơn giá Kế toán",
            RequiredRole = RoleConstants.Accounting,
            DefaultAssigneeUserId = AccountingUserId,
            AllowReassign = true,
            CreatedAt = SeedDate
        },
        new()
        {
            Id = DefaultPriceListStep2Id,
            WorkflowDefinitionId = DefaultPriceListWorkflowId,
            StepOrder = 2,
            StepName = "Phê duyệt Ban Giám đốc",
            RequiredRole = RoleConstants.Management,
            DefaultAssigneeUserId = DirectorUserId,
            AllowReassign = true,
            CreatedAt = SeedDate
        },
        new()
        {
            Id = DefaultPaymentStatementStep1Id,
            WorkflowDefinitionId = DefaultPaymentStatementWorkflowId,
            StepOrder = 1,
            StepName = "Đối chiếu sản lượng Khai thác",
            RequiredRole = RoleConstants.Operations,
            DefaultAssigneeUserId = OperationsUserId,
            AllowReassign = true,
            CreatedAt = SeedDate
        },
        new()
        {
            Id = DefaultPaymentStatementStep2Id,
            WorkflowDefinitionId = DefaultPaymentStatementWorkflowId,
            StepOrder = 2,
            StepName = "Phê duyệt Ban Giám đốc",
            RequiredRole = RoleConstants.Management,
            DefaultAssigneeUserId = DirectorUserId,
            AllowReassign = true,
            CreatedAt = SeedDate
        },
        new()
        {
            Id = DefaultAddendumStep1Id,
            WorkflowDefinitionId = DefaultAddendumWorkflowId,
            StepOrder = 1,
            StepName = "Rà soát pháp chế",
            RequiredRole = RoleConstants.Legal,
            DefaultAssigneeUserId = LegalUserId,
            AllowReassign = true,
            CreatedAt = SeedDate
        },
        new()
        {
            Id = DefaultAddendumStep2Id,
            WorkflowDefinitionId = DefaultAddendumWorkflowId,
            StepOrder = 2,
            StepName = "Phê duyệt Ban Giám đốc",
            RequiredRole = RoleConstants.Management,
            DefaultAssigneeUserId = DirectorUserId,
            AllowReassign = true,
            CreatedAt = SeedDate
        }
    ];
}
