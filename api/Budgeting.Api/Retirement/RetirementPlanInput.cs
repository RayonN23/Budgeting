using Budgeting.Api.Common;

namespace Budgeting.Api.Retirement;

/// <summary>The plan as the form sends it and gets it back.</summary>
internal sealed record RetirementPlanInput
{
    private const int YoungestAge = 16;
    private const int LatestRetireAge = 90;
    private const int LatestPlanToAge = 110;
    private const int EarliestBenefitsAge = 60;
    private const int LatestBenefitsAge = 70;
    private const int HighestPercent = 15;

    public required int BirthYear { get; init; }

    public required int RetireAge { get; init; }

    public required int PlanToAge { get; init; }

    public required decimal YearlySpending { get; init; }

    public required decimal YearlyBenefits { get; init; }

    public required int BenefitsFromAge { get; init; }

    public decimal? MonthlyContribution { get; init; }

    public required decimal ReturnPercent { get; init; }

    public required decimal InflationPercent { get; init; }

    public static RetirementPlanInput Of(RetirementPlan plan)
    {
        ArgumentNullException.ThrowIfNull(plan);
        return new RetirementPlanInput
        {
            BirthYear = plan.BirthYear,
            RetireAge = plan.RetireAge,
            PlanToAge = plan.PlanToAge,
            YearlySpending = plan.YearlySpending,
            YearlyBenefits = plan.YearlyBenefits,
            BenefitsFromAge = plan.BenefitsFromAge,
            MonthlyContribution = plan.MonthlyContribution,
            ReturnPercent = plan.ReturnPercent,
            InflationPercent = plan.InflationPercent,
        };
    }

    public FieldErrors Check(int currentYear)
    {
        int age = currentYear - BirthYear;
        return new FieldErrors()
            .Require(age is >= YoungestAge and < LatestPlanToAge, nameof(BirthYear), "Enter the year you were born")
            .Require(RetireAge >= age && RetireAge <= LatestRetireAge, nameof(RetireAge),
                $"Enter an age from your current one to {LatestRetireAge}")
            .Require(PlanToAge > RetireAge && PlanToAge <= LatestPlanToAge, nameof(PlanToAge),
                $"Enter an age after you retire, up to {LatestPlanToAge}")
            .Require(BenefitsFromAge is >= EarliestBenefitsAge and <= LatestBenefitsAge, nameof(BenefitsFromAge),
                $"Enter an age from {EarliestBenefitsAge} to {LatestBenefitsAge}")
            .Require(IsUsual(ReturnPercent), nameof(ReturnPercent), $"Enter 0 to {HighestPercent}")
            .Require(IsUsual(InflationPercent), nameof(InflationPercent), $"Enter 0 to {HighestPercent}")
            .RequireAboveZero(YearlySpending, nameof(YearlySpending))
            .RequireZeroOrMore(YearlyBenefits, nameof(YearlyBenefits))
            .RequireZeroOrMore(MonthlyContribution ?? 0, nameof(MonthlyContribution));
    }

    public void ApplyTo(RetirementPlan plan)
    {
        ArgumentNullException.ThrowIfNull(plan);
        plan.BirthYear = BirthYear;
        plan.RetireAge = RetireAge;
        plan.PlanToAge = PlanToAge;
        plan.YearlySpending = YearlySpending;
        plan.YearlyBenefits = YearlyBenefits;
        plan.BenefitsFromAge = BenefitsFromAge;
        plan.MonthlyContribution = MonthlyContribution;
        plan.ReturnPercent = ReturnPercent;
        plan.InflationPercent = InflationPercent;
    }

    private static bool IsUsual(decimal percent) => percent is >= 0 and <= HighestPercent;
}
