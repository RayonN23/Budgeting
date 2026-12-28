namespace Budgeting.Api.Overviews;

internal sealed record NetWorth(decimal Assets, decimal Debts)
{
    public decimal Total => Assets - Debts;
}
