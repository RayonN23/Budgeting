using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using SignInResult = Microsoft.AspNetCore.Identity.SignInResult;

namespace Budgeting.Api.Auth;

internal static class AuthEndpoints
{
    private const string WrongCredentials = "That email and password do not match.";
    private const string TooManyTries = "Too many tries. Wait five minutes and sign in again.";

    public static void MapAuth(this IEndpointRouteBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);
        RouteGroupBuilder auth = app.MapGroup("/api/auth");
        auth.MapPost("/register", RegisterAsync);
        auth.MapPost("/login", SignInAsync);
        auth.MapPost("/logout", SignOutAsync);
        auth.MapGet("/me", Me).RequireAuthorization();
    }

    private static async Task<IResult> RegisterAsync(
        Credentials credentials, UserManager<IdentityUser> users, SignInManager<IdentityUser> signIn)
    {
        string email = credentials.Email.Trim();
        var user = new IdentityUser { UserName = email, Email = email };
        IdentityResult result = await users.CreateAsync(user, credentials.Password);
        if (!result.Succeeded)
        {
            return Results.ValidationProblem(MessagesByField(result));
        }
        await signIn.SignInAsync(user, isPersistent: true);
        return Results.Ok(new SignedInUser(email));
    }

    private static async Task<IResult> SignInAsync(Credentials credentials, SignInManager<IdentityUser> signIn)
    {
        string email = credentials.Email.Trim();
        SignInResult result = await signIn.PasswordSignInAsync(
            email, credentials.Password, isPersistent: true, lockoutOnFailure: true);
        if (result.Succeeded)
        {
            return Results.Ok(new SignedInUser(email));
        }
        return Results.Problem(
            statusCode: StatusCodes.Status401Unauthorized,
            title: result.IsLockedOut ? TooManyTries : WrongCredentials);
    }

    private static async Task<IResult> SignOutAsync(SignInManager<IdentityUser> signIn)
    {
        await signIn.SignOutAsync();
        return Results.NoContent();
    }

    private static SignedInUser Me(ClaimsPrincipal user) => new(user.Identity?.Name ?? "");

    // The user name is the email, so Identity reports every email problem a second time as a user name problem.
    private static Dictionary<string, string[]> MessagesByField(IdentityResult result) => result.Errors
        .Where(error => !error.Code.Contains(nameof(IdentityUser.UserName), StringComparison.Ordinal))
        .GroupBy(error => error.Code.StartsWith("Password", StringComparison.Ordinal) ? "password" : "email")
        .ToDictionary(group => group.Key, group => group.Select(error => error.Description).ToArray());
}
