using System.Text.Json.Nodes;
using Budgeting.Tests.Support;

namespace Budgeting.Tests.Retirement;

public sealed class RetirementTests : IDisposable
{
    private const string Retirement = "/api/retirement";

    private readonly ApiFactory _api = new();

    public void Dispose() => _api.Dispose();

    [Fact]
    public async Task BeforeThereIsAPlanItAlreadyShowsWhatIsSaved()
    {
        TestUser user = await UserSavingForRetirementAsync();

        JsonNode view = await user.GetAsync(Retirement);

        Assert.Null(view["plan"]);
        Assert.Null(view["projection"]);
        Assert.Equal(2026, view.Number("currentYear"));
        Assert.Equal(20_000, view.Number("saved"));
        Assert.Equal(1, view.Number("accountCount"));
        Assert.Equal(300, view.Number("scheduledPerMonth"));
    }

    [Fact]
    public async Task ThePlanUsesScheduledTransfersUntilAnAmountIsTypedIn()
    {
        TestUser user = await UserSavingForRetirementAsync();

        JsonNode scheduled = await user.PutAsync(Retirement, Plan());
        JsonNode typedIn = await user.PutAsync(Retirement, Plan(monthlyContribution: 100));

        // Two years away and without growth: 20,000 plus 24 payments.
        Assert.Equal(27_200, scheduled.Number("projection.atRetirement"));
        Assert.Equal(22_400, typedIn.Number("projection.atRetirement"));
        Assert.Equal(100, (await user.GetAsync(Retirement)).Number("plan.monthlyContribution"));
    }

    [Fact]
    public async Task ThePlanStillWorksAfterTheRetirementAgeInIt()
    {
        _api.Clock.MoveTo(2026, 12, 28);
        TestUser user = await UserSavingForRetirementAsync();
        await user.PutAsync(Retirement, Plan(birthYear: 1961));
        _api.Clock.MoveTo(2027, 1, 4);

        JsonNode view = await user.GetAsync(Retirement);

        Assert.Equal(66, view["projection"]!["points"]![0]!.Number("age"));
        Assert.Null(view.At("projection.contributionNeeded"));
    }

    [Theory]
    [InlineData(2020, 65, 90, 65, 5, "birthYear")]
    [InlineData(1963, 60, 90, 65, 5, "retireAge")]
    [InlineData(1963, 65, 65, 65, 5, "planToAge")]
    [InlineData(1963, 65, 90, 59, 5, "benefitsFromAge")]
    [InlineData(1963, 65, 90, 65, 16, "returnPercent")]
    public async Task AnImpossiblePlanIsRefused(
        int birthYear, int retireAge, int planToAge, int benefitsFromAge, int returnPercent, string field)
    {
        TestUser user = await TestUser.RegisterAsync(_api);

        JsonObject errors = await user.RefusedAsync(HttpMethod.Put, Retirement, new
        {
            birthYear, retireAge, planToAge, benefitsFromAge, returnPercent,
            yearlySpending = 1000, yearlyBenefits = 0, inflationPercent = 2,
        });

        Assert.Equal([field], errors.Select(error => error.Key));
    }

    private static object Plan(int birthYear = 1963, decimal? monthlyContribution = null) => new
    {
        birthYear, monthlyContribution,
        retireAge = 65, planToAge = 90, benefitsFromAge = 65,
        yearlySpending = 40_000, yearlyBenefits = 16_000, returnPercent = 0, inflationPercent = 0,
    };

    private async Task<TestUser> UserSavingForRetirementAsync()
    {
        TestUser user = await TestUser.RegisterAsync(_api);
        string chequing = await user.AddAccountAsync("Everyday", "chequing", 1000);
        await user.AddAccountAsync("Rainy day", "savings", 5000);
        string rrsp = await user.AddAccountAsync("RRSP", "investment", 20_000, forRetirement: true);
        await user.PostAsync("/api/recurring", new
        {
            name = "RRSP", amount = 150, kind = "transfer", cadence = "twiceAMonth", secondDay = 31,
            nextDate = "2027-01-15", accountId = chequing, toAccountId = rrsp,
        });
        return user;
    }
}
