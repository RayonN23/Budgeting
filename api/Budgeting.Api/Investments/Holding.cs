using Budgeting.Api.Common;

namespace Budgeting.Api.Investments;

/// <summary>Shares or units of one investment in one account. All money is in Canadian dollars.</summary>
internal sealed class Holding : IOwned
{
    public Guid Id { get; init; } = Guid.NewGuid();

    public string UserId { get; set; } = "";

    public Guid AccountId { get; set; }

    public string Symbol { get; set; } = "";

    public string Name { get; set; } = "";

    public decimal Quantity { get; set; }

    /// <summary>What the whole position cost, not the price of one share.</summary>
    public decimal BookCost { get; set; }

    public decimal Price { get; set; }

    public DateOnly PricedOn { get; set; }

    public decimal Value => Money.Round(Quantity * Price);
}
