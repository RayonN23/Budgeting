using Budgeting.Api.Accounts;
using Budgeting.Api.Common;
using Budgeting.Api.Ledgers;

namespace Budgeting.Api.Goals;

internal sealed record GoalView
{
    private const int MonthsPerYear = 12;

    // A finish date a century away tells nobody anything.
    private const int FurthestFinishInMonths = 100 * MonthsPerYear;

    public required Guid Id { get; init; }

    public required string Name { get; init; }

    public required decimal TargetAmount { get; init; }

    public required DateOnly? TargetDate { get; init; }

    public required Guid? AccountId { get; init; }

    public required decimal Saved { get; init; }

    /// <summary>What to put aside each month to finish on time. Null without a date, or once the goal is met.</summary>
    public required decimal? NeededPerMonth { get; init; }

    /// <summary>What scheduled transfers already add each month. Null when no account is linked.</summary>
    public required decimal? ScheduledPerMonth { get; init; }

    /// <summary>When the scheduled transfers will finish the goal. Null when they never will, or it is met.</summary>
    public required DateOnly? FinishesOn { get; init; }

    public static GoalView Of(Goal goal, Book book, DateOnly today)
    {
        ArgumentNullException.ThrowIfNull(goal);
        ArgumentNullException.ThrowIfNull(book);
        Account? account = book.Accounts.FirstOrDefault(row => row.Id == goal.AccountId);
        decimal saved = account is null ? goal.SavedAmount : book.BalanceOf(account);
        decimal left = Math.Max(0, goal.TargetAmount - saved);
        decimal? scheduled = account is null
            ? null
            : book.ScheduledPerMonth(new HashSet<Guid> { account.Id }, today);
        return new GoalView
        {
            Id = goal.Id,
            Name = goal.Name,
            TargetAmount = goal.TargetAmount,
            TargetDate = goal.TargetDate,
            AccountId = goal.AccountId,
            Saved = saved,
            NeededPerMonth = NeededToFinish(left, goal.TargetDate, today),
            ScheduledPerMonth = scheduled,
            FinishesOn = FinishDate(left, scheduled, today),
        };
    }

    private static decimal? NeededToFinish(decimal left, DateOnly? target, DateOnly today)
    {
        if (left == 0 || target is not { } date)
        {
            return null;
        }
        return Money.RoundUp(left / MonthsUntil(date, today));
    }

    // Part of a month is still one more chance to save. A goal that is overdue needs everything now.
    private static int MonthsUntil(DateOnly target, DateOnly today)
    {
        int months = ((target.Year - today.Year) * MonthsPerYear) + target.Month - today.Month;
        return Math.Max(1, target.Day > today.Day ? months + 1 : months);
    }

    private static DateOnly? FinishDate(decimal left, decimal? perMonth, DateOnly today)
    {
        if (left == 0 || perMonth is not > 0)
        {
            return null;
        }
        decimal months = Math.Ceiling(left / perMonth.Value);
        return months > FurthestFinishInMonths ? null : today.AddMonths((int)months);
    }
}
