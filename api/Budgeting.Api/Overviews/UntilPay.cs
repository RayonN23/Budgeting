namespace Budgeting.Api.Overviews;

/// <summary>What is free to spend before the next payday, with the figures it is made of.</summary>
internal sealed record UntilPay
{
    public required decimal Cash { get; init; }

    public required decimal CardsOwed { get; init; }

    /// <summary>Other money scheduled to arrive before payday. The pay itself is not counted.</summary>
    public required decimal ComingIn { get; init; }

    public required decimal GoingOut { get; init; }

    public decimal Left => Cash - CardsOwed + ComingIn - GoingOut;

    /// <summary>The last day counted, which is the day before payday.</summary>
    public required DateOnly Through { get; init; }

    /// <summary>Null when no pay is scheduled.</summary>
    public required DueItem? NextPay { get; init; }
}
