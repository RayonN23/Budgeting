using Budgeting.Api.Categories;
using Budgeting.Api.Common;
using Budgeting.Api.Ledgers;

namespace Budgeting.Api.Transactions;

internal sealed record TransactionInput : IMoneyMovement
{
    private static readonly DateOnly EarliestDate = new(2000, 1, 1);

    public required DateOnly Date { get; init; }

    public required string Description { get; init; }

    public required decimal Amount { get; init; }

    public required EntryKind Kind { get; init; }

    /// <summary>Not needed for a transfer, which has no category to choose.</summary>
    public string? Category { get; init; }

    public Guid? AccountId { get; init; }

    public Guid? ToAccountId { get; init; }

    public async Task<FieldErrors> CheckAsync(Ledger ledger, DateOnly today) =>
        (await MovementCheck.CheckAsync(this, Category, ledger))
            .RequireText(Description, nameof(Description), TextLimits.Description)
            .Require(Date <= today, nameof(Date), "Use today or earlier. Future items go under Pay and bills")
            .Require(Date >= EarliestDate, nameof(Date), "Use a date from 2000 or later");

    public void ApplyTo(Transaction entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        bool isTransfer = Kind == EntryKind.Transfer;
        entry.Date = Date;
        entry.Description = Description.Trim();
        entry.Amount = Money.Round(Amount);
        entry.Kind = Kind;
        entry.Category = isTransfer ? CategoryNames.Transfer : Category ?? "";
        entry.AccountId = AccountId;
        entry.ToAccountId = isTransfer ? ToAccountId : null;
    }
}
