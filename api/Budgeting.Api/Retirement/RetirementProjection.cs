namespace Budgeting.Api.Retirement;

internal sealed record RetirementProjection
{
    public required decimal AtRetirement { get; init; }

    /// <summary>What retirement has to start with for the money to last.</summary>
    public required decimal Needed { get; init; }

    /// <summary>The monthly saving that reaches what is needed. Null once there are no working years left.</summary>
    public required decimal? ContributionNeeded { get; init; }

    /// <summary>Null when the money lasts as long as planned.</summary>
    public required int? RunsOutAtAge { get; init; }

    public required IReadOnlyList<RetirementPoint> Points { get; init; }
}
