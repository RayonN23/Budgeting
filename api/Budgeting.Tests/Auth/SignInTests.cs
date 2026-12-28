using System.Net;
using System.Text.Json.Nodes;
using Budgeting.Tests.Support;

namespace Budgeting.Tests.Auth;

public sealed class SignInTests : IDisposable
{
    private const string Email = "r@example.com";
    private const string Login = "/api/auth/login";
    private const string Register = "/api/auth/register";

    private readonly ApiFactory _api = new();

    public void Dispose() => _api.Dispose();

    [Fact]
    public async Task RegisteringSignsTheUserIn()
    {
        TestUser user = await TestUser.RegisterAsync(_api);

        Assert.Equal(Email, (await user.GetAsync("/api/auth/me")).Text("email"));
    }

    [Fact]
    public async Task SigningOutEndsTheSession()
    {
        TestUser user = await TestUser.RegisterAsync(_api);

        await user.PostAsync("/api/auth/logout", new { });

        Assert.Equal(HttpStatusCode.Unauthorized, (await user.SendAsync(HttpMethod.Get, "/api/auth/me")).StatusCode);
    }

    [Theory]
    [InlineData("/api/overview")]
    [InlineData("/api/accounts")]
    [InlineData("/api/transactions")]
    [InlineData("/api/recurring")]
    [InlineData("/api/goals")]
    [InlineData("/api/holdings")]
    [InlineData("/api/retirement")]
    [InlineData("/api/categories")]
    public async Task NothingIsReadableWithoutSigningIn(string path) =>
        Assert.Equal(HttpStatusCode.Unauthorized, (await TestUser.SignedOut(_api).SendAsync(HttpMethod.Get, path)).StatusCode);

    [Fact]
    public async Task FiveWrongPasswordsLockTheAccountEvenForTheRightOne()
    {
        await TestUser.RegisterAsync(_api);
        var visitor = TestUser.SignedOut(_api);
        for (int attempt = 0; attempt < 5; attempt++)
        {
            await visitor.SendAsync(HttpMethod.Post, Login, new { email = Email, password = "a wrong password" });
        }

        HttpResponseMessage response = await visitor.SendAsync(
            HttpMethod.Post, Login, new { email = Email, password = TestUser.Password });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Contains("Too many tries", await response.Content.ReadAsStringAsync(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task AWrongPasswordAndAnUnknownEmailGetTheSameAnswer()
    {
        await TestUser.RegisterAsync(_api);
        var visitor = TestUser.SignedOut(_api);

        string wrongPassword = await TitleOfFailedLoginAsync(visitor, Email);
        string unknownEmail = await TitleOfFailedLoginAsync(visitor, "nobody@example.com");

        Assert.Equal(wrongPassword, unknownEmail);
    }

    [Fact]
    public async Task AnEmailWithAnApostropheIsAccepted()
    {
        TestUser user = await TestUser.RegisterAsync(_api, "o'neil@example.com");

        Assert.Equal("o'neil@example.com", (await user.GetAsync("/api/auth/me")).Text("email"));
    }

    [Theory]
    [InlineData(Email, "too short", "password")]
    [InlineData("not an email", TestUser.Password, "email")]
    [InlineData("taken@example.com", TestUser.Password, "email")]
    [InlineData("", TestUser.Password, "email")]
    public async Task RegisteringExplainsWhatIsWrong(string email, string password, string field)
    {
        await TestUser.RegisterAsync(_api, "taken@example.com");

        JsonObject errors = await TestUser.SignedOut(_api).RefusedAsync(HttpMethod.Post, Register, new { email, password });

        Assert.Equal([field], errors.Select(error => error.Key));
    }

    private static async Task<string> TitleOfFailedLoginAsync(TestUser visitor, string email)
    {
        HttpResponseMessage response = await visitor.SendAsync(
            HttpMethod.Post, Login, new { email, password = "a wrong password" });
        return JsonNode.Parse(await response.Content.ReadAsStringAsync())!.Text("title");
    }
}
