using Budgeting.Api.Common;

namespace Budgeting.Api.Retirement;

/// <summary>What the user expects of retirement. Money is in today's dollars and before tax.</summary>
internal sealed class RetirementPlan : IOwned
{
    public Guid Id { get; init; } = Guid.NewGuid();

    public string UserId { get; set; } = "";

    public int BirthYear { get; set; }

    public int RetireAge { get; set; }

    /// <summary>The age the money has to last until.</summary>
    public int PlanToAge { get; set; }

    public decimal YearlySpending { get; set; }

    /// <summary>CPP, OAS and any workplace pension.</summary>
    public decimal YearlyBenefits { get; set; }

    public int BenefitsFromAge { get; set; }

    /// <summary>Null means the transfers already scheduled into retirement accounts.</summary>
    public decimal? MonthlyContribution { get; set; }

    public decimal ReturnPercent { get; set; }

    public decimal InflationPercent { get; set; }
}
