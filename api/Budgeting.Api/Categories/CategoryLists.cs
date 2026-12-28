namespace Budgeting.Api.Categories;

internal sealed record CategoryLists(IReadOnlyList<string> Expense, IReadOnlyList<string> Income);
