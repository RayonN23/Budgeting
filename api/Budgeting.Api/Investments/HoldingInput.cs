using Budgeting.Api.Accounts;
using Budgeting.Api.Common;
using Budgeting.Api.Ledgers;
using Microsoft.EntityFrameworkCore;

namespace Budgeting.Api.Investments;

internal sealed record HoldingInput
{
    public required Guid AccountId { get; init; }

    public required string Symbol { get; init; }

    public string? Name { get; init; }

    public required decimal Quantity { get; init; }

    public required decimal BookCost { get; init; }

    public required decimal Price { get; init; }

    public async Task<FieldErrors> CheckAsync(Ledger ledger)
    {
        ArgumentNullException.ThrowIfNull(ledger);
        bool isInvestmentAccount = await ledger.Mine<Account>()
            .AnyAsync(account => account.Id == AccountId && account.Kind == AccountKind.Investment);
        return new FieldErrors()
            .Require(isInvestmentAccount, nameof(AccountId), "Choose an investment account")
            .RequireText(Symbol, nameof(Symbol), TextLimits.Symbol)
            .RequireAtMost(Name, nameof(Name), TextLimits.Name)
            .Require(Quantity > 0, nameof(Quantity), "Enter how many you own")
            .RequireBelievable(Quantity, nameof(Quantity))
            .RequireZeroOrMore(BookCost, nameof(BookCost))
            .RequireZeroOrMore(Price, nameof(Price));
    }

    public void ApplyTo(Holding holding, DateOnly today)
    {
        ArgumentNullException.ThrowIfNull(holding);
        // Fixing a typo in the name must not make an old price look fresh.
        bool isNewPrice = holding.Price != Price || holding.PricedOn == default;
        holding.PricedOn = isNewPrice ? today : holding.PricedOn;
        holding.AccountId = AccountId;
        holding.Symbol = Symbol.Trim().ToUpperInvariant();
        holding.Name = Name?.Trim() ?? "";
        holding.Quantity = Quantity;
        holding.BookCost = Money.Round(BookCost);
        holding.Price = Price;
    }
}
