using Budgeting.Api.Categories;
using Budgeting.Api.Ledgers;
using Microsoft.EntityFrameworkCore;

namespace Budgeting.Api.Overviews;

internal static class OverviewEndpoints
{
    public static void MapOverview(this IEndpointRouteBuilder api)
    {
        ArgumentNullException.ThrowIfNull(api);
        api.MapGet("/overview", ReadAsync);
    }

    private static async Task<OverviewView> ReadAsync(Ledger ledger, UserCalendar calendar)
    {
        Book book = await ledger.OpenBookAsync();
        List<CategoryLimit> limits = await ledger.Mine<CategoryLimit>().AsNoTracking().ToListAsync();
        return new OverviewBuilder(book, limits, calendar.Today).Build();
    }
}
