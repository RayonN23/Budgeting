using Budgeting.Api.Accounts;
using Budgeting.Api.Categories;
using Budgeting.Api.Common;
using Budgeting.Api.Ledgers;
using Budgeting.Api.Recurring;
using Budgeting.Api.Transactions;

namespace Budgeting.Api.Overviews;

/// <summary>Works out every figure on the overview page from one loaded book.</summary>
internal sealed class OverviewBuilder
{
    private const int ForecastDays = 60;

    // Without scheduled pay there is no payday to count down to, so the page looks one month ahead.
    private const int DaysAheadWithoutPay = 30;

    private readonly Book _book;
    private readonly IReadOnlyList<CategoryLimit> _limits;
    private readonly DateOnly _today;

    // Everyday money is chequing less what is owed on cards, so paying off a card doesn't look like spending.
    private readonly HashSet<Guid> _everydayAccounts;
    private readonly HashSet<Guid> _savingsAccounts;

    public OverviewBuilder(Book book, IReadOnlyList<CategoryLimit> limits, DateOnly today)
    {
        ArgumentNullException.ThrowIfNull(book);
        ArgumentNullException.ThrowIfNull(limits);
        _book = book;
        _limits = limits;
        _today = today;
        _everydayAccounts = book.IdsOf(AccountKind.Chequing, AccountKind.CreditCard);
        _savingsAccounts = book.IdsOf(AccountKind.Savings, AccountKind.Investment);
    }

    public OverviewView Build() => new()
    {
        Today = _today,
        HasAccount = _book.Accounts.Count > 0,
        HasPay = _book.Recurring.Any(item => item.Kind == EntryKind.Income),
        HasBill = _book.Recurring.Any(item => item.Kind == EntryKind.Expense),
        UntilPay = MoneyUntilPay(),
        Forecast = Forecast(),
        ThisMonth = TotalsBetween(_today.FirstOfMonth(), _today),
        LastMonthToDate = TotalsBetween(_today.FirstOfMonth().AddMonths(-1), _today.AddMonths(-1)),
        Categories = SpendingThisMonth(),
        NetWorth = new NetWorth(
            _book.TotalOf(AccountKind.Chequing, AccountKind.Savings, AccountKind.Investment),
            _book.TotalOf(AccountKind.CreditCard)),
    };

    private UntilPay MoneyUntilPay()
    {
        DueItem? pay = NextPay();
        DateOnly through = pay?.Date.AddDays(-1) ?? _today.AddDays(DaysAheadWithoutPay);
        List<decimal> effects = [.. UpcomingThrough(through).Select(upcoming => upcoming.Effect)];
        return new UntilPay
        {
            Cash = _book.TotalOf(AccountKind.Chequing),
            CardsOwed = _book.TotalOf(AccountKind.CreditCard),
            ComingIn = effects.Where(effect => effect > 0).Sum(),
            GoingOut = -effects.Where(effect => effect < 0).Sum(),
            Through = through,
            NextPay = pay,
        };
    }

    // Pay is the salary, or the largest regular income when there is none. Otherwise a small monthly benefit
    // would cut the pay period short.
    private DueItem? NextPay() => _book.Recurring
        .Where(item => item.Kind == EntryKind.Income)
        .OrderByDescending(item => item.Category == CategoryNames.Salary)
        .ThenByDescending(item => item.Amount)
        .Select(item => item.NextDate(_today.AddDays(1)) is { } date ? DueItem.Of(item, date) : null)
        .FirstOrDefault(due => due is not null);

    private List<ForecastDay> Forecast()
    {
        ILookup<DateOnly, Upcoming> byDate = UpcomingThrough(_today.AddDays(ForecastDays)).ToLookup(upcoming => upcoming.Date);
        decimal balance = _book.TotalOf(AccountKind.Chequing) - _book.TotalOf(AccountKind.CreditCard);
        List<ForecastDay> days = [new(_today, balance, [])];
        for (int ahead = 1; ahead <= ForecastDays; ahead++)
        {
            DateOnly date = _today.AddDays(ahead);
            balance += byDate[date].Sum(upcoming => upcoming.Effect);
            days.Add(new ForecastDay(date, balance, [.. byDate[date].Select(upcoming => DueItem.Of(upcoming.Item, date))]));
        }
        return days;
    }

    // Anything due today has already been recorded as a transaction, so this starts tomorrow.
    private IEnumerable<Upcoming> UpcomingThrough(DateOnly through) => _book.Recurring
        .SelectMany(item => item.DatesBetween(_today.AddDays(1), through)
            .Select(date => new Upcoming(date, item, item.EffectOn(_everydayAccounts))))
        .OrderBy(upcoming => upcoming.Date);

    private MonthTotals TotalsBetween(DateOnly from, DateOnly to)
    {
        List<Transaction> entries = [.. _book.Transactions.Where(entry => entry.Date >= from && entry.Date <= to)];
        return new MonthTotals(
            Income: entries.Where(entry => entry.Kind == EntryKind.Income).Sum(entry => entry.Amount),
            Spent: entries.Where(entry => entry.Kind == EntryKind.Expense).Sum(entry => entry.Amount),
            Saved: entries.Where(entry => entry.Kind == EntryKind.Transfer).Sum(entry => entry.EffectOn(_savingsAccounts)));
    }

    // A category with a limit is listed even before anything is spent in it.
    private List<CategorySpending> SpendingThisMonth()
    {
        var spent = _book.Transactions
            .Where(entry => entry.Kind == EntryKind.Expense && entry.Date >= _today.FirstOfMonth() && entry.Date <= _today)
            .GroupBy(entry => entry.Category)
            .ToDictionary(group => group.Key, group => group.Sum(entry => entry.Amount));
        var limits = _limits.ToDictionary(limit => limit.Category, limit => limit.MonthlyLimit);
        return [.. spent.Keys.Union(limits.Keys)
            .Select(category => new CategorySpending(
                category, spent.GetValueOrDefault(category), limits.TryGetValue(category, out decimal limit) ? limit : null))
            .OrderByDescending(spending => spending.Spent)];
    }

    private sealed record Upcoming(DateOnly Date, RecurringItem Item, decimal Effect);
}
