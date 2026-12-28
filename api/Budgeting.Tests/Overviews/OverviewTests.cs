using System.Text.Json.Nodes;
using Budgeting.Tests.Support;

namespace Budgeting.Tests.Overviews;

public sealed class OverviewTests : IDisposable
{
    private const string Overview = "/api/overview";
    private const string Recurring = "/api/recurring";

    private readonly ApiFactory _api = new();

    public void Dispose() => _api.Dispose();

    [Fact]
    public async Task AnEmptyAccountHasNothingToShowYet()
    {
        TestUser user = await TestUser.RegisterAsync(_api);

        JsonNode view = await user.GetAsync(Overview);

        Assert.Equal("2026-03-10", view.Text("today"));
        Assert.Equal((false, false, false), (view.Flag("hasAccount"), view.Flag("hasPay"), view.Flag("hasBill")));
        Assert.Equal(0, view.Number("untilPay.left"));
        Assert.Empty(view["categories"]!.AsArray());
    }

    [Fact]
    public async Task WhatIsLeftUntilPaydayCountsEveryScheduledItemBeforeIt()
    {
        JsonNode view = await (await UserWithARegularMonthAsync()).GetAsync(Overview);

        Assert.Equal(2000, view.Number("untilPay.cash"));
        Assert.Equal(300, view.Number("untilPay.cardsOwed"));
        Assert.Equal(50, view.Number("untilPay.comingIn"));
        // Rent 1,200, storage 20 and 200 to savings. Paying the card changes nothing.
        Assert.Equal(1420, view.Number("untilPay.goingOut"));
        Assert.Equal(330, view.Number("untilPay.left"));
        Assert.Equal("2026-03-19", view.Text("untilPay.through"));
    }

    [Fact]
    public async Task PaydayIsTheSalaryEvenWhenABenefitComesSooner()
    {
        JsonNode view = await (await UserWithARegularMonthAsync()).GetAsync(Overview);

        Assert.Equal("Pay", view.Text("untilPay.nextPay.name"));
        Assert.Equal("2026-03-20", view.Text("untilPay.nextPay.date"));
    }

    [Fact]
    public async Task TheForecastFollowsTheScheduleForSixtyDays()
    {
        JsonNode view = await (await UserWithARegularMonthAsync()).GetAsync(Overview);

        JsonArray days = view["forecast"]!.AsArray();

        Assert.Equal(61, days.Count);
        Assert.Equal(1700, BalanceOn(days, "2026-03-10"));
        Assert.Equal(1680, BalanceOn(days, "2026-03-12"));
        Assert.Equal(530, BalanceOn(days, "2026-03-15"));
        Assert.Equal(330, BalanceOn(days, "2026-03-19"));
        Assert.Equal(2830, BalanceOn(days, "2026-03-20"));
        // Four pays, and two each of the rent, the storage, the savings and the benefit.
        Assert.Equal(8960, BalanceOn(days, "2026-05-09"));
        Assert.Equal("Rent", days.Single(day => day!.Text("date") == "2026-03-15")!["items"]![0]!.Text("name"));
    }

    [Fact]
    public async Task TheItemsUntilPaydayAddUpToWhatIsLeft()
    {
        JsonNode view = await (await UserWithARegularMonthAsync()).GetAsync(Overview);

        List<JsonNode> due = [.. view["forecast"]!.AsArray().Take(10).SelectMany(day => day!["items"]!.AsArray()).OfType<JsonNode>()];

        Assert.Equal(330 - 1700, due.Sum(item => item.Number("effect")));
        Assert.Equal([-20, 50, -1200, -200, 0], due.Select(item => item.Number("effect")));
    }

    [Fact]
    public async Task NetWorthAddsHoldingsAndTakesOffCards()
    {
        TestUser user = await UserWithARegularMonthAsync();
        string tfsa = await user.AddAccountAsync("TFSA", "investment", 10_000);
        await user.PostAsync("/api/holdings", new { accountId = tfsa, symbol = "XEQT", quantity = 10, bookCost = 300, price = 31.5 });

        JsonNode view = await user.GetAsync(Overview);

        Assert.Equal(17_315, view.Number("netWorth.assets"));
        Assert.Equal(300, view.Number("netWorth.debts"));
        Assert.Equal(17_015, view.Number("netWorth.total"));
    }

    [Fact]
    public async Task WithoutPayItLooksThirtyDaysAhead()
    {
        TestUser user = await TestUser.RegisterAsync(_api);
        string chequing = await user.AddAccountAsync("Everyday", "chequing", 1000);
        await AddBillAsync(user, chequing, "Rent", 400, "2026-04-09");
        await AddBillAsync(user, chequing, "Heating", 50, "2026-04-10");

        JsonNode view = await user.GetAsync(Overview);

        Assert.Null(view.At("untilPay.nextPay"));
        Assert.Equal("2026-04-09", view.Text("untilPay.through"));
        Assert.Equal(600, view.Number("untilPay.left"));
    }

