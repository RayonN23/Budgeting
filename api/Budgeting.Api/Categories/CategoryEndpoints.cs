using Budgeting.Api.Common;
using Budgeting.Api.Ledgers;
using Budgeting.Api.Transactions;
using Microsoft.EntityFrameworkCore;

namespace Budgeting.Api.Categories;

internal static class CategoryEndpoints
{
    private const string LimitByCategory = "/limits/{category}";

    public static void MapCategories(this IEndpointRouteBuilder api)
    {
        ArgumentNullException.ThrowIfNull(api);
        api.MapGet("/categories", () => new CategoryLists(CategoryNames.Expense, CategoryNames.Income));
        api.MapPut(LimitByCategory, SetLimitAsync);
        api.MapDelete(LimitByCategory, RemoveLimitAsync);
    }

    private static async Task<IResult> SetLimitAsync(string category, LimitInput input, Ledger ledger)
    {
        FieldErrors errors = new FieldErrors()
            .RequireAboveZero(input.MonthlyLimit, nameof(input.MonthlyLimit))
            .Require(CategoryNames.Fits(category, EntryKind.Expense), nameof(category), "Choose a category");
        if (errors.Any)
        {
            return errors.ToResult();
        }
        CategoryLimit limit = await ledger.Mine<CategoryLimit>().FirstOrDefaultAsync(row => row.Category == category)
            ?? ledger.Add(new CategoryLimit { Category = category });
        limit.MonthlyLimit = Money.Round(input.MonthlyLimit);
        await ledger.SaveAsync();
        return Results.NoContent();
    }

    private static async Task<IResult> RemoveLimitAsync(string category, Ledger ledger)
    {
        await ledger.Mine<CategoryLimit>().Where(limit => limit.Category == category).ExecuteDeleteAsync();
        return Results.NoContent();
    }
}
