namespace Budgeting.Api.Statements;

/// <summary>
/// One finished transaction from a bank file. The amount has the sign the bank gave it, which differs from
/// bank to bank. The source account is null when the file doesn't name one.
/// </summary>
internal sealed record StatementLine(DateOnly Date, string Description, decimal Amount, string? SourceAccount);
