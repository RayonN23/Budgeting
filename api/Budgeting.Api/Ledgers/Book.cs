using Budgeting.Api.Accounts;
using Budgeting.Api.Common;
using Budgeting.Api.Investments;
using Budgeting.Api.Recurring;
using Budgeting.Api.Transactions;

namespace Budgeting.Api.Ledgers;

/// <summary>Everything one user has recorded, loaded once so that all the figures on a page agree.</summary>
internal sealed class Book
{
    public required IReadOnlyList<Account> Accounts { get; init; }

    public required IReadOnlyList<Transaction> Transactions { get; init; }

    public required IReadOnlyList<RecurringItem> Recurring { get; init; }

    public required IReadOnlyList<Holding> Holdings { get; init; }

    /// <summary>The account's money without its holdings. For a credit card, the amount owed.</summary>
    public decimal CashIn(Account account)
    {
        ArgumentNullException.ThrowIfNull(account);
        decimal moved = Transactions.Where(account.CountsSinceConfirmed).Sum(entry => entry.EffectOn(account.Id));
        return Money.Round(account.Kind == AccountKind.CreditCard
            ? account.ConfirmedBalance - moved
            : account.ConfirmedBalance + moved);
    }

    /// <summary>The account's money with its holdings. For a credit card, the amount owed.</summary>
    public decimal BalanceOf(Account account)
    {
        ArgumentNullException.ThrowIfNull(account);
        return CashIn(account) + Holdings.Where(holding => holding.AccountId == account.Id).Sum(holding => holding.Value);
    }

    public decimal TotalOf(params AccountKind[] kinds)
    {
        ArgumentNullException.ThrowIfNull(kinds);
        return Accounts.Where(account => kinds.Contains(account.Kind)).Sum(BalanceOf);
    }

    public HashSet<Guid> IdsOf(params AccountKind[] kinds)
    {
        ArgumentNullException.ThrowIfNull(kinds);
        return [.. Accounts.Where(account => kinds.Contains(account.Kind)).Select(account => account.Id)];
    }

    /// <summary>
    /// What scheduled transfers add to the accounts in an average month. Scheduled withdrawals count against
    /// it, so it can be below zero.
    /// </summary>
    public decimal ScheduledPerMonth(IReadOnlySet<Guid> accountIds, DateOnly today)
    {
        ArgumentNullException.ThrowIfNull(accountIds);
        return Money.Round(Recurring
            .Where(item => item.Kind == EntryKind.Transfer && item.NextDate(today) is not null)
            .Sum(item => item.EffectOn(accountIds) / item.Amount * item.AmountPerMonth()));
    }
}
