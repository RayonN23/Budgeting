namespace Budgeting.Api.Statements;

internal sealed record PreviewInput
{
    public required Guid AccountId { get; init; }

    public required string Csv { get; init; }

    /// <summary>Which account in the file to show. Null shows the first.</summary>
    public string? SourceAccount { get; init; }

    /// <summary>True when the user says that money in and money out are the wrong way round.</summary>
    public bool FlipSign { get; init; }
}
