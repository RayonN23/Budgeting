using Budgeting.Api.Common;

namespace Budgeting.Api.Transactions;

internal sealed class Transaction : IOwned, IMoneyMovement
{
    public Guid Id { get; init; } = Guid.NewGuid();

    public string UserId { get; set; } = "";

    public DateOnly Date { get; set; }

    public string Description { get; set; } = "";

    public decimal Amount { get; set; }

    public EntryKind Kind { get; set; }

    public string Category { get; set; } = "";

    public Guid? AccountId { get; set; }

    public Guid? ToAccountId { get; set; }

    public EntrySource Source { get; init; }

    public DateTime CreatedAtUtc { get; init; }

    public Guid? RecurringItemId { get; init; }

    /// <summary>
    /// The scheduled date this was recorded for. It stays the same when the user corrects the date, so the
    /// schedule never records that day twice.
    /// </summary>
    public DateOnly? ScheduledFor { get; init; }

    /// <summary>Identifies a line of an imported statement, so the same file can be imported twice safely.</summary>
    public string? ImportKey { get; init; }
}
