using System.Globalization;
using Budgeting.Api.Recurring;

namespace Budgeting.Tests.Recurring;

public sealed class ScheduleTests
{
    [Fact]
    public void ABillOnThe31stReturnsToThe31stAfterAShortMonth() =>
        AssertDates(Item(Cadence.Monthly, "2026-01-31"), "2026-01-01", "2026-05-01",
            "2026-01-31", "2026-02-28", "2026-03-31", "2026-04-30");

    [Fact]
    public void BiweeklyPayKeepsItsRhythmIntoANewYear() =>
        AssertDates(Item(Cadence.Biweekly, "2026-12-18"), "2026-12-19", "2027-01-31",
            "2027-01-01", "2027-01-15", "2027-01-29");

    [Fact]
    public void WeeklyRepeatsEverySevenDays() =>
        AssertDates(Item(Cadence.Weekly, "2026-03-10"), "2026-03-10", "2026-03-24",
            "2026-03-10", "2026-03-17", "2026-03-24");

    [Fact]
    public void QuarterlyRepeatsEveryThreeMonths() =>
        AssertDates(Item(Cadence.Quarterly, "2026-11-30"), "2026-11-30", "2027-06-01",
            "2026-11-30", "2027-02-28", "2027-05-30");

    [Fact]
    public void YearlyFromALeapDayReturnsToTheLeapDay() =>
        AssertDates(Item(Cadence.Yearly, "2028-02-29"), "2028-01-01", "2032-12-31",
            "2028-02-29", "2029-02-28", "2030-02-28", "2031-02-28", "2032-02-29");

    [Fact]
    public void TwiceAMonthOnThe31stMeansTheLastDay() =>
        AssertDates(Item(Cadence.TwiceAMonth, "2026-02-15", secondDay: 31), "2026-02-01", "2026-03-31",
            "2026-02-15", "2026-02-28", "2026-03-15", "2026-03-31");

    [Fact]
    public void TwiceAMonthLeavesOutTheDayBeforeTheStart() =>
        AssertDates(Item(Cadence.TwiceAMonth, "2026-03-31", secondDay: 15), "2026-03-01", "2026-04-30",
            "2026-03-31", "2026-04-15", "2026-04-30");

    [Fact]
    public void TwoDaysThatMeetAtTheEndOfAShortMonthCountOnce() =>
        AssertDates(Item(Cadence.TwiceAMonth, "2026-01-30", secondDay: 31), "2026-01-01", "2026-03-31",
            "2026-01-30", "2026-01-31", "2026-02-28", "2026-03-30", "2026-03-31");

    [Fact]
    public void TheEndDateIsStillIncluded()
    {
        RecurringItem item = Item(Cadence.Monthly, "2026-01-15");
        item.EndDate = Day("2026-03-15");

        AssertDates(item, "2026-01-01", "2026-12-31", "2026-01-15", "2026-02-15", "2026-03-15");
        Assert.Equal(Day("2026-03-15"), item.NextDate(Day("2026-03-15")));
        Assert.Null(item.NextDate(Day("2026-03-16")));
    }

    [Theory]
    [InlineData(nameof(Cadence.Weekly), 520)]
    [InlineData(nameof(Cadence.Biweekly), 260)]
    [InlineData(nameof(Cadence.TwiceAMonth), 240)]
    [InlineData(nameof(Cadence.Monthly), 120)]
    [InlineData(nameof(Cadence.Quarterly), 40)]
    [InlineData(nameof(Cadence.Yearly), 10)]
    public void AmountPerMonthSpreadsAYearOverTwelveMonths(string cadence, int expected)
    {
        RecurringItem item = Item(Enum.Parse<Cadence>(cadence), "2026-01-01");
        item.Amount = 120;

        Assert.Equal(expected, item.AmountPerMonth());
    }

    private static RecurringItem Item(Cadence cadence, string start, int? secondDay = null) =>
        new() { Cadence = cadence, StartDate = Day(start), SecondDay = secondDay };

    private static void AssertDates(RecurringItem item, string from, string to, params string[] expected) =>
        Assert.Equal(expected.Select(Day), item.DatesBetween(Day(from), Day(to)));

    private static DateOnly Day(string text) => DateOnly.ParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture);
}
