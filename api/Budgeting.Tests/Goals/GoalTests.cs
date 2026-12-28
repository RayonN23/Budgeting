using System.Text.Json.Nodes;
using Budgeting.Tests.Support;

namespace Budgeting.Tests.Goals;

public sealed class GoalTests : IDisposable
{
    private const string Goals = "/api/goals";

    private readonly ApiFactory _api = new();

    public void Dispose() => _api.Dispose();

    [Fact]
    public async Task AGoalLinkedToAnAccountFollowsItsBalanceAndTransfers()
    {
        TestUser user = await TestUser.RegisterAsync(_api);
        string chequing = await user.AddAccountAsync("Everyday", "chequing", 1000);
        string savings = await user.AddAccountAsync("Rainy day", "savings", 5000);
        await user.PostAsync("/api/recurring", new
        {
            name = "Savings", amount = 200, kind = "transfer", cadence = "monthly", nextDate = "2026-03-16",
            accountId = chequing, toAccountId = savings,
        });

        JsonNode goal = await user.PostAsync(Goals,
            new { name = "Emergency fund", targetAmount = 6000, targetDate = "2026-07-10", accountId = savings });

        Assert.Equal(5000, goal.Number("saved"));
        Assert.Equal(250, goal.Number("neededPerMonth"));
        Assert.Equal(200, goal.Number("scheduledPerMonth"));
        Assert.Equal("2026-08-10", goal.Text("finishesOn"));
    }

    [Theory]
    [InlineData("2026-06-10", 300)]
    [InlineData("2026-06-11", 225)]
    [InlineData("2026-03-20", 900)]
    [InlineData("2025-12-31", 900)]
    public async Task TheMonthlyAmountCountsTheMonthsThatAreLeft(string targetDate, int expected)
    {
        TestUser user = await TestUser.RegisterAsync(_api);

        JsonNode goal = await user.PostAsync(Goals, new { name = "Trip", targetAmount = 1000, savedAmount = 100, targetDate });

        Assert.Equal(expected, goal.Number("neededPerMonth"));
    }

    [Fact]
    public async Task TheMonthlyAmountRoundsUpSoTheLastPaymentIsEnough()
    {
        TestUser user = await TestUser.RegisterAsync(_api);

        JsonNode goal = await user.PostAsync(Goals, new { name = "Trip", targetAmount = 100, targetDate = "2026-06-10" });

        Assert.Equal(33.34m, goal.Number("neededPerMonth"));
    }

    [Fact]
    public async Task AGoalThatIsMetNeedsNothingMore()
    {
        TestUser user = await TestUser.RegisterAsync(_api);

        JsonNode goal = await user.PostAsync(Goals,
            new { name = "Trip", targetAmount = 1000, savedAmount = 1200, targetDate = "2026-06-10" });

        Assert.Null(goal["neededPerMonth"]);
        Assert.Null(goal["finishesOn"]);
        Assert.Equal(1200, goal.Number("saved"));
    }

    [Fact]
    public async Task TheSameMoneyCannotCountTowardTwoGoals()
    {
        TestUser user = await TestUser.RegisterAsync(_api);
        string savings = await user.AddAccountAsync("Rainy day", "savings", 5000);
        string card = await user.AddAccountAsync("Amex", "creditCard", 0);
        string id = (await user.PostAsync(Goals, new { name = "Trip", targetAmount = 1, accountId = savings })).Text("id");

        JsonObject taken = await user.RefusedAsync(HttpMethod.Post, Goals, new { name = "Car", targetAmount = 1, accountId = savings });
        JsonObject owed = await user.RefusedAsync(HttpMethod.Post, Goals, new { name = "Car", targetAmount = 1, accountId = card });
        JsonNode renamed = await user.PutAsync($"{Goals}/{id}", new { name = "Japan", targetAmount = 2, accountId = savings });

        Assert.True(taken.ContainsKey("accountId"));
        Assert.True(owed.ContainsKey("accountId"));
        Assert.Equal("Japan", renamed.Text("name"));
    }

    [Fact]
    public async Task TheSoonestGoalComesFirst()
    {
        TestUser user = await TestUser.RegisterAsync(_api);
        await user.PostAsync(Goals, new { name = "Someday", targetAmount = 1 });
        await user.PostAsync(Goals, new { name = "Later", targetAmount = 1, targetDate = "2027-01-01" });
        await user.PostAsync(Goals, new { name = "Soon", targetAmount = 1, targetDate = "2026-06-01" });

        JsonArray goals = (await user.GetAsync(Goals)).AsArray();

        Assert.Equal(["Soon", "Later", "Someday"], goals.Select(goal => goal!.Text("name")));
    }
}
