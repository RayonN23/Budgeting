namespace Budgeting.Api.Categories;

internal sealed record LimitInput
{
    public required decimal MonthlyLimit { get; init; }
}
