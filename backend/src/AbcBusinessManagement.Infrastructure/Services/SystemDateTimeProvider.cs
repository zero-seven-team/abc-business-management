using AbcBusinessManagement.Application.Interfaces;

namespace AbcBusinessManagement.Infrastructure.Services;

public sealed class SystemDateTimeProvider : IDateTimeProvider
{
    private static readonly TimeZoneInfo VietnamTimeZone = ResolveVietnamTimeZone();

    public DateTime UtcNow => DateTime.UtcNow;

    public DateOnly TodayVietnam => DateOnly.FromDateTime(ToVietnamTime(UtcNow));

    public DateTime ToVietnamTime(DateTime utcDateTime)
    {
        var utc = utcDateTime.Kind == DateTimeKind.Utc
            ? utcDateTime
            : DateTime.SpecifyKind(utcDateTime, DateTimeKind.Utc);
        return TimeZoneInfo.ConvertTimeFromUtc(utc, VietnamTimeZone);
    }

    public DateTime StartOfVietnamDayUtc(DateOnly vietnamDate)
    {
        var localStart = vietnamDate.ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified);
        return TimeZoneInfo.ConvertTimeToUtc(localStart, VietnamTimeZone);
    }

    public DateTime EndOfVietnamDayUtc(DateOnly vietnamDate)
    {
        var nextDayStartUtc = StartOfVietnamDayUtc(vietnamDate.AddDays(1));
        return nextDayStartUtc.AddTicks(-1);
    }

    private static TimeZoneInfo ResolveVietnamTimeZone()
    {
        foreach (var id in new[] { "Asia/Ho_Chi_Minh", "SE Asia Standard Time" })
        {
            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById(id);
            }
            catch (TimeZoneNotFoundException)
            {
            }
            catch (InvalidTimeZoneException)
            {
            }
        }

        return TimeZoneInfo.CreateCustomTimeZone(
            "Asia/Ho_Chi_Minh",
            TimeSpan.FromHours(7),
            "Indochina Time",
            "Indochina Time");
    }
}
