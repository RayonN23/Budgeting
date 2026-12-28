namespace Budgeting.Api.Investments;

internal sealed record HoldingView
{
    public required Guid Id { get; init; }

    public required Guid AccountId { get; init; }

    public required string Symbol { get; init; }

    public required string Name { get; init; }

    public required decimal Quantity { get; init; }

    public required decimal BookCost { get; init; }

    public required decimal Price { get; init; }

    public required DateOnly PricedOn { get; init; }

    public required decimal Value { get; init; }

    /// <summary>Value less book cost, so a loss is below zero.</summary>
    public required decimal Gain { get; init; }

    public static HoldingView Of(Holding holding)
    {
        ArgumentNullException.ThrowIfNull(holding);
        return new HoldingView
        {
            Id = holding.Id,
            AccountId = holding.AccountId,
            Symbol = holding.Symbol,
            Name = holding.Name,
            Quantity = holding.Quantity,
            BookCost = holding.BookCost,
            Price = holding.Price,
            PricedOn = holding.PricedOn,
            Value = holding.Value,
            Gain = holding.Value - holding.BookCost,
        };
    }
}
