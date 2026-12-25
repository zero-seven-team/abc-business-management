using AbcBusinessManagement.Domain.Constants;
using AbcBusinessManagement.Infrastructure.Services;

namespace AbcBusinessManagement.Infrastructure.Tests;

public sealed class Sprint05LifecycleHelperTests
{
    private static readonly int[] DefaultThresholdsAsc = [7, 15, 30];

    [Theory]
    [InlineData(-10, null, null)]
    [InlineData(-1, null, null)]
    [InlineData(0, 7, NotificationSeverities.Danger)]
    [InlineData(1, 7, NotificationSeverities.Danger)]
    [InlineData(6, 7, NotificationSeverities.Danger)]
    [InlineData(7, 7, NotificationSeverities.Danger)]
    [InlineData(8, 15, NotificationSeverities.Warning)]
    [InlineData(9, 15, NotificationSeverities.Warning)]
    [InlineData(14, 15, NotificationSeverities.Warning)]
    [InlineData(15, 15, NotificationSeverities.Warning)]
    [InlineData(16, 30, NotificationSeverities.Info)]
    [InlineData(20, 30, NotificationSeverities.Info)]
    [InlineData(30, 30, NotificationSeverities.Info)]
    [InlineData(31, null, null)]
    [InlineData(45, null, null)]
    public void ResolveExpiryBucket_DefaultThresholds_MapsAllBoundariesAccurately(
        int daysRemaining,
        int? expectedThreshold,
        string? expectedSeverity)
    {
        var bucket = DocumentLifecycleService.ResolveExpiryBucket(daysRemaining, DefaultThresholdsAsc);

        if (!expectedThreshold.HasValue)
        {
            Assert.Null(bucket);
            return;
        }

        Assert.NotNull(bucket);
        Assert.Equal(expectedThreshold.Value, bucket.Value.ThresholdDays);
        Assert.Equal(expectedSeverity, bucket.Value.Severity);
    }

    [Theory]
    [InlineData(0, 3, NotificationSeverities.Danger)]
    [InlineData(3, 3, NotificationSeverities.Danger)]
    [InlineData(4, 10, NotificationSeverities.Warning)]
    [InlineData(10, 10, NotificationSeverities.Warning)]
    [InlineData(11, 21, NotificationSeverities.Info)]
    [InlineData(22, null, null)]
    public void ResolveExpiryBucket_CustomThresholds_RespectsConfiguredIntervals(
        int daysRemaining,
        int? expectedThreshold,
        string? expectedSeverity)
    {
        int[] customThresholds = [3, 10, 21];
        var bucket = DocumentLifecycleService.ResolveExpiryBucket(daysRemaining, customThresholds);

        if (!expectedThreshold.HasValue)
        {
            Assert.Null(bucket);
            return;
        }

        Assert.NotNull(bucket);
        Assert.Equal(expectedThreshold.Value, bucket.Value.ThresholdDays);
        Assert.Equal(expectedSeverity, bucket.Value.Severity);
    }

    [Fact]
    public void ResolveExpiryBucket_EmptyThresholds_ReturnsNull()
    {
        Assert.Null(DocumentLifecycleService.ResolveExpiryBucket(5, []));
    }

    [Theory]
    [InlineData("contract", "2026-12-31", 30, "CONTRACT", "20261231", "30d")]
    [InlineData("CONTRACT", "2026-12-31", 15, "CONTRACT", "20261231", "15d")]
    [InlineData("CONTRACT", "2027-06-30", 7, "CONTRACT", "20270630", "7d")]
    [InlineData("price_list", "2026-11-15", 30, "PRICE_LIST", "20261115", "30d")]
    [InlineData("PRICE_LIST", "2026-11-15", 15, "PRICE_LIST", "20261115", "15d")]
    [InlineData("PRICE_LIST", "2026-11-15", 7, "PRICE_LIST", "20261115", "7d")]
    public void BuildExpiryAlertIdempotencyKey_NormalizesAndEmbedsExpiryDateAndThreshold(
        string docType,
        string expiryDateStr,
        int thresholdDays,
        string expectedType,
        string expectedDateToken,
        string expectedThresholdToken)
    {
        var docId = Guid.Parse("11111111-2222-3333-4444-555555555555");
        var expiryDate = DateOnly.Parse(expiryDateStr);

        var key = DocumentLifecycleService.BuildExpiryAlertIdempotencyKey(
            docType,
            docId,
            expiryDate,
            thresholdDays);

        Assert.Equal($"exp-alert:{expectedType}:{docId:N}:{expectedDateToken}:{expectedThresholdToken}", key);
    }

    [Fact]
    public void BuildExpiryAlertIdempotencyKey_DifferentExpiryDatesProduceDistinctKeysForRenewals()
    {
        var docId = Guid.NewGuid();
        var originalKey = DocumentLifecycleService.BuildExpiryAlertIdempotencyKey(
            DocumentTypeCodes.Contract,
            docId,
            new DateOnly(2026, 12, 31),
            15);
        var extendedKey = DocumentLifecycleService.BuildExpiryAlertIdempotencyKey(
            DocumentTypeCodes.Contract,
            docId,
            new DateOnly(2027, 6, 30),
            15);

        Assert.NotEqual(originalKey, extendedKey);
    }

    [Fact]
    public void OutboxEventHandlers_CoverAllTwelveSupportedEventsWithZeroOverlap()
    {
        var coreHandler = new NotificationOutboxEventHandler(null!, null!);
        var volumeHandler = new ActualVolumeNotificationOutboxEventHandler(null!, null!);
        var lifecycleHandler = new DocumentLifecycleNotificationOutboxEventHandler(null!, null!);

        var allHandled = coreHandler.SupportedEventTypes
            .Concat(volumeHandler.SupportedEventTypes)
            .Concat(lifecycleHandler.SupportedEventTypes)
            .ToList();

        Assert.Equal(allHandled.Count, allHandled.Distinct(StringComparer.OrdinalIgnoreCase).Count());
        Assert.Equal(OutboxEventTypes.AllSupported.Count, allHandled.Count);
        foreach (var expected in OutboxEventTypes.AllSupported)
        {
            Assert.Contains(expected, allHandled, StringComparer.OrdinalIgnoreCase);
        }
    }
}
