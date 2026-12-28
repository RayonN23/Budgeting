using System.Net;
using System.Text.Json.Nodes;
using Budgeting.Tests.Support;

namespace Budgeting.Tests.Transactions;

public sealed class TransactionTests : IDisposable
{
    private const string Transactions = "/api/transactions";
    private const string Today = "2026-03-10";

    private readonly ApiFactory _api = new();

    public void Dispose() => _api.Dispose();

    [Fact]
    public async Task AMonthListsOnlyItsOwnEntriesNewestFirst()
    {
        TestUser user = await TestUser.RegisterAsync(_api);
        string chequing = await user.AddAccountAsync("Everyday", "chequing", 1000);
        await user.SpendAsync(chequing, 1, "2026-02-28");
        await user.SpendAsync(chequing, 2, "2026-03-01");
        await user.SpendAsync(chequing, 3, Today);
        await user.SpendAsync(chequing, 4, Today);

        Assert.Equal([4m, 3m, 2m], await AmountsAsync(user, Transactions));
        Assert.Equal([1m], await AmountsAsync(user, $"{Transactions}?month=2026-02"));
    }

    [Fact]
    public async Task AnEntryCanBeCorrectedAndDeleted()
    {
        TestUser user = await TestUser.RegisterAsync(_api);
        string chequing = await user.AddAccountAsync("Everyday", "chequing", 1000);
        string id = await user.SpendAsync(chequing, 40, Today);

        JsonNode changed = await user.PutAsync($"{Transactions}/{id}",
            new { date = Today, description = " Lunch ", amount = 14.005, kind = "expense", category = "Dining", accountId = chequing });
        decimal balance = await user.BalanceOfAsync(chequing);
        await user.DeleteAsync($"{Transactions}/{id}");

        Assert.Equal(("Lunch", "Dining", 14.01m), (changed.Text("description"), changed.Text("category"), changed.Number("amount")));
        Assert.Equal(985.99m, balance);
        Assert.Equal(1000, await user.BalanceOfAsync(chequing));
    }

    [Fact]
    public async Task ATransferNeedsNoCategoryAndCanHaveOneUnknownSide()
    {
        TestUser user = await TestUser.RegisterAsync(_api);
        string savings = await user.AddAccountAsync("Rainy day", "savings", 0);

        JsonNode entry = await user.MoveAsync(null, savings, 25, Today);

        Assert.Equal("Transfer", entry.Text("category"));
        Assert.Equal(25, await user.BalanceOfAsync(savings));
    }

    [Theory]
    [InlineData("2026-03-11", "10", "expense", "Groceries", "date")]
    [InlineData("1999-12-31", "10", "expense", "Groceries", "date")]
    [InlineData(Today, "0", "expense", "Groceries", "amount")]
    [InlineData(Today, "-5", "expense", "Groceries", "amount")]
    [InlineData(Today, "10", "expense", "Salary", "category")]
    [InlineData(Today, "10", "income", "Groceries", "category")]
    [InlineData(Today, "10", "expense", null, "category")]
    public async Task AWrongFieldIsNamed(string date, string amount, string kind, string? category, string field)
    {
        TestUser user = await TestUser.RegisterAsync(_api);
        string chequing = await user.AddAccountAsync("Everyday", "chequing", 1000);
        var body = new
        {
            date,
            description = "Shop",
            amount = decimal.Parse(amount, System.Globalization.CultureInfo.InvariantCulture),
            kind,
            category,
            accountId = chequing,
        };

        JsonObject errors = await user.RefusedAsync(HttpMethod.Post, Transactions, body);

        Assert.Equal([field], errors.Select(error => error.Key));
    }

    [Fact]
    public async Task MoneyHasToMoveBetweenTheUsersOwnAccounts()
    {
        TestUser owner = await TestUser.RegisterAsync(_api);
        TestUser other = await TestUser.RegisterAsync(_api, "other@example.com");
        string mine = await owner.AddAccountAsync("Everyday", "chequing", 1000);
        string theirs = await other.AddAccountAsync("Everyday", "chequing", 1000);

        Assert.True((await RefuseTransferAsync(owner, mine, theirs)).ContainsKey("accountId"));
        Assert.True((await RefuseTransferAsync(owner, null, null)).ContainsKey("accountId"));
        Assert.True((await RefuseTransferAsync(owner, mine, mine)).ContainsKey("toAccountId"));
    }

    [Fact]
    public async Task AnotherUsersEntryLooksLikeItDoesNotExist()
    {
        TestUser owner = await TestUser.RegisterAsync(_api);
        TestUser other = await TestUser.RegisterAsync(_api, "other@example.com");
        string id = await owner.SpendAsync(await owner.AddAccountAsync("Everyday", "chequing", 1000), 40, Today);

        HttpResponseMessage response = await other.SendAsync(HttpMethod.Delete, $"{Transactions}/{id}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal([40m], await AmountsAsync(owner, Transactions));
    }

    [Theory]
    [InlineData("""{"date":"2026-03-10","description":"Shop","kind":"expense","category":"Groceries"}""")]
    [InlineData("""{"date":"2026-03-10","description":null,"amount":1,"kind":"expense","category":"Groceries"}""")]
    [InlineData("""{"date":"2026-03-10","description":"Shop","amount":1,"kind":1,"category":"Groceries"}""")]
    [InlineData("""{"date":"yesterday","description":"Shop","amount":1,"kind":"expense","category":"Groceries"}""")]
    [InlineData("not json")]
    public async Task ABrokenRequestIsRefusedWithoutAnError500(string body)
    {
        TestUser user = await TestUser.RegisterAsync(_api);

        HttpResponseMessage response = await user.SendTextAsync(Transactions, body);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Theory]
    [InlineData("March")]
    [InlineData("2026-13")]
    public async Task AMonthThatIsNotOneIsRefused(string month)
    {
        TestUser user = await TestUser.RegisterAsync(_api);

        HttpResponseMessage response = await user.SendAsync(HttpMethod.Get, $"{Transactions}?month={month}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task TodayIsTheUsersDateAndNotTheServers()
    {
        TestUser user = await TestUser.RegisterAsync(_api);
        string chequing = await user.AddAccountAsync("Everyday", "chequing", 1000);
        // 01:00 UTC on the 11th is still the evening of the 10th in Toronto, and already the 11th in Tokyo.
        _api.Clock.MoveTo(2026, 3, 11, utcHour: 1);
        var tomorrow = new { date = "2026-03-11", description = "Shop", amount = 5, kind = "expense", category = "Dining", accountId = chequing };

        user.SetTimeZone("America/Toronto");
        JsonObject errors = await user.RefusedAsync(HttpMethod.Post, Transactions, tomorrow);
        user.SetTimeZone("Asia/Tokyo");
        JsonNode accepted = await user.PostAsync(Transactions, tomorrow);

        Assert.True(errors.ContainsKey("date"));
        Assert.Equal("2026-03-11", accepted.Text("date"));
    }

    private static Task<JsonObject> RefuseTransferAsync(TestUser user, string? from, string? to) =>
        user.RefusedAsync(HttpMethod.Post, Transactions,
            new { date = Today, description = "Move", amount = 5, kind = "transfer", accountId = from, toAccountId = to });

    private static async Task<IEnumerable<decimal>> AmountsAsync(TestUser user, string path) =>
        (await user.GetAsync(path)).AsArray().Select(entry => entry!.Number("amount"));
}
