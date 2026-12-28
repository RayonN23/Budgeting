namespace Budgeting.Api.Auth;

internal sealed record Credentials
{
    public required string Email { get; init; }

    public required string Password { get; init; }
}
