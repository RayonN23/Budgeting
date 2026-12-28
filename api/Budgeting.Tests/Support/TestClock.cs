namespace Budgeting.Tests.Support;

/// <summary>
/// A clock the test sets. It moves on a second each time it is read, because the app goes by which of two
/// things on the same day happened first.
/// </summary>
internal sealed class TestClock : TimeProvider
{
    private static readonly TimeSpan Step = TimeSpan.FromSeconds(1);

    private readonly Lock _lock = new();

    // Late morning on Tuesday, March 10 in Toronto.
    private DateTimeOffset _now = new(2026, 3, 10, 15, 0, 0, TimeSpan.Zero);

    public override DateTimeOffset GetUtcNow()
    {
        lock (_lock)
        {
            _now += Step;
            return _now;
        }
    }

    public void MoveTo(int year, int month, int day, int utcHour = 15)
    {
        lock (_lock)
        {
            _now = new DateTimeOffset(year, month, day, utcHour, 0, 0, TimeSpan.Zero);
        }
    }
}
