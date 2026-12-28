using System.Globalization;
using Budgeting.Api.Common;
using Budgeting.Api.Ledgers;
using Microsoft.EntityFrameworkCore;

namespace Budgeting.Api.Transactions;

internal static class TransactionEndpoints
{
    private const string MonthFormat = "yyyy-MM";

    public static void MapTransactions(this IEndpointRouteBuilder api)
    {
        ArgumentNullException.ThrowIfNull(api);
        RouteGroupBuilder transactions = api.MapGroup("/transactions");
        transactions.MapGet("", ListAsync);
        transactions.MapPost("", AddAsync);
        transactions.MapPut(OwnedEndpoints.ById, ChangeAsync);
        transactions.MapDeleteMine<Transaction>();
    }

    /// <summary>One month, newest first. Without a month, the current one.</summary>
    private static async Task<IResult> ListAsync(string? month, Ledger ledger, UserCalendar calendar)
    {
        DateOnly start = calendar.Today.FirstOfMonth();
        if (month is not null
            && !DateOnly.TryParseExact(month, MonthFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out start))
        {
            return new FieldErrors().Require(false, nameof(month), "Write the month like 2026-01").ToResult();
        }
        DateOnly end = start.AddMonths(1);
        List<Transaction> entries = await ledger.Mine<Transaction>().AsNoTracking()
            .Where(entry => entry.Date >= start && entry.Date < end)
            .OrderByDescending(entry => entry.Date)
            .ThenByDescending(entry => entry.CreatedAtUtc)
            .ToListAsync();
        return Results.Ok(entries.Select(TransactionView.Of));
    }

    private static async Task<IResult> AddAsync(TransactionInput input, Ledger ledger, UserCalendar calendar)
    {
        FieldErrors errors = await input.CheckAsync(ledger, calendar.Today);
        if (errors.Any)
        {
            return errors.ToResult();
        }
        Transaction entry = ledger.Add(new Transaction { CreatedAtUtc = calendar.UtcNow });
        return await SaveAsync(entry, input, ledger);
    }

    private static async Task<IResult> ChangeAsync(
        Guid id, TransactionInput input, Ledger ledger, UserCalendar calendar)
    {
        Transaction? entry = await ledger.FindAsync<Transaction>(id);
        if (entry is null)
        {
            return Results.NotFound();
        }
        FieldErrors errors = await input.CheckAsync(ledger, calendar.Today);
        return errors.Any ? errors.ToResult() : await SaveAsync(entry, input, ledger);
    }

    private static async Task<IResult> SaveAsync(Transaction entry, TransactionInput input, Ledger ledger)
    {
        input.ApplyTo(entry);
        await ledger.SaveAsync();
        return Results.Ok(TransactionView.Of(entry));
    }
}
