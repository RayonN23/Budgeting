using System.Net;
using System.Text.Json.Nodes;
using Budgeting.Tests.Support;

namespace Budgeting.Tests.Accounts;

public sealed class AccountTests : IDisposable
{
    private const string Today = "2026-03-10";
    private const string Yesterday = "2026-03-09";

    private readonly ApiFactory _api = new();

    public void Dispose() => _api.Dispose();

    [Fact]
    public async Task ANewEntryChangesTheBalanceButAnOlderOneIsAlreadyInIt()
    {
        TestUser user = await TestUser.RegisterAsync(_api);
        string chequing = await user.AddAccountAsync("Everyday", "chequing", 1000);

        await user.SpendAsync(chequing, 30, Yesterday);
        await user.SpendAsync(chequing, 40, Today);

        Assert.Equal(960, await user.BalanceOfAsync(chequing));
    }

    [Fact]
    public async Task SpendingOnACardRaisesWhatIsOwedAndPayingItLowersBoth()
    {
        TestUser user = await TestUser.RegisterAsync(_api);
        string chequing = await user.AddAccountAsync("Everyday", "chequing", 1000);
        string card = await user.AddAccountAsync("Amex", "creditCard", 200);

        await user.SpendAsync(card, 50, Today);
        await user.MoveAsync(chequing, card, 100, Today);

        Assert.Equal(150, await user.BalanceOfAsync(card));
        Assert.Equal(900, await user.BalanceOfAsync(chequing));
    }

    [Fact]
    public async Task RenamingAnAccountKeepsTheEntriesMadeSince()
    {
        TestUser user = await TestUser.RegisterAsync(_api);
        string chequing = await user.AddAccountAsync("Everyday", "chequing", 1000);
        await user.SpendAsync(chequing, 40, Today);

        await user.PutAsync($"/api/accounts/{chequing}", new { name = "RBC", kind = "chequing", balance = 960 });
        _api.Clock.MoveTo(2026, 3, 11);

        Assert.Equal(960, await user.BalanceOfAsync(chequing));
        JsonNode account = (await user.GetAsync("/api/accounts"))[0]!;
        Assert.Equal("RBC", account.Text("name"));
        Assert.Equal(Today, account.Text("confirmedOn"));
    }

    [Fact]
    public async Task TypingInANewBalanceReplacesWhatWasWorkedOut()
    {
        TestUser user = await TestUser.RegisterAsync(_api);
        string chequing = await user.AddAccountAsync("Everyday", "chequing", 1000);
        await user.SpendAsync(chequing, 40, Today);

        await user.PutAsync($"/api/accounts/{chequing}", new { name = "Everyday", kind = "chequing", balance = 700 });

        Assert.Equal(700, await user.BalanceOfAsync(chequing));
    }

    [Fact]
    public async Task AnAccountInUseCannotBeDeleted()
    {
        TestUser user = await TestUser.RegisterAsync(_api);
        string chequing = await user.AddAccountAsync("Everyday", "chequing", 1000);
        string entry = await user.SpendAsync(chequing, 40, Today);

        HttpResponseMessage refused = await user.SendAsync(HttpMethod.Delete, $"/api/accounts/{chequing}");
        await user.DeleteAsync($"/api/transactions/{entry}");
        await user.DeleteAsync($"/api/accounts/{chequing}");

        Assert.Equal(HttpStatusCode.Conflict, refused.StatusCode);
        Assert.Empty((await user.GetAsync("/api/accounts")).AsArray());
    }

    [Fact]
    public async Task AnAccountWithHoldingsStaysAnInvestmentAccount()
    {
        TestUser user = await TestUser.RegisterAsync(_api);
        string tfsa = await user.AddAccountAsync("TFSA", "investment", 0);
        await user.PostAsync("/api/holdings", new { accountId = tfsa, symbol = "XEQT", quantity = 1, bookCost = 30, price = 31 });

        JsonObject errors = await user.RefusedAsync(
            HttpMethod.Put, $"/api/accounts/{tfsa}", new { name = "TFSA", kind = "savings", balance = 0 });

        Assert.True(errors.ContainsKey("kind"));
    }

    [Fact]
    public async Task OnlySavingsAndInvestmentsKeepAPlanAndCountForRetirement()
    {
        TestUser user = await TestUser.RegisterAsync(_api);

        JsonNode chequing = await user.PostAsync("/api/accounts",
            new { name = "Everyday", kind = "chequing", plan = "tfsa", balance = 1, forRetirement = true });
        JsonNode savings = await user.PostAsync("/api/accounts",
            new { name = "Rainy day", kind = "savings", plan = "tfsa", balance = 1, forRetirement = true });

        Assert.Equal(("none", false), (chequing.Text("plan"), chequing.Flag("forRetirement")));
        Assert.Equal(("tfsa", true), (savings.Text("plan"), savings.Flag("forRetirement")));
    }

    [Fact]
    public async Task AnotherUsersAccountLooksLikeItDoesNotExist()
    {
        TestUser owner = await TestUser.RegisterAsync(_api);
        TestUser other = await TestUser.RegisterAsync(_api, "other@example.com");
        string chequing = await owner.AddAccountAsync("Everyday", "chequing", 1000);
        string path = $"/api/accounts/{chequing}";

        HttpResponseMessage changed = await other.SendAsync(
            HttpMethod.Put, path, new { name = "Mine now", kind = "chequing", balance = 0 });
        HttpResponseMessage deleted = await other.SendAsync(HttpMethod.Delete, path);

        Assert.Equal((HttpStatusCode.NotFound, HttpStatusCode.NotFound), (changed.StatusCode, deleted.StatusCode));
        Assert.Empty((await other.GetAsync("/api/accounts")).AsArray());
        Assert.Equal(1000, await owner.BalanceOfAsync(chequing));
    }
}
