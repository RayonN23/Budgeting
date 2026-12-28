using System.Net;
using System.Text.Json.Nodes;
using Budgeting.Tests.Support;

namespace Budgeting.Tests.Investments;

public sealed class HoldingTests : IDisposable
{
    private const string Holdings = "/api/holdings";

    private readonly ApiFactory _api = new();

    public void Dispose() => _api.Dispose();

    [Fact]
    public async Task AHoldingIsWorthItsQuantityTimesItsPrice()
    {
        TestUser user = await TestUser.RegisterAsync(_api);
        string tfsa = await user.AddAccountAsync("TFSA", "investment", 100);

        JsonNode holding = await user.PostAsync(Holdings, Holding(tfsa, quantity: 0.1234m, price: 100.55m));

        Assert.Equal("XEQT", holding.Text("symbol"));
        Assert.Equal(12.41m, holding.Number("value"));
        Assert.Equal(2.41m, holding.Number("gain"));
        Assert.Equal(112.41m, await user.BalanceOfAsync(tfsa));
    }

    [Fact]
    public async Task OnlyANewPriceChangesTheDateItIsFrom()
    {
        TestUser user = await TestUser.RegisterAsync(_api);
        string tfsa = await user.AddAccountAsync("TFSA", "investment", 0);
        string path = $"{Holdings}/{(await user.PostAsync(Holdings, Holding(tfsa, 1, 30))).Text("id")}";
        _api.Clock.MoveTo(2026, 3, 12);

        JsonNode moreShares = await user.PutAsync(path, Holding(tfsa, 2, 30));
        JsonNode newPrice = await user.PutAsync(path, Holding(tfsa, 2, 31));

        Assert.Equal("2026-03-10", moreShares.Text("pricedOn"));
        Assert.Equal("2026-03-12", newPrice.Text("pricedOn"));
    }

    [Fact]
    public async Task HoldingsNeedAnInvestmentAccount()
    {
        TestUser user = await TestUser.RegisterAsync(_api);
        string savings = await user.AddAccountAsync("Rainy day", "savings", 0);

        JsonObject errors = await user.RefusedAsync(HttpMethod.Post, Holdings, Holding(savings, 1, 30));

        Assert.True(errors.ContainsKey("accountId"));
    }

    [Fact]
    public async Task AnotherUsersHoldingLooksLikeItDoesNotExist()
    {
        TestUser owner = await TestUser.RegisterAsync(_api);
        TestUser other = await TestUser.RegisterAsync(_api, "other@example.com");
        string tfsa = await owner.AddAccountAsync("TFSA", "investment", 0);
        string path = $"{Holdings}/{(await owner.PostAsync(Holdings, Holding(tfsa, 1, 30))).Text("id")}";

        Assert.Equal(HttpStatusCode.NotFound, (await other.SendAsync(HttpMethod.Put, path, Holding(tfsa, 1, 1))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await other.SendAsync(HttpMethod.Delete, path)).StatusCode);
        Assert.Empty((await other.GetAsync(Holdings)).AsArray());
        Assert.Single((await owner.GetAsync(Holdings)).AsArray());
    }

    private static object Holding(string accountId, decimal quantity, decimal price) =>
        new { accountId, symbol = " xeqt ", quantity, bookCost = 10, price };
}
