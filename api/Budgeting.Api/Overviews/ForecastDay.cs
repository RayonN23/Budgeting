namespace Budgeting.Api.Overviews;

/// <summary>Everyday money at the end of one day, with the scheduled items that changed it.</summary>
internal sealed record ForecastDay(DateOnly Date, decimal Balance, IReadOnlyList<DueItem> Items);
