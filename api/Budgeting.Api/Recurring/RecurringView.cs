using Budgeting.Api.Common;
using Budgeting.Api.Transactions;

namespace Budgeting.Api.Recurring;

internal sealed record RecurringView
{
    public required Guid Id { get; init; }

    public required string Name { get; init; }

    public required decimal Amount { get; init; }

    public required EntryKind Kind { get; init; }

    public required string Category { get; init; }

    public required Cadence Cadence { get; init; }

    /// <summary>Null when the item has ended.</summary>
    public required DateOnly? NextDate { get; init; }

    public required DateOnly? EndDate { get; init; }

    public required int? SecondDay { get; init; }

    public required Guid? AccountId { get; init; }

    public required Guid? ToAccountId { get; init; }

    /// <summary>What the item comes to in an average month. Zero when it has ended.</summary>
    public required decimal PerMonth { get; init; }

    public static RecurringView Of(RecurringItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        DateOnly? next = item.UpcomingDate();
        return new RecurringView
        {
            Id = item.Id,
            Name = item.Name,
            Amount = item.Amount,
            Kind = item.Kind,
            Category = item.Category,
            Cadence = item.Cadence,
            NextDate = next,
            EndDate = item.EndDate,
            SecondDay = item.SecondDay,
            AccountId = item.AccountId,
            ToAccountId = item.ToAccountId,
            PerMonth = next is null ? 0 : Money.Round(item.AmountPerMonth()),
        };
    }
}
