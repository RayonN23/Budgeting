using Budgeting.Api.Common;
using Budgeting.Api.Ledgers;
using Microsoft.EntityFrameworkCore;

namespace Budgeting.Api.Goals;

internal static class GoalEndpoints
{
    public static void MapGoals(this IEndpointRouteBuilder api)
    {
        ArgumentNullException.ThrowIfNull(api);
        RouteGroupBuilder goals = api.MapGroup("/goals");
        goals.MapGet("", ListAsync);
        goals.MapPost("", AddAsync);
        goals.MapPut(OwnedEndpoints.ById, ChangeAsync);
        goals.MapDeleteMine<Goal>();
    }

    private static async Task<IEnumerable<GoalView>> ListAsync(Ledger ledger, UserCalendar calendar)
    {
        Book book = await ledger.OpenBookAsync();
        List<Goal> goals = await ledger.Mine<Goal>().AsNoTracking().ToListAsync();
        return goals.OrderBy(goal => goal.TargetDate ?? DateOnly.MaxValue)
            .ThenBy(goal => goal.Name, StringComparer.CurrentCultureIgnoreCase)
            .Select(goal => GoalView.Of(goal, book, calendar.Today));
    }

    private static async Task<IResult> AddAsync(GoalInput input, Ledger ledger, UserCalendar calendar)
    {
        var goal = new Goal();
        FieldErrors errors = await input.CheckAsync(ledger, goal.Id);
        if (errors.Any)
        {
            return errors.ToResult();
        }
        ledger.Add(goal);
        return await SaveAsync(goal, input, ledger, calendar);
    }

    private static async Task<IResult> ChangeAsync(Guid id, GoalInput input, Ledger ledger, UserCalendar calendar)
    {
        Goal? goal = await ledger.FindAsync<Goal>(id);
        if (goal is null)
        {
            return Results.NotFound();
        }
        FieldErrors errors = await input.CheckAsync(ledger, id);
        return errors.Any ? errors.ToResult() : await SaveAsync(goal, input, ledger, calendar);
    }

    private static async Task<IResult> SaveAsync(Goal goal, GoalInput input, Ledger ledger, UserCalendar calendar)
    {
        input.ApplyTo(goal);
        await ledger.SaveAsync();
        return Results.Ok(GoalView.Of(goal, await ledger.OpenBookAsync(), calendar.Today));
    }
}
