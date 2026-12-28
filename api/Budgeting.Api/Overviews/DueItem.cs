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

    public static DueItem Of(RecurringItem item, DateOnly date)
    {
        ArgumentNullException.ThrowIfNull(item);
        return new DueItem
        {
            Date = date,
            Name = item.Name,
            Amount = item.Amount,
            Kind = item.Kind,
            Category = item.Category,
        };
    }
}