    [Fact]
    public async Task ThisMonthIsComparedWithTheSameDaysOfLastMonth()
    {
        TestUser user = await TestUser.RegisterAsync(_api);
        string chequing = await user.AddAccountAsync("Everyday", "chequing", 1000);
        await user.SpendAsync(chequing, 100, "2026-02-01");
        await user.SpendAsync(chequing, 10, "2026-02-10");
        await user.SpendAsync(chequing, 1000, "2026-02-11");
        await user.SpendAsync(chequing, 70, "2026-03-01");
        await user.SpendAsync(chequing, 30, "2026-03-10");

        JsonNode view = await user.GetAsync(Overview);

        Assert.Equal(100, view.Number("thisMonth.spent"));
        Assert.Equal(110, view.Number("lastMonthToDate.spent"));
    }

    [Fact]
    public async Task MovingMoneyIsSavingOrACardPaymentButNeverSpending()
    {
        TestUser user = await TestUser.RegisterAsync(_api);
        string chequing = await user.AddAccountAsync("Everyday", "chequing", 1000);
        string savings = await user.AddAccountAsync("Rainy day", "savings", 0);
        string tfsa = await user.AddAccountAsync("TFSA", "investment", 0);
        string card = await user.AddAccountAsync("Amex", "creditCard", 300);
        await user.MoveAsync(chequing, savings, 250, "2026-03-02");
        await user.MoveAsync(savings, chequing, 50, "2026-03-03");
        await user.MoveAsync(savings, tfsa, 100, "2026-03-04");
        await user.MoveAsync(chequing, card, 300, "2026-03-05");

        JsonNode view = await user.GetAsync(Overview);

        Assert.Equal(200, view.Number("thisMonth.saved"));
        Assert.Equal(0, view.Number("thisMonth.spent"));
        Assert.Equal(0, view.Number("thisMonth.income"));
    }

    [Fact]
    public async Task CategoriesListSpendingAndEveryLimit()
    {
        TestUser user = await TestUser.RegisterAsync(_api);
        string chequing = await user.AddAccountAsync("Everyday", "chequing", 1000);
        await user.SpendAsync(chequing, 12, "2026-03-02", "Dining");
        await user.SpendAsync(chequing, 80, "2026-03-03");
        await user.SpendAsync(chequing, 500, "2026-02-28");
        await user.PutAsync("/api/limits/Groceries", new { monthlyLimit = 400 });
        await user.PutAsync("/api/limits/Travel", new { monthlyLimit = 100 });
        await user.PutAsync("/api/limits/Travel", new { monthlyLimit = 150 });

        JsonNode view = await user.GetAsync(Overview);

        Assert.Equal(
            [("Groceries", 80, 400), ("Dining", 12, null), ("Travel", 0, 150)],
            view["categories"]!.AsArray().Select(SpentAndLimit));
    }

    [Fact]
    public async Task ALimitCanBeRemovedAndNeedsARealCategory()
    {
        TestUser user = await TestUser.RegisterAsync(_api);
        await user.PutAsync("/api/limits/Groceries", new { monthlyLimit = 400 });

        await user.DeleteAsync("/api/limits/Groceries");
        JsonObject wrongName = await user.RefusedAsync(HttpMethod.Put, "/api/limits/Salary", new { monthlyLimit = 1 });
        JsonObject wrongAmount = await user.RefusedAsync(HttpMethod.Put, "/api/limits/Dining", new { monthlyLimit = 0 });

        Assert.Empty((await user.GetAsync(Overview))["categories"]!.AsArray());
        Assert.True(wrongName.ContainsKey("category"));
        Assert.True(wrongAmount.ContainsKey("monthlyLimit"));
    }

    private static decimal BalanceOn(JsonArray days, string date) =>
        days.Single(day => day!.Text("date") == date)!.Number("balance");

    private static (string Category, decimal Spent, decimal? Limit) SpentAndLimit(JsonNode? category) =>
        (category!.Text("category"), category!.Number("spent"), category!["limit"]?.GetValue<decimal>());

    private static Task<JsonNode> AddBillAsync(
        TestUser user, string accountId, string name, decimal amount, string nextDate) =>
        user.PostAsync(Recurring,
            new { name, amount, kind = "expense", category = "Housing", cadence = "monthly", nextDate, accountId });

    private static Task<JsonNode> AddTransferAsync(
        TestUser user, string accountId, string toAccountId, decimal amount, string nextDate) =>
        user.PostAsync(Recurring,
            new { name = "Move", amount, kind = "transfer", cadence = "monthly", nextDate, accountId, toAccountId });

    private async Task<TestUser> UserWithARegularMonthAsync()
    {
        TestUser user = await TestUser.RegisterAsync(_api);
        string chequing = await user.AddAccountAsync("Everyday", "chequing", 2000);
        string card = await user.AddAccountAsync("Amex", "creditCard", 300);
        string savings = await user.AddAccountAsync("Rainy day", "savings", 5000);
        await user.PostAsync(Recurring, new
        {
            name = "Pay", amount = 2500, kind = "income", category = "Salary", cadence = "biweekly",
            nextDate = "2026-03-20", accountId = chequing,
        });
        await user.PostAsync(Recurring, new
        {
            name = "Benefit", amount = 50, kind = "income", category = "Government benefits", cadence = "monthly",
            nextDate = "2026-03-13", accountId = chequing,
        });
        await AddBillAsync(user, chequing, "Rent", 1200, "2026-03-15");
        await AddBillAsync(user, card, "Storage", 20, "2026-03-12");
        await AddTransferAsync(user, chequing, savings, 200, "2026-03-16");
        await AddTransferAsync(user, chequing, card, 300, "2026-03-18");
        return user;
    }
}
