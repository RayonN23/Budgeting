using Budgeting.Api.Common;

namespace Budgeting.Api.Recurring;

internal static class Schedule
{
    private const int DaysPerWeek = 7;
    private const int MonthsPerQuarter = 3;
    private const int MonthsPerYear = 12;
    private const int LastDayOfAnyMonth = 31;

    /// <summary>The dates the item falls on, with <paramref name="from"/> and <paramref name="to"/> included.</summary>
    public static IEnumerable<DateOnly> DatesBetween(this RecurringItem item, DateOnly from, DateOnly to)
    {
        ArgumentNullException.ThrowIfNull(item);
        return AllDates(item).SkipWhile(date => date < from).TakeWhile(date => date <= to);
    }

    /// <summary>The first date on or after <paramref name="from"/>, or null when the item has ended by then.</summary>
    public static DateOnly? NextDate(this RecurringItem item, DateOnly from)
    {
        ArgumentNullException.ThrowIfNull(item);
        return AllDates(item).SkipWhile(date => date < from).Cast<DateOnly?>().FirstOrDefault();
    }

    public static decimal AmountPerMonth(this RecurringItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        return item.Amount * TimesPerYear(item.Cadence) / MonthsPerYear;
    }

    private static int TimesPerYear(Cadence cadence) => cadence switch
    {
        Cadence.Weekly => 52,
        Cadence.Biweekly => 26,
        Cadence.TwiceAMonth => 24,
        Cadence.Monthly => 12,
        Cadence.Quarterly => 4,
        _ => 1,
    };

    private static IEnumerable<DateOnly> AllDates(RecurringItem item) =>
        DatesWithoutEnd(item).TakeWhile(date => item.EndDate is null || date <= item.EndDate);

    private static IEnumerable<DateOnly> DatesWithoutEnd(RecurringItem item) => item.Cadence switch
    {
        Cadence.Weekly => EveryDays(item.StartDate, DaysPerWeek),
        Cadence.Biweekly => EveryDays(item.StartDate, 2 * DaysPerWeek),
        Cadence.TwiceAMonth => TwiceAMonth(item.StartDate, item.SecondDay ?? LastDayOfAnyMonth),
        Cadence.Monthly => EveryMonths(item.StartDate, 1),
        Cadence.Quarterly => EveryMonths(item.StartDate, MonthsPerQuarter),
        _ => EveryMonths(item.StartDate, MonthsPerYear),
    };

    private static IEnumerable<DateOnly> EveryDays(DateOnly start, int days) =>
        CountFromZero().Select(count => start.AddDays(count * days));

    // Counting from the start each time brings a bill due on the 31st back to the 31st after a short month.
    private static IEnumerable<DateOnly> EveryMonths(DateOnly start, int months) =>
        CountFromZero().Select(count => start.AddMonths(count * months));

    private static IEnumerable<DateOnly> TwiceAMonth(DateOnly start, int secondDay) =>
        EveryMonths(start.FirstOfMonth(), 1)
            .SelectMany(month => BothDays(month, start.Day, secondDay))
            .Where(date => date >= start);

    // An item is recorded at most once a day, so two days that both fall on the last day of a short month
    // count as one.
    private static IEnumerable<DateOnly> BothDays(DateOnly month, int firstDay, int secondDay) =>
        new[] { DayIn(month, firstDay), DayIn(month, secondDay) }.Distinct().Order();

    private static DateOnly DayIn(DateOnly month, int day) =>
        new(month.Year, month.Month, Math.Min(day, DateTime.DaysInMonth(month.Year, month.Month)));

    private static IEnumerable<int> CountFromZero() => Enumerable.InfiniteSequence(0, 1);
}
