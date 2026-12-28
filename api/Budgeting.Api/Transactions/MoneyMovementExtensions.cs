namespace Budgeting.Api.Transactions;

internal static class MoneyMovementExtensions
{
    /// <summary>
    /// What the movement does to the user's money in one account: above zero when it gains. Paying a credit
    /// card is a gain for the card, because less is owed on it.
    /// </summary>
    public static decimal EffectOn(this IMoneyMovement movement, Guid accountId)
    {
        ArgumentNullException.ThrowIfNull(movement);
        decimal atAccount = movement.AccountId == accountId ? movement.Amount : 0;
        decimal atDestination = movement.ToAccountId == accountId ? movement.Amount : 0;
        return movement.Kind switch
        {
            EntryKind.Income => atAccount,
            EntryKind.Expense => -atAccount,
            _ => atDestination - atAccount,
        };
    }

    /// <summary>What the movement does to the accounts together. Moving money between two of them is zero.</summary>
    public static decimal EffectOn(this IMoneyMovement movement, IEnumerable<Guid> accountIds)
    {
        ArgumentNullException.ThrowIfNull(accountIds);
        return accountIds.Sum(movement.EffectOn);
    }
}
