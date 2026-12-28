namespace Budgeting.Api.Transactions;

internal sealed record TransactionView
{
    public required Guid Id { get; init; }

    public required DateOnly Date { get; init; }

    public required string Description { get; init; }

    public required decimal Amount { get; init; }

    public required EntryKind Kind { get; init; }

    public required string Category { get; init; }

    public required Guid? AccountId { get; init; }

    public required Guid? ToAccountId { get; init; }

    public required EntrySource Source { get; init; }

    public static TransactionView Of(Transaction entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        return new TransactionView
        {
            Id = entry.Id,
            Date = entry.Date,
            Description = entry.Description,
            Amount = entry.Amount,
            Kind = entry.Kind,
            Category = entry.Category,
            AccountId = entry.AccountId,
            ToAccountId = entry.ToAccountId,
            Source = entry.Source,
        };
    }
}
