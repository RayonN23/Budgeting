namespace Budgeting.Api.Common;

internal static class DateOnlyExtensions
{
    public static DateOnly FirstOfMonth(this DateOnly date) => new(date.Year, date.Month, 1);
}
