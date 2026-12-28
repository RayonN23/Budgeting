using Budgeting.Api.Categories;
using Budgeting.Api.Common;
using Budgeting.Api.Ledgers;

namespace Budgeting.Api.Transactions;

/// <summary>The rules that transactions and scheduled items share.</summary>
internal static class MovementCheck
{
    public static async Task<FieldErrors> CheckAsync(IMoneyMovement movement, string? category, Ledger ledger)
    {
        ArgumentNullException.ThrowIfNull(movement);
        ArgumentNullException.ThrowIfNull(ledger);
        bool ownsAccounts = await ledger.OwnsAccountsAsync(movement.AccountId, movement.ToAccountId);
        return new FieldErrors()
            .RequireAboveZero(movement.Amount, nameof(movement.Amount))
            .Require(ownsAccounts, nameof(movement.AccountId), "That account does not exist")
            .Require(HasAccount(movement), nameof(movement.AccountId), "Choose an account")
            .Require(GoesSomewhereElse(movement), nameof(movement.ToAccountId), "Choose two different accounts")
            .Require(CategoryNames.Fits(category, movement.Kind), nameof(category), "Choose a category");
    }

    private static bool HasAccount(IMoneyMovement movement) =>
        movement.AccountId is not null || (movement.Kind == EntryKind.Transfer && movement.ToAccountId is not null);

    private static bool GoesSomewhereElse(IMoneyMovement movement) =>
        movement.Kind != EntryKind.Transfer || movement.AccountId is null || movement.AccountId != movement.ToAccountId;
}
