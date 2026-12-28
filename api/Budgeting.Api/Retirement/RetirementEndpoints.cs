using Budgeting.Api.Accounts;
using Budgeting.Api.Common;
using Budgeting.Api.Ledgers;
using Microsoft.EntityFrameworkCore;

namespace Budgeting.Api.Retirement;

internal static class RetirementEndpoints
{
    private const string Route = "/retirement";

    public static void MapRetirement(this IEndpointRouteBuilder api)
    {
        ArgumentNullException.ThrowIfNull(api);
        api.MapGet(Route, ReadAsync);
        api.MapPut(Route, SaveAsync);
    }

    private static async Task<RetirementView> ReadAsync(Ledger ledger, UserCalendar calendar)
    {
        RetirementPlan? plan = await ledger.Mine<RetirementPlan>().AsNoTracking().FirstOrDefaultAsync();
        return ViewOf(plan, await ledger.OpenBookAsync(), calendar.Today);
    }

    private static async Task<IResult> SaveAsync(RetirementPlanInput input, Ledger ledger, UserCalendar calendar)
    {
        FieldErrors errors = input.Check(calendar.Today.Year);
        if (errors.Any)
        {
            return errors.ToResult();
        }
        RetirementPlan plan = await ledger.Mine<RetirementPlan>().FirstOrDefaultAsync()
            ?? ledger.Add(new RetirementPlan());
        input.ApplyTo(plan);
        await ledger.SaveAsync();
        return Results.Ok(ViewOf(plan, await ledger.OpenBookAsync(), calendar.Today));
    }

    private static RetirementView ViewOf(RetirementPlan? plan, Book book, DateOnly today)
    {
        List<Account> accounts = [.. book.Accounts.Where(account => account.ForRetirement)];
        decimal saved = accounts.Sum(book.BalanceOf);
        decimal scheduled = book.ScheduledPerMonth(accounts.Select(account => account.Id).ToHashSet(), today);
        return new RetirementView
        {
            Plan = plan is null ? null : RetirementPlanInput.Of(plan),
            Projection = plan is null ? null : ProjectionOf(plan, today.Year - plan.BirthYear, saved, scheduled),
            CurrentYear = today.Year,
            Saved = saved,
            AccountCount = accounts.Count,
            ScheduledPerMonth = scheduled,
        };
    }

    private static RetirementProjection ProjectionOf(RetirementPlan plan, int age, decimal saved, decimal scheduled)
    {
        decimal contribution = plan.MonthlyContribution ?? Math.Max(0, scheduled);
        return new RetirementProjector(plan, age).Project(saved, contribution);
    }
}
