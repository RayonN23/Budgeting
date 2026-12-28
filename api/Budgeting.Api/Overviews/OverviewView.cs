namespace Budgeting.Api.Overviews;

internal sealed record OverviewView
{
    public required DateOnly Today { get; init; }

    public required bool HasAccount { get; init; }

    public required bool HasPay { get; init; }

    public required bool HasBill { get; init; }

    public required UntilPay UntilPay { get; init; }

    public required IReadOnlyList<ForecastDay> Forecast { get; init; }

    public required MonthTotals ThisMonth { get; init; }

    /// <summary>Last month up to the same day, so that a half month isn't compared with a whole one.</summary>
    public required MonthTotals LastMonthToDate { get; init; }

    public required IReadOnlyList<CategorySpending> Categories { get; init; }

    public required NetWorth NetWorth { get; init; }
}
