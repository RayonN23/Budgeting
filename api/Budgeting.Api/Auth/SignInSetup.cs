using Budgeting.Api.Data;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;

namespace Budgeting.Api.Auth;

internal static class SignInSetup
{
    private const int DaysSignedIn = 14;
    private const int ShortestPassword = 12;

    public static void AddSignIn(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.AddAuthentication(IdentityConstants.ApplicationScheme)
            .AddCookie(IdentityConstants.ApplicationScheme, SetUpCookie);
        services.AddAuthorization();
        services.AddIdentityCore<IdentityUser>(SetUpAccounts)
            .AddEntityFrameworkStores<AppDb>()
            .AddSignInManager();
    }

    private static void SetUpCookie(CookieAuthenticationOptions options)
    {
        options.Cookie.Name = "budgeting";
        options.Cookie.HttpOnly = true;
        // The browser never sends a strict cookie along from another site, so no other site can act as the user.
        options.Cookie.SameSite = SameSiteMode.Strict;
        options.ExpireTimeSpan = TimeSpan.FromDays(DaysSignedIn);
        options.Events.OnValidatePrincipal = SecurityStampValidator.ValidatePrincipalAsync;
        // The app shows its own sign-in page, so it needs a status code instead of a redirect.
        options.Events.OnRedirectToLogin = context => AnswerWith(context, StatusCodes.Status401Unauthorized);
        options.Events.OnRedirectToAccessDenied = context => AnswerWith(context, StatusCodes.Status403Forbidden);
    }

    private static Task AnswerWith(RedirectContext<CookieAuthenticationOptions> context, int statusCode)
    {
        context.Response.StatusCode = statusCode;
        return Task.CompletedTask;
    }

    private static void SetUpAccounts(IdentityOptions options)
    {
        // The user name is the email. The default list of allowed characters rejects addresses like o'neil@.
        options.User.AllowedUserNameCharacters = "";
        options.User.RequireUniqueEmail = true;
        // A long password is stronger than a short one with a symbol in it, and easier to remember.
        options.Password.RequiredLength = ShortestPassword;
        options.Password.RequireDigit = false;
        options.Password.RequireLowercase = false;
        options.Password.RequireUppercase = false;
        options.Password.RequireNonAlphanumeric = false;
    }
}
