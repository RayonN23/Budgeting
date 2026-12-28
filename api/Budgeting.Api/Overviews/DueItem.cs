using Budgeting.Api.Recurring;
using Budgeting.Api.Transactions;

namespace Budgeting.Api.Overviews;

internal sealed record DueItem
{
    public required DateOnly Date { get; init; }

    public required string Name { get; init; }

    public required decimal Amount { get; init; }

    public required EntryKind Kind { get; init; }

    public required string Category { get; init; }

    /// <summary>
    /// What it does to everyday money: above zero when it adds. Paying a card is zero, because the purchases
    /// were counted when they were made.
    /// </summary>
    public required decimal Effect { get; init; }

    public static DueItem Of(RecurringItem item, DateOnly date, decimal effect)
    {
        ArgumentNullException.ThrowIfNull(item);
        return new DueItem
        {
            Date = date,
            Name = item.Name,
            Amount = item.Amount,
            Kind = item.Kind,
            Category = item.Category,
            Effect = effect,
        };
    }
}
