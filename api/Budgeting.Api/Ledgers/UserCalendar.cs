namespace Budgeting.Api.Ledgers;

/// <summary>
/// The date where the user is. At 8 p.m. in Toronto the server's UTC date is already tomorrow. The time is
/// read once for each request, so everything in one answer agrees on what today is.
/// </summary>
internal sealed class UserCalendar
{
    private const string TimeZoneHeader = "X-Time-Zone";
    private const string DefaultTimeZone = "America/Toronto";

    public UserCalendar(IHttpContextAccessor http, TimeProvider clock)
    {
        ArgumentNullException.ThrowIfNull(http);
        ArgumentNullException.ThrowIfNull(clock);
        DateTimeOffset now = clock.GetUtcNow();
        TimeZoneInfo zone = ZoneNamed(http.HttpContext?.Request.Headers[TimeZoneHeader]);
        UtcNow = now.UtcDateTime;
        Today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now, zone).DateTime);
    }

    public DateTime UtcNow { get; }

    public DateOnly Today { get; }

    private static TimeZoneInfo ZoneNamed(string? id)
    {
        if (!string.IsNullOrEmpty(id) && TimeZoneInfo.TryFindSystemTimeZoneById(id, out TimeZoneInfo? zone))
        {
            return zone;
        }
        return TimeZoneInfo.FindSystemTimeZoneById(DefaultTimeZone);
    }
}
