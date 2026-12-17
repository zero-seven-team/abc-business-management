using AbcBusinessManagement.Domain.Constants;

namespace AbcBusinessManagement.UnitTests;

public sealed class WorkflowDomainConstantsTests
{
    [Fact]
    public void DocumentTypeCodes_MatchSprint03Contract()
    {
        Assert.Equal("CONTRACT", DocumentTypeCodes.Contract);
        Assert.Equal("ADDENDUM", DocumentTypeCodes.Addendum);
        Assert.Equal("PRICE_LIST", DocumentTypeCodes.PriceList);
        Assert.Equal("PAYMENT_STATEMENT", DocumentTypeCodes.PaymentStatement);
    }

    [Fact]
    public void WorkflowStatuses_ContainAllRequiredLifecycleStates()
    {
        Assert.Equal(5, WorkflowInstanceStatuses.All.Count);
        Assert.Contains(WorkflowInstanceStatuses.InProgress, WorkflowInstanceStatuses.All);
        Assert.Contains(WorkflowInstanceStatuses.Approved, WorkflowInstanceStatuses.All);
        Assert.Contains(WorkflowInstanceStatuses.Rejected, WorkflowInstanceStatuses.All);
        Assert.Contains(WorkflowInstanceStatuses.RevisionRequested, WorkflowInstanceStatuses.All);
        Assert.Contains(WorkflowInstanceStatuses.Cancelled, WorkflowInstanceStatuses.All);

        Assert.Equal(6, WorkflowStepStatuses.All.Count);
        Assert.Contains(WorkflowStepStatuses.Pending, WorkflowStepStatuses.All);
        Assert.Contains(WorkflowStepStatuses.InProgress, WorkflowStepStatuses.All);
        Assert.Contains(WorkflowStepStatuses.Approved, WorkflowStepStatuses.All);
        Assert.Contains(WorkflowStepStatuses.Rejected, WorkflowStepStatuses.All);
        Assert.Contains(WorkflowStepStatuses.RevisionRequested, WorkflowStepStatuses.All);
        Assert.Contains(WorkflowStepStatuses.Skipped, WorkflowStepStatuses.All);
    }

    [Fact]
    public void AuditActionConstants_IncludeSprint03WorkflowAndApprovalActions()
    {
        Assert.Equal("DocumentType", AuditActionConstants.EntityTypes.DocumentType);
        Assert.Equal("WorkflowDefinition", AuditActionConstants.EntityTypes.WorkflowDefinition);
        Assert.Equal("WorkflowInstance", AuditActionConstants.EntityTypes.WorkflowInstance);

        Assert.Equal("ACTIVATE", AuditActionConstants.Actions.Activate);
        Assert.Equal("SUBMIT", AuditActionConstants.Actions.Submit);
        Assert.Equal("CLONE", AuditActionConstants.Actions.Clone);
        Assert.Equal("APPROVE_STEP", AuditActionConstants.Actions.ApproveStep);
        Assert.Equal("APPROVE", AuditActionConstants.Actions.Approve);
        Assert.Equal("REJECT", AuditActionConstants.Actions.Reject);
        Assert.Equal("REQUEST_REVISION", AuditActionConstants.Actions.RequestRevision);
    }

    [Theory]
    [InlineData("Draft", true)]
    [InlineData("RevisionRequested", true)]
    [InlineData("Submitted", false)]
    [InlineData("UnderReview", false)]
    [InlineData("Approved", false)]
    [InlineData("Rejected", false)]
    [InlineData("Active", false)]
    [InlineData("Cancelled", false)]
    [InlineData("Expired", false)]
    public void ContractStatusConstants_IsEditable_EnforcesCtr01AndCtr04(string status, bool expected)
    {
        Assert.Equal(expected, ContractStatusConstants.IsEditable(status));
    }
}
