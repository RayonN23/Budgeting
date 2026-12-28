using Budgeting.Api.Retirement;

namespace Budgeting.Tests.Retirement;

public sealed class RetirementProjectorTests
{
    [Fact]
    public void WithoutGrowthTheMoneyAddsUpByHand()
    {
        RetirementPlan plan = Plan(retireAge: 65, planToAge: 67, yearlySpending: 6_200);

        RetirementProjection result = new RetirementProjector(plan, currentAge: 63).Project(10_000, 100);

        Assert.Equal(12_400, result.AtRetirement);
        Assert.Equal(12_400, result.Needed);
        Assert.Equal(100, result.ContributionNeeded);
        Assert.Null(result.RunsOutAtAge);
        Assert.Equal(
            [(63, 10_000m), (64, 11_200m), (65, 12_400m), (66, 6_200m), (67, 0m)],
            result.Points.Select(point => (point.Age, point.Balance)));
    }

    [Fact]
    public void GrowthIsWhatTheReturnLeavesAfterInflation()
    {
        RetirementPlan plan = Plan(retireAge: 65, planToAge: 90, yearlySpending: 40_000);
        plan.ReturnPercent = 5;
        plan.InflationPercent = 2;

        RetirementProjection result = new RetirementProjector(plan, currentAge: 55).Project(100_000, 0);

        // 100,000 x (1.05 / 1.02) ^ 10
        Assert.Equal(133_626.09m, result.AtRetirement);
    }

    [Fact]
    public void TheMoneyRunsOutInTheYearItCannotCover()
    {
        RetirementPlan plan = Plan(retireAge: 65, planToAge: 70, yearlySpending: 12_000);

        RetirementProjection result = new RetirementProjector(plan, currentAge: 65).Project(30_000, 0);

        // Two full years cost 24,000, so the 6,000 that is left covers half of the year at 67.
        Assert.Equal(67, result.RunsOutAtAge);
        Assert.Equal(60_000, result.Needed);
        Assert.Equal([30_000m, 18_000m, 6_000m, 0m, 0m, 0m], result.Points.Select(point => point.Balance));
    }

    [Fact]
    public void BenefitsOnlyHelpFromTheAgeTheyStart()
    {
        RetirementPlan plan = Plan(retireAge: 60, planToAge: 70, yearlySpending: 50_000);
        plan.YearlyBenefits = 20_000;
        plan.BenefitsFromAge = 65;

        RetirementProjection result = new RetirementProjector(plan, currentAge: 60).Project(0, 0);

        // Five years at 50,000 and five at 30,000.
        Assert.Equal(400_000, result.Needed);
    }

    [Fact]
    public void BenefitsAboveSpendingAreNotSaved()
    {
        RetirementPlan plan = Plan(retireAge: 65, planToAge: 70, yearlySpending: 20_000);
        plan.YearlyBenefits = 25_000;

        RetirementProjection result = new RetirementProjector(plan, currentAge: 65).Project(1_000, 0);

        Assert.Equal(0, result.Needed);
        Assert.Null(result.RunsOutAtAge);
        Assert.Equal(1_000, result.Points[^1].Balance);
    }

    [Fact]
    public void TheContributionItSuggestsReachesWhatIsNeeded()
    {
        RetirementPlan plan = Plan(retireAge: 65, planToAge: 95, yearlySpending: 60_000);
        plan.YearlyBenefits = 18_000;
        plan.ReturnPercent = 5;
        plan.InflationPercent = 2.1m;
        var projector = new RetirementProjector(plan, currentAge: 34);

        decimal suggested = projector.Project(40_000, 0).ContributionNeeded!.Value;
        RetirementProjection result = projector.Project(40_000, suggested);

        // Half a cent of rounding each month grows to a few dollars over 31 years.
        Assert.InRange(result.AtRetirement, result.Needed - 5, result.Needed + 5);
    }

    [Fact]
    public void ThereIsNoMonthlySavingToSuggestOnceRetired()
    {
        RetirementPlan plan = Plan(retireAge: 65, planToAge: 90, yearlySpending: 40_000);

        RetirementProjection result = new RetirementProjector(plan, currentAge: 70).Project(100_000, 500);

        Assert.Null(result.ContributionNeeded);
        Assert.Equal(100_000, result.AtRetirement);
        Assert.Equal(70, result.Points[0].Age);
        Assert.Equal(90, result.Points[^1].Age);
    }

    private static RetirementPlan Plan(int retireAge, int planToAge, decimal yearlySpending) => new()
    {
        RetireAge = retireAge,
        PlanToAge = planToAge,
        YearlySpending = yearlySpending,
        BenefitsFromAge = 65,
    };
}
