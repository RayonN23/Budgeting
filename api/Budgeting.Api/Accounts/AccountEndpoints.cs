using Budgeting.Api.Common;
using Budgeting.Api.Goals;
using Budgeting.Api.Investments;
using Budgeting.Api.Ledgers;
using Budgeting.Api.Recurring;
using Budgeting.Api.Transactions;
using Microsoft.EntityFrameworkCore;

namespace Budgeting.Api.Accounts;

internal static class AccountEndpoints
{
    private const string InUse =
        "This account still has transactions, scheduled items, investments, or a goal. Move or delete those first.";

    public static void MapAccounts(this IEndpointRouteBuilder api)
    {
        ArgumentNullException.ThrowIfNull(api);
        RouteGroupBuilder accounts = api.MapGroup("/accounts");
        accounts.MapGet("", ListAsync);
        accounts.MapPost("", AddAsync);
        accounts.MapPut(OwnedEndpoints.ById, ChangeAsync);
        accounts.MapDelete(OwnedEndpoints.ById, DeleteAsync);
    }

    private static async Task<IEnumerable<AccountView>> ListAsync(Ledger ledger)
    {
        Book book = await ledger.OpenBookAsync();
        return book.Accounts.Select(account => AccountView.Of(account, book));
    }

    private static async Task<IResult> AddAsync(AccountInput input, Ledger ledger, UserCalendar calendar)
    {
        FieldErrors errors = input.Check();
        if (errors.Any)
        {
            return errors.ToResult();
        }
        Account account = ledger.Add(new Account());
        input.ApplyTo(account);
        account.Confirm(input.Balance, calendar);
        await ledger.SaveAsync();
        return Results.Ok(AccountView.Of(account, await ledger.OpenBookAsync()));
    }

    private static async Task<IResult> ChangeAsync(
        Guid id, AccountInput input, Ledger ledger, UserCalendar calendar)
    {
        Account? account = await ledger.FindAsync<Account>(id);
        if (account is null)
        {
            return Results.NotFound();
        }
        FieldErrors errors = input.Check()
            .Require(await FitsWhatItHoldsAsync(id, input.Kind, ledger), nameof(input.Kind),
                "Remove this account’s investments or goal before changing its type");
        if (errors.Any)
        {
            return errors.ToResult();
        }

        // Renaming an account must not confirm its balance again, or it would lose the entries made since.
        decimal cash = (await ledger.OpenBookAsync()).CashIn(account);
        bool isNewBalance = input.Balance != cash || input.Kind != account.Kind;
        input.ApplyTo(account);
        if (isNewBalance)
        {
            account.Confirm(input.Balance, calendar);
        }
        await ledger.SaveAsync();
        return Results.Ok(AccountView.Of(account, await ledger.OpenBookAsync()));
    }

    private static async Task<IResult> DeleteAsync(Guid id, Ledger ledger)
    {
        if (await IsInUseAsync(id, ledger))
        {
            return Results.Problem(statusCode: StatusCodes.Status409Conflict, title: InUse);
        }
        return await ledger.DeleteAsync<Account>(id) ? Results.NoContent() : Results.NotFound();
    }

    private static async Task<bool> FitsWhatItHoldsAsync(Guid id, AccountKind kind, Ledger ledger)
    {
        bool losesHoldings = kind != AccountKind.Investment
            && await ledger.Mine<Holding>().AnyAsync(holding => holding.AccountId == id);
        bool losesGoal = kind == AccountKind.CreditCard
            && await ledger.Mine<Goal>().AnyAsync(goal => goal.AccountId == id);
        return !losesHoldings && !losesGoal;
    }

    private static async Task<bool> IsInUseAsync(Guid id, Ledger ledger) =>
        await ledger.Mine<Transaction>().AnyAsync(entry => entry.AccountId == id || entry.ToAccountId == id)
        || await ledger.Mine<RecurringItem>().AnyAsync(item => item.AccountId == id || item.ToAccountId == id)
        || await ledger.Mine<Goal>().AnyAsync(goal => goal.AccountId == id)
        || await ledger.Mine<Holding>().AnyAsync(holding => holding.AccountId == id);
}
