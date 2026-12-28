namespace Budgeting.Api.Statements;

/// <summary>A statement line as it would be saved. The amount is above zero for money in.</summary>
internal sealed record PreviewRow
{
    public required DateOnly Date { get; init; }

    public required string Description { get; init; }

    public required decimal Amount { get; init; }

    public required string Category { get; init; }

    public required string Key { get; init; }

    public required RowStatus Status { get; init; }
}
