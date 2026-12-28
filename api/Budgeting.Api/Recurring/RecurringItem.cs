using Budgeting.Api.Common;
using Budgeting.Api.Transactions;

namespace Budgeting.Api.Recurring;

/// <summary>Pay, a bill or a transfer that repeats.</summary>
internal sealed class RecurringItem : IOwned, IMoneyMovement
{
    public Guid Id { get; init; } = Guid.NewGuid();

    public string UserId { get; set; } = "";

    public string Name { get; set; } = "";

    public decimal Amount { get; set; }

    public EntryKind Kind { get; set; }

    public string Category { get; set; } = "";

    public Cadence Cadence { get; set; }

    /// <summary>Every other date is counted from this one.</summary>
    public DateOnly StartDate { get; set; }

    public DateOnly? EndDate { get; set; }

    /// <summary>Twice a month only: the other day of the month. 31 means the last day of any month.</summary>
    public int? SecondDay { get; set; }

    public Guid? AccountId { get; set; }

    public Guid? ToAccountId { get; set; }

    /// <summary>Dates up to and including this one have been dealt with and are never recorded again.</summary>
    public DateOnly RecordedThrough { get; set; }

    /// <summary>The next date that has not been recorded yet, or null when the item has ended.</summary>
    public DateOnly? UpcomingDate() => this.NextDate(RecordedThrough.AddDays(1));

    public Transaction EntryFor(DateOnly date, DateTime createdAtUtc) => new()
    {
        Date = date,
        Description = Name,
        Amount = Amount,
        Kind = Kind,
        Category = Category,
        AccountId = AccountId,
        ToAccountId = ToAccountId,
        Source = EntrySource.Recurring,
        CreatedAtUtc = createdAtUtc,
        RecurringItemId = Id,
        ScheduledFor = date,
    };
}
