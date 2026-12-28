using Budgeting.Api.Accounts;
using Budgeting.Api.Common;
using Budgeting.Api.Ledgers;
using Budgeting.Api.Transactions;
using Microsoft.EntityFrameworkCore;

namespace Budgeting.Api.Statements;

internal static class ImportEndpoints
{
    public static void MapImport(this IEndpointRouteBuilder api)
    {
        ArgumentNullException.ThrowIfNull(api);
        RouteGroupBuilder import = api.MapGroup("/import");
        import.MapPost("/preview", PreviewAsync);
        import.MapPost("", SaveAsync);
    }

    private static async Task<IResult> PreviewAsync(PreviewInput input, Ledger ledger)
    {
        Account? account = await ledger.FindAsync<Account>(input.AccountId);
        if (account is null)
        {
            return Results.NotFound();
        }
        StatementFile file;
        try
        {
            file = StatementReader.Read(input.Csv);
        }
        catch (FormatException e)
        {
            return CsvProblem(e.Message);
        }
        List<Transaction> entries = await ledger.Mine<Transaction>().AsNoTracking().ToListAsync();
        return Preview(file, input, new ImportPreviewer(account, entries));
    }

    private static IResult Preview(StatementFile file, PreviewInput input, ImportPreviewer previewer)
    {
        List<string> sources = [.. file.Lines.Select(line => line.SourceAccount).OfType<string>().Distinct()];
        string? source = sources.Find(name => name == input.SourceAccount) ?? sources.FirstOrDefault();
        List<StatementLine> lines = [.. file.Lines.Where(line => line.SourceAccount == source)];
        if (lines.Count == 0)
        {
            return CsvProblem("No transactions were found in this file");
        }
        if (lines.Count > ImportInput.MostRows)
        {
            return CsvProblem($"This file has {lines.Count} rows. Export {ImportInput.MostRows} or fewer at a time");
        }
        return Results.Ok(new PreviewView
        {
            SourceAccounts = sources,
            SourceAccount = source,
            Skipped = file.Skipped,
            Rows = previewer.Preview(lines, input.FlipSign),
        });
    }

    private static async Task<IResult> SaveAsync(ImportInput input, Ledger ledger, UserCalendar calendar)
    {
        FieldErrors errors = input.Check(calendar.Today)
            .Require(await ledger.OwnsAccountsAsync(input.AccountId), nameof(input.AccountId), "That account does not exist");
        if (errors.Any)
        {
            return errors.ToResult();
        }
        List<string?> known = await ledger.Mine<Transaction>().Where(entry => entry.ImportKey != null)
            .Select(entry => entry.ImportKey)
            .ToListAsync();
        List<ImportRow> newRows = [.. input.Rows.ExceptBy(known, row => row.Key)];
        newRows.ForEach(row => ledger.Add(row.EntryFor(input.AccountId, calendar.UtcNow)));
        await ledger.SaveAsync();
        return Results.Ok(new ImportResult(newRows.Count, input.Rows.Count - newRows.Count));
    }

    private static IResult CsvProblem(string message) =>
        new FieldErrors().Require(false, nameof(PreviewInput.Csv), message).ToResult();
}
