using Budgeting.Api.Common;
using Budgeting.Api.Ledgers;
using Budgeting.Api.Transactions;

namespace Budgeting.Api.Accounts;

internal sealed class Account : IOwned
{
    public Guid Id { get; init; } = Guid.NewGuid();

    public string UserId { get; set; } = "";

    public string Name { get; set; } = "";

    public string Institution { get; set; } = "";

    public AccountKind Kind { get; set; }

    public RegisteredPlan Plan { get; set; }

    public bool ForRetirement { get; set; }

    /// <summary>
    /// The balance the user last typed in. For a credit card it is the amount owed. Later transactions are
    /// added to it, so the current balance is always worked out and can never drift from the entries.
    /// </summary>
    public decimal ConfirmedBalance { get; set; }

    public DateOnly ConfirmedOn { get; set; }

    public DateTime ConfirmedAtUtc { get; set; }

    public void Confirm(decimal balance, UserCalendar calendar)
    {
        ArgumentNullException.ThrowIfNull(calendar);
        ConfirmedBalance = balance;
        ConfirmedOn = calendar.Today;
        ConfirmedAtUtc = calendar.UtcNow;
    }

    /// <summary>
    /// False for anything the confirmed balance already includes: entries dated earlier, and entries from
    /// the same day that were recorded before the user typed the balance in.
    /// </summary>
    public bool CountsSinceConfirmed(Transaction entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        return entry.Date > ConfirmedOn || (entry.Date == ConfirmedOn && entry.CreatedAtUtc > ConfirmedAtUtc);
    }
}
