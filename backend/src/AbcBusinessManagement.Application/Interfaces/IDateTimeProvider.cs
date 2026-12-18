namespace AbcBusinessManagement.Application.Interfaces;

public interface IDateTimeProvider
{
    DateTime UtcNow { get; }
    DateOnly TodayVietnam { get; }
    DateTime ToVietnamTime(DateTime utcDateTime);
    DateTime StartOfVietnamDayUtc(DateOnly vietnamDate);
    DateTime EndOfVietnamDayUtc(DateOnly vietnamDate);
}
