using Budgeting.Api.Common;

namespace Budgeting.Api.Statements;

internal sealed record ImportInput
{
    public const int MostRows = 5000;

    public required Guid AccountId { get; init; }

    public required IReadOnlyList<ImportRow> Rows { get; init; }

    public FieldErrors Check(DateOnly today) => new FieldErrors()
        .Require(Rows.Count > 0, nameof(Rows), "Choose at least one row")
        .Require(Rows.Count <= MostRows, nameof(Rows), $"Import {MostRows} rows or fewer at a time")
        .Require(Rows.All(row => row.IsUsable(today)), nameof(Rows),
            "Every row needs a category that fits it and a date that isn't in the future");
}
