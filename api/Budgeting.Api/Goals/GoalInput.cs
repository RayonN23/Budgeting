using Budgeting.Api.Accounts;
using Budgeting.Api.Common;
using Budgeting.Api.Ledgers;
using Microsoft.EntityFrameworkCore;

namespace Budgeting.Api.Goals;

internal sealed record GoalInput
{
    public required string Name { get; init; }

    public required decimal TargetAmount { get; init; }

    public DateOnly? TargetDate { get; init; }

    public Guid? AccountId { get; init; }

    public decimal SavedAmount { get; init; }

    /// <param name="ledger">Used to look up the account.</param>
    /// <param name="goalId">The goal being changed, so that it doesn't clash with itself.</param>
    public async Task<FieldErrors> CheckAsync(Ledger ledger, Guid goalId)
    {
        ArgumentNullException.ThrowIfNull(ledger);
        return new FieldErrors()
            .RequireText(Name, nameof(Name), TextLimits.Name)
            .RequireAboveZero(TargetAmount, nameof(TargetAmount))
            .RequireZeroOrMore(SavedAmount, nameof(SavedAmount))
            .Require(await CanSaveInAccountAsync(ledger), nameof(AccountId), "Choose one of your accounts that isn’t a credit card")
            .Require(!await IsAccountTakenAsync(ledger, goalId), nameof(AccountId), "Another goal already counts this account");
    }

    public void ApplyTo(Goal goal)
    {
        ArgumentNullException.ThrowIfNull(goal);
        goal.Name = Name.Trim();
        goal.TargetAmount = Money.Round(TargetAmount);
        goal.TargetDate = TargetDate;
        goal.AccountId = AccountId;
        goal.SavedAmount = Money.Round(SavedAmount);
    }

    private async Task<bool> CanSaveInAccountAsync(Ledger ledger) =>
        AccountId is null || await ledger.Mine<Account>()
            .AnyAsync(account => account.Id == AccountId && account.Kind != AccountKind.CreditCard);

    // The same dollars must not count toward two goals.
    private async Task<bool> IsAccountTakenAsync(Ledger ledger, Guid goalId) =>
        AccountId is not null && await ledger.Mine<Goal>()
            .AnyAsync(goal => goal.Id != goalId && goal.AccountId == AccountId);
}
