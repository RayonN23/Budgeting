namespace Budgeting.Api.Retirement;

internal sealed record RetirementView
{
    /// <summary>Null until the user fills in the form for the first time.</summary>
    public required RetirementPlanInput? Plan { get; init; }

    public required RetirementProjection? Projection { get; init; }

    public required int CurrentYear { get; init; }

    public required decimal Saved { get; init; }

    public required int AccountCount { get; init; }

    public required decimal ScheduledPerMonth { get; init; }
}
