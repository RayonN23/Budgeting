using Budgeting.Api.Common;

namespace Budgeting.Api.Categories;

internal sealed class CategoryLimit : IOwned
{
    public Guid Id { get; init; } = Guid.NewGuid();

    public string UserId { get; set; } = "";

    public string Category { get; init; } = "";

    public decimal MonthlyLimit { get; set; }
}
