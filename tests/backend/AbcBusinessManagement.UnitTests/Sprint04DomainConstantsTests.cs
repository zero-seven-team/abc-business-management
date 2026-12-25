using AbcBusinessManagement.Domain.Constants;

namespace AbcBusinessManagement.UnitTests;

public sealed class Sprint04DomainConstantsTests
{
    [Fact]
    public void OutboxEventStatuses_AndEventTypes_CoverAllRequiredValues()
    {
        Assert.Equal(4, OutboxEventStatuses.All.Count);
        Assert.Contains(OutboxEventStatuses.Pending, OutboxEventStatuses.All);
        Assert.Contains(OutboxEventStatuses.Processing, OutboxEventStatuses.All);
        Assert.Contains(OutboxEventStatuses.Processed, OutboxEventStatuses.All);
        Assert.Contains(OutboxEventStatuses.Failed, OutboxEventStatuses.All);

        Assert.Equal(7, OutboxEventTypes.All.Count);
        Assert.Contains("workflow.submitted", OutboxEventTypes.All);
        Assert.Contains("workflow.step_approved", OutboxEventTypes.All);
        Assert.Contains("workflow.approved", OutboxEventTypes.All);
        Assert.Contains("workflow.rejected", OutboxEventTypes.All);
        Assert.Contains("workflow.revision_requested", OutboxEventTypes.All);
        Assert.Contains("contract.activated", OutboxEventTypes.All);
        Assert.Contains("contract.expired", OutboxEventTypes.All);

        Assert.Equal("WorkflowInstance", OutboxAggregateTypes.WorkflowInstance);
        Assert.Equal("Contract", OutboxAggregateTypes.Contract);
    }

    [Fact]
    public void NotificationSeverities_AndSprint04AuditConstants_AreConsistent()
    {
        Assert.Equal(4, NotificationSeverities.All.Count);
        Assert.Contains(NotificationSeverities.Info, NotificationSeverities.All);
        Assert.Contains(NotificationSeverities.Success, NotificationSeverities.All);
        Assert.Contains(NotificationSeverities.Warning, NotificationSeverities.All);
        Assert.Contains(NotificationSeverities.Danger, NotificationSeverities.All);

        Assert.Equal("OutboxEvent", AuditActionConstants.EntityTypes.OutboxEvent);
        Assert.Equal("Notification", AuditActionConstants.EntityTypes.Notification);
        Assert.Equal("DELETE", AuditActionConstants.Actions.Delete);
        Assert.Equal("AUTO_ACTIVATE", AuditActionConstants.Actions.AutoActivate);
        Assert.Equal("AUTO_EXPIRE", AuditActionConstants.Actions.AutoExpire);
        Assert.Equal("RETRY_OUTBOX", AuditActionConstants.Actions.RetryOutbox);

        Assert.Equal("SYSTEM | Tác vụ tự động", AuditActionConstants.SystemActors.BackgroundJobName);
        Assert.Equal("System", AuditActionConstants.SystemActors.BackgroundJobRole);
    }
}
