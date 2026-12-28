namespace Budgeting.Api.Statements;

/// <summary>
/// Skipped counts the rows that were left out: pending, cancelled, in another currency, or without a date
/// or an amount.
/// </summary>
internal sealed record StatementFile(IReadOnlyList<StatementLine> Lines, int Skipped);
