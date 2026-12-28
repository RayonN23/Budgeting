using Budgeting.Api.Common;

namespace Budgeting.Api.Goals;

internal sealed class Goal : IOwned
{
    public Guid Id { get; init; } = Guid.NewGuid();

    public string UserId { get; set; } = "";

    public string Name { get; set; } = "";

    public decimal TargetAmount { get; set; }

    public DateOnly? TargetDate { get; set; }

    /// <summary>When set, progress follows this account's balance and <see cref="SavedAmount"/> is ignored.</summary>
    public Guid? AccountId { get; set; }

    public decimal SavedAmount { get; set; }
}
