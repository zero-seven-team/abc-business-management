namespace AbcBusinessManagement.Application.DTOs.Workflows;

public sealed class DocumentLifecycleRunResult
{
    public DateOnly EvaluatedDate { get; init; }
    public bool LockAcquired { get; init; }
    public int ActivatedContractCount => ActivatedContractCodes.Count;
    public int ExpiredContractCount => ExpiredContractCodes.Count;
    public int ActivatedPriceListCount => ActivatedPriceListCodes.Count;
    public int SupersededPriceListCount => SupersededPriceListCodes.Count;
    public int ExpiredPriceListCount => ExpiredPriceListCodes.Count;
    public IReadOnlyList<string> ActivatedContractCodes { get; init; } = [];
    public IReadOnlyList<string> ExpiredContractCodes { get; init; } = [];
    public IReadOnlyList<string> ActivatedPriceListCodes { get; init; } = [];
    public IReadOnlyList<string> SupersededPriceListCodes { get; init; } = [];
    public IReadOnlyList<string> ExpiredPriceListCodes { get; init; } = [];
    public int ExpiringContractAlertCount { get; init; }
    public int ExpiringPriceListAlertCount { get; init; }
    public DateTime ExecutedAtUtc { get; init; }
}
