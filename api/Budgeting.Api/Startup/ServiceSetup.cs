using System.Text.Json;
using System.Text.Json.Serialization;
using Budgeting.Api.Auth;
using Budgeting.Api.Data;
using Budgeting.Api.Ledgers;
using Budgeting.Api.Recurring;
using Microsoft.EntityFrameworkCore;

namespace Budgeting.Api.Startup;

internal static class ServiceSetup
{
    private const string Database = "Budgeting";

    public static void AddBudgeting(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);
        services.AddDbContext<AppDb>(options => options.UseSqlite(configuration.GetConnectionString(Database)));
        services.AddHttpContextAccessor();
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<UserCalendar>();
        services.AddScoped<Ledger>();
        services.AddScoped<DueItemRecorder>();
        services.AddProblemDetails();
        // Development would otherwise throw on a malformed request instead of answering 400 like production.
        services.Configure<RouteHandlerOptions>(options => options.ThrowOnBadRequest = false);
        services.ConfigureHttpJsonOptions(options => SetUpJson(options.SerializerOptions));
        services.AddSignIn();
    }

    private static void SetUpJson(JsonSerializerOptions options)
    {
        options.RespectNullableAnnotations = true;
        options.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, allowIntegerValues: false));
    }
}
