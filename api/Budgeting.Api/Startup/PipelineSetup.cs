using Budgeting.Api.Accounts;
using Budgeting.Api.Auth;
using Budgeting.Api.Categories;
using Budgeting.Api.Data;
using Budgeting.Api.Goals;
using Budgeting.Api.Investments;
using Budgeting.Api.Overviews;
using Budgeting.Api.Recurring;
using Budgeting.Api.Retirement;
using Budgeting.Api.Statements;
using Budgeting.Api.Transactions;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.EntityFrameworkCore;

namespace Budgeting.Api.Startup;

internal static class PipelineSetup
{
    private const string HomePage = "index.html";

    // Scripts and styles load only from this site and never inline, so text from a bank file can't run as code.
    // The web app has to keep its styles in stylesheet files for this to hold.
    private const string ContentPolicy =
        $"default-src 'self'; style-src 'self' {FormStyle}; img-src 'self' data:; base-uri 'self'; "
        + "form-action 'self'; frame-ancestors 'none'";

    // Angular's forms add one small style of their own to the page, and the hash lets in that exact text only.
    // If an update of Angular changes the text, the browser's console names the new hash.
    private const string FormStyle = "'sha256-WR6b/IcKJ0cKV3rK53p2NO7b74ZXq/Y5Mbx+7Mio7w4='";

    // The page names the current script files. A browser that keeps an old copy would ask for files an update removed.
    private static readonly StaticFileOptions WebFiles = new() { OnPrepareResponse = CheckPagesForUpdates };

    public static async Task MigrateDatabaseAsync(this WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);
        await using AsyncServiceScope scope = app.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<AppDb>().Database.MigrateAsync();
    }

    public static void UseBudgeting(this WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);
        app.UseExceptionHandler();
        app.UseStatusCodePages();
        app.Use(AddSecurityHeaders);
        app.UseDefaultFiles();
        app.UseStaticFiles(WebFiles);
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapAuth();
        MapApi(app);
        // Without this, a wrong API address would answer with the home page.
        app.Map("/api/{**rest}", UnknownAddress);
        app.MapFallbackToFile(HomePage, WebFiles);
    }

    private static void MapApi(WebApplication app)
    {
        RouteGroupBuilder api = app.MapGroup("/api").RequireAuthorization();
        api.AddEndpointFilter(RecordDueItemsFirstAsync);
        api.MapOverview();
        api.MapAccounts();
        api.MapCategories();
        api.MapTransactions();
        api.MapRecurring();
        api.MapGoals();
        api.MapHoldings();
        api.MapRetirement();
        api.MapImport();
    }

    private static IResult UnknownAddress(string? rest) =>
        Results.Problem(statusCode: StatusCodes.Status404NotFound, title: $"There is nothing at /api/{rest}");

    private static async ValueTask<object?> RecordDueItemsFirstAsync(
        EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        await context.HttpContext.RequestServices.GetRequiredService<DueItemRecorder>().RecordAsync();
        return await next(context);
    }

    private static Task AddSecurityHeaders(HttpContext context, RequestDelegate next)
    {
        context.Response.Headers.ContentSecurityPolicy = ContentPolicy;
        context.Response.Headers.XContentTypeOptions = "nosniff";
        return next(context);
    }

    private static void CheckPagesForUpdates(StaticFileResponseContext context)
    {
        if (context.File.Name == HomePage)
        {
            context.Context.Response.Headers.CacheControl = "no-cache";
        }
    }
}
