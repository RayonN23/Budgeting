using System.Text.Json.Nodes;
using Budgeting.Tests.Support;

namespace Budgeting.Tests.Recurring;

public sealed class RecurringTests : IDisposable
{
    private const string Recurring = "/api/recurring";
    private const string Transactions = "/api/transactions";

    private readonly ApiFactory _api = new();

    public void Dispose() => _api.Dispose();

    [Fact]
    public async Task AStartInThePastFillsInTheHistory()
    {
        TestUser user = await TestUser.RegisterAsync(_api);
        string chequing = await user.AddAccountAsync("Everyday", "chequing", 1000);

        JsonNode item = await AddRentAsync(user, chequing, "2026-01-05");

        Assert.Equal("2026-04-05", item.Text("nextDate"));
        Assert.Equal(["2026-03-05"], await DatesAsync(user, "2026-03"));
        Assert.Equal(["2026-02-05"], await DatesAsync(user, "2026-02"));
        Assert.Equal(["2026-01-05"], await DatesAsync(user, "2026-01"));
        Assert.Equal(1000, await user.BalanceOfAsync(chequing));
    }

    [Fact]
    public async Task ADueItemIsRecordedOnceEvenWhenAPageAsksForManyThingsAtOnce()
    {
        TestUser user = await TestUser.RegisterAsync(_api);
        string chequing = await user.AddAccountAsync("Everyday", "chequing", 1000);
        await AddRentAsync(user, chequing, "2026-03-15");
        _api.Clock.MoveTo(2026, 3, 15);

        string[] pages = ["/api/overview", "/api/accounts", Transactions, Recurring, "/api/goals", "/api/retirement"];
        await Task.WhenAll(pages.Concat(pages).Select(page => Task.Run(() => user.GetAsync(page))));

        Assert.Equal(["2026-03-15"], await DatesAsync(user, "2026-03"));
        Assert.Equal(-200, await user.BalanceOfAsync(chequing));
    }

    [Fact]
    public async Task ARecordedEntryThatIsDeletedStaysDeleted()
    {
        TestUser user = await TestUser.RegisterAsync(_api);
        string chequing = await user.AddAccountAsync("Everyday", "chequing", 1000);
        await AddRentAsync(user, chequing, "2026-03-05");
        string id = (await user.GetAsync(Transactions))[0]!.Text("id");

        await user.DeleteAsync($"{Transactions}/{id}");
        _api.Clock.MoveTo(2026, 3, 11);

        Assert.Empty(await DatesAsync(user, "2026-03"));
    }

    [Fact]
    public async Task SavingTheFormUnchangedKeepsABillOnThe31st()
    {
        _api.Clock.MoveTo(2026, 2, 20);
        TestUser user = await TestUser.RegisterAsync(_api);
        string chequing = await user.AddAccountAsync("Everyday", "chequing", 1000);
        JsonNode item = await AddRentAsync(user, chequing, "2026-01-31");
        Assert.Equal("2026-02-28", item.Text("nextDate"));

        await user.PutAsync($"{Recurring}/{item.Text("id")}", Rent(chequing, "2026-02-28", amount: 1250));
        _api.Clock.MoveTo(2026, 3, 1);
        JsonNode changed = (await user.GetAsync(Recurring))[0]!;

        Assert.Equal("2026-03-31", changed.Text("nextDate"));
        Assert.Equal(1250, changed.Number("amount"));
    }

    [Fact]
    public async Task ANewNextDateMovesTheWholeSchedule()
    {
        TestUser user = await TestUser.RegisterAsync(_api);
        string chequing = await user.AddAccountAsync("Everyday", "chequing", 1000);
        string id = (await AddRentAsync(user, chequing, "2026-03-05")).Text("id");

        JsonNode moved = await user.PutAsync($"{Recurring}/{id}", Rent(chequing, "2026-03-20"));
        JsonObject errors = await user.RefusedAsync(HttpMethod.Put, $"{Recurring}/{id}", Rent(chequing, "2026-03-10"));

        Assert.Equal("2026-03-20", moved.Text("nextDate"));
        Assert.True(errors.ContainsKey("nextDate"));
    }

    [Fact]
    public async Task DeletingAnItemKeepsWhatItRecorded()
    {
        TestUser user = await TestUser.RegisterAsync(_api);
        string chequing = await user.AddAccountAsync("Everyday", "chequing", 1000);
        string id = (await AddRentAsync(user, chequing, "2026-03-05")).Text("id");

        await user.DeleteAsync($"{Recurring}/{id}");

        Assert.Empty((await user.GetAsync(Recurring)).AsArray());
        Assert.Equal(["2026-03-05"], await DatesAsync(user, "2026-03"));
    }

    [Fact]
    public async Task AnItemThatHasEndedHasNoNextDate()
    {
        TestUser user = await TestUser.RegisterAsync(_api);
        string chequing = await user.AddAccountAsync("Everyday", "chequing", 1000);

        JsonNode item = await user.PostAsync(Recurring, new
        {
            name = "Gym", amount = 50, kind = "expense", category = "Health", cadence = "monthly",
            nextDate = "2026-02-01", endDate = "2026-03-01", accountId = chequing,
        });

        Assert.Null(item["nextDate"]);
        Assert.Equal(0, item.Number("perMonth"));
    }

    [Fact]
    public async Task AnAmountThatRoundsToNothingIsRefused()
    {
        TestUser user = await TestUser.RegisterAsync(_api);
        string chequing = await user.AddAccountAsync("Everyday", "chequing", 1000);

        JsonObject errors = await user.RefusedAsync(
            HttpMethod.Post, Recurring, Rent(chequing, "2026-03-15", amount: 0.004m));

        Assert.True(errors.ContainsKey("amount"));
    }

    [Theory]
    [InlineData("twiceAMonth", "2026-03-15", null, null, "secondDay")]
    [InlineData("twiceAMonth", "2026-03-15", 15, null, "secondDay")]
    [InlineData("twiceAMonth", "2026-03-15", 32, null, "secondDay")]
    [InlineData("monthly", "2024-03-09", null, null, "nextDate")]
    [InlineData("monthly", "2031-03-11", null, null, "nextDate")]
    [InlineData("monthly", "2026-03-15", null, "2026-03-14", "endDate")]
    public async Task AnImpossibleScheduleIsRefused(
        string cadence, string nextDate, int? secondDay, string? endDate, string field)
    {
        TestUser user = await TestUser.RegisterAsync(_api);
        string chequing = await user.AddAccountAsync("Everyday", "chequing", 1000);

        JsonObject errors = await user.RefusedAsync(HttpMethod.Post, Recurring, new
        {
            name = "Pay", amount = 2500, kind = "income", category = "Salary", cadence, nextDate, secondDay, endDate,
            accountId = chequing,
        });

        Assert.Equal([field], errors.Select(error => error.Key));
    }

    private static Task<JsonNode> AddRentAsync(TestUser user, string accountId, string nextDate) =>
        user.PostAsync(Recurring, Rent(accountId, nextDate));

    private static object Rent(string accountId, string nextDate, decimal amount = 1200) =>
        new { name = "Rent", amount, kind = "expense", category = "Housing", cadence = "monthly", nextDate, accountId };

    private static async Task<IEnumerable<string>> DatesAsync(TestUser user, string month) =>
        (await user.GetAsync($"{Transactions}?month={month}")).AsArray().Select(entry => entry!.Text("date"));
}
