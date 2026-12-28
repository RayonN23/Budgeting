using Budgeting.Api.Ledgers;

namespace Budgeting.Api.Accounts;

internal sealed record AccountView
{
    public required Guid Id { get; init; }

    public required string Name { get; init; }

    public required string Institution { get; init; }

    public required AccountKind Kind { get; init; }

    public required RegisteredPlan Plan { get; init; }

    public required bool ForRetirement { get; init; }

    /// <summary>Cash and holdings together. For a credit card, the amount owed.</summary>
    public required decimal Balance { get; init; }

    /// <summary>The part of the balance the user types in.</summary>
    public required decimal Cash { get; init; }

    public required DateOnly ConfirmedOn { get; init; }

    public static AccountView Of(Account account, Book book)
    {
        ArgumentNullException.ThrowIfNull(account);
        ArgumentNullException.ThrowIfNull(book);
        return new AccountView
        {
            Id = account.Id,
            Name = account.Name,
            Institution = account.Institution,
            Kind = account.Kind,
            Plan = account.Plan,
            ForRetirement = account.ForRetirement,
            Balance = book.BalanceOf(account),
            Cash = book.CashIn(account),
            ConfirmedOn = account.ConfirmedOn,
        };
    }
}
