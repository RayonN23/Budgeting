namespace Budgeting.Api.Overviews;

/// <summary>Saved is the net amount moved into savings and investments, so it can be below zero.</summary>
internal sealed record MonthTotals(decimal Income, decimal Spent, decimal Saved);
