namespace Budgeting.Api.Overviews;

/// <summary>Limit is null for a category the user hasn't set one for.</summary>
internal sealed record CategorySpending(string Category, decimal Spent, decimal? Limit);
