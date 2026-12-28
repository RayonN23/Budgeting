using System.Net;
using Budgeting.Tests.Support;

namespace Budgeting.Tests.Startup;

public sealed class PipelineTests : IDisposable
{
    private readonly ApiFactory _api = new();

    public void Dispose() => _api.Dispose();

    [Theory]
    [InlineData("/api/nothing-here")]
    [InlineData("/api/accounts/not-an-id")]
    public async Task AWrongApiAddressIsNotAnsweredWithTheHomePage(string path)
    {
        TestUser user = await TestUser.RegisterAsync(_api);

        HttpResponseMessage response = await user.SendAsync(HttpMethod.Get, path);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task EveryAnswerStopsScriptsFromOtherPlaces()
    {
        HttpResponseMessage response = await TestUser.SignedOut(_api).SendAsync(HttpMethod.Get, "/api/auth/me");

        string policy = Assert.Single(response.Headers.GetValues("Content-Security-Policy"));
        Assert.StartsWith("default-src 'self';", policy, StringComparison.Ordinal);
        Assert.DoesNotContain("unsafe", policy, StringComparison.Ordinal);
        Assert.Equal("nosniff", Assert.Single(response.Headers.GetValues("X-Content-Type-Options")));
    }
}
