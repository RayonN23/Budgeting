namespace Budgeting.Api.Statements;

internal sealed record PreviewView
{
    /// <summary>Every account the file names. One RBC file can hold several.</summary>
    public required IReadOnlyList<string> SourceAccounts { get; init; }

    public required string? SourceAccount { get; init; }

    public required int Skipped { get; init; }

    public required IReadOnlyList<PreviewRow> Rows { get; init; }
}
