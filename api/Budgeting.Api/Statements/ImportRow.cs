using Budgeting.Api.Categories;
using Budgeting.Api.Common;
using Budgeting.Api.Transactions;

namespace Budgeting.Api.Statements;

/// <summary>A previewed line the user chose to save. The amount is above zero for money in.</summary>
internal sealed record ImportRow
{
    public required DateOnly Date { get; init; }

    public required string Description { get; init; }

    public required decimal Amount { get; init; }

    public required string Category { get; init; }

    public required string Key { get; init; }

    private EntryKind Kind
    {
        get
        {
            if (Category == CategoryNames.Transfer)
            {
                return EntryKind.Transfer;
            }
            return Amount > 0 ? EntryKind.Income : EntryKind.Expense;
        }
    }

    public bool IsUsable(DateOnly today) =>
        Money.Round(Amount) != 0
        && Money.IsBelievable(Amount)
        && Date <= today
        && Key.Length == ImportKey.Length
        && Description.Length is > 0 and <= TextLimits.Description
        && CategoryNames.Fits(Category, Kind);

    public Transaction EntryFor(Guid accountId, DateTime createdAtUtc)
    {
        // The file shows one side of a transfer. The other account is unknown, so it stays empty.
        bool isTransferIn = Kind == EntryKind.Transfer && Amount > 0;
        return new Transaction
        {
            Date = Date,
            Description = Description,
            Amount = Math.Abs(Money.Round(Amount)),
            Kind = Kind,
            Category = Category,
            AccountId = isTransferIn ? null : accountId,
            ToAccountId = isTransferIn ? accountId : null,
            Source = EntrySource.Import,
            CreatedAtUtc = createdAtUtc,
            ImportKey = Key,
        };
    }
}
