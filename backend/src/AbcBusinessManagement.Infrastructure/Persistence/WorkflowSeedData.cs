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
    public static readonly Guid DefaultContractStep1Id = Guid.Parse("55555555-5555-5555-5555-555555555501");
    public static readonly Guid DefaultContractStep2Id = Guid.Parse("55555555-5555-5555-5555-555555555502");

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
        }
    ];
}
