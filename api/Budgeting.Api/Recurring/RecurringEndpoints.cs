using Budgeting.Api.Common;
using Budgeting.Api.Ledgers;
using Microsoft.EntityFrameworkCore;

namespace Budgeting.Api.Recurring;

internal static class RecurringEndpoints
{
    private const int LongestHistoryInYears = 2;

    public static void MapRecurring(this IEndpointRouteBuilder api)
    {
        ArgumentNullException.ThrowIfNull(api);
        RouteGroupBuilder recurring = api.MapGroup("/recurring");
        recurring.MapGet("", ListAsync);
        recurring.MapPost("", AddAsync);
        recurring.MapPut(OwnedEndpoints.ById, ChangeAsync);
        recurring.MapDeleteMine<RecurringItem>();
    }

    private static async Task<IEnumerable<RecurringView>> ListAsync(Ledger ledger)
    {
        List<RecurringItem> items = await ledger.Mine<RecurringItem>().AsNoTracking().ToListAsync();
        return items.Select(RecurringView.Of)
            .OrderBy(view => view.NextDate ?? DateOnly.MaxValue)
            .ThenBy(view => view.Name, StringComparer.CurrentCultureIgnoreCase);
    }

    /// <summary>A next date in the past is allowed: the dates since then are recorded as transactions.</summary>
    private static async Task<IResult> AddAsync(
        RecurringInput input, Ledger ledger, UserCalendar calendar, DueItemRecorder recorder)
    {
        FieldErrors errors = (await input.CheckAsync(ledger, calendar.Today))
            .Require(input.NextDate >= calendar.Today.AddYears(-LongestHistoryInYears), nameof(input.NextDate),
                $"Use a date from the last {LongestHistoryInYears} years");
        if (errors.Any)
        {
            return errors.ToResult();
        }
        RecurringItem item = ledger.Add(new RecurringItem { RecordedThrough = input.NextDate.AddDays(-1) });
        input.ApplyScheduleTo(item);
        input.ApplyDetailsTo(item);
        await ledger.SaveAsync();
        await recorder.RecordAsync();
        return Results.Ok(RecurringView.Of(item));
    }

    private static async Task<IResult> ChangeAsync(
        Guid id, RecurringInput input, Ledger ledger, UserCalendar calendar)
    {
        RecurringItem? item = await ledger.FindAsync<RecurringItem>(id);
        if (item is null)
        {
            return Results.NotFound();
        }
        bool isNewSchedule = input.ChangesScheduleOf(item);
        FieldErrors errors = (await input.CheckAsync(ledger, calendar.Today))
            .Require(!isNewSchedule || input.NextDate > item.RecordedThrough, nameof(input.NextDate),
                "Choose a later date. Earlier ones are already in Transactions");
        if (errors.Any)
        {
            return errors.ToResult();
        }
        if (isNewSchedule)
        {
            input.ApplyScheduleTo(item);
        }
        input.ApplyDetailsTo(item);
        await ledger.SaveAsync();
        return Results.Ok(RecurringView.Of(item));
    }
}
