using Budgeting.Api.Common;
using Budgeting.Api.Ledgers;
using Microsoft.EntityFrameworkCore;

namespace Budgeting.Api.Investments;

internal static class HoldingEndpoints
{
    public static void MapHoldings(this IEndpointRouteBuilder api)
    {
        ArgumentNullException.ThrowIfNull(api);
        RouteGroupBuilder holdings = api.MapGroup("/holdings");
        holdings.MapGet("", ListAsync);
        holdings.MapPost("", AddAsync);
        holdings.MapPut(OwnedEndpoints.ById, ChangeAsync);
        holdings.MapDeleteMine<Holding>();
    }

    private static async Task<IEnumerable<HoldingView>> ListAsync(Ledger ledger)
    {
        List<Holding> holdings = await ledger.Mine<Holding>().AsNoTracking().ToListAsync();
        return holdings.Select(HoldingView.Of).OrderByDescending(view => view.Value);
    }

    private static async Task<IResult> AddAsync(HoldingInput input, Ledger ledger, UserCalendar calendar)
    {
        FieldErrors errors = await input.CheckAsync(ledger);
        return errors.Any ? errors.ToResult() : await SaveAsync(ledger.Add(new Holding()), input, ledger, calendar);
    }

    private static async Task<IResult> ChangeAsync(
        Guid id, HoldingInput input, Ledger ledger, UserCalendar calendar)
    {
        Holding? holding = await ledger.FindAsync<Holding>(id);
        if (holding is null)
        {
            return Results.NotFound();
        }
        FieldErrors errors = await input.CheckAsync(ledger);
        return errors.Any ? errors.ToResult() : await SaveAsync(holding, input, ledger, calendar);
    }

    private static async Task<IResult> SaveAsync(
        Holding holding, HoldingInput input, Ledger ledger, UserCalendar calendar)
    {
        input.ApplyTo(holding, calendar.Today);
        await ledger.SaveAsync();
        return Results.Ok(HoldingView.Of(holding));
    }
}
