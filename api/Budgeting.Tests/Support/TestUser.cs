using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json.Nodes;

namespace Budgeting.Tests.Support;

/// <summary>Someone using the app in a browser, with shortcuts for the data most tests start from.</summary>
internal sealed class TestUser
{
    public const string Password = "a long enough password";

    private const string SignInCookie = "budgeting=";

    private readonly HttpClient _browser;

    private TestUser(HttpClient browser)
    {
        _browser = browser;
    }

    public static async Task<TestUser> RegisterAsync(ApiFactory api, string email = "r@example.com")
    {
        TestUser user = SignedOut(api);
        await user.PostAsync("/api/auth/register", new { email, password = Password });
        return user;
    }

    public static TestUser SignedOut(ApiFactory api) => new(api.NewBrowser());

    public void SetTimeZone(string name)
    {
        _browser.DefaultRequestHeaders.Remove("X-Time-Zone");
        _browser.DefaultRequestHeaders.Add("X-Time-Zone", name);
    }

    public async Task<HttpResponseMessage> SendAsync(HttpMethod method, string path, object? body = null)
    {
        using var request = new HttpRequestMessage(method, path);
        request.Content = body is null ? null : JsonContent.Create(body);
        HttpResponseMessage response = await _browser.SendAsync(request);
        KeepSignInCookie(response);
        return response;
    }

    /// <summary>Posts text as it is, for requests that no form would send.</summary>
    public Task<HttpResponseMessage> SendTextAsync(string path, string body) =>
        _browser.PostAsync(new Uri(path, UriKind.Relative), new StringContent(body, Encoding.UTF8, "application/json"));

    public Task<JsonNode> GetAsync(string path) => ReadAsync(HttpMethod.Get, path, null);

    public Task<JsonNode> PostAsync(string path, object body) => ReadAsync(HttpMethod.Post, path, body);

    public Task<JsonNode> PutAsync(string path, object body) => ReadAsync(HttpMethod.Put, path, body);

    public async Task DeleteAsync(string path) =>
        Assert.Equal(HttpStatusCode.NoContent, (await SendAsync(HttpMethod.Delete, path)).StatusCode);

    /// <summary>Sends something that has to be refused, and returns the message shown for each field.</summary>
    public async Task<JsonObject> RefusedAsync(HttpMethod method, string path, object body)
    {
        HttpResponseMessage response = await SendAsync(method, path, body);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        JsonNode? problem = await response.Content.ReadFromJsonAsync<JsonNode>();
        return problem!["errors"]!.AsObject();
    }

    public async Task<string> AddAccountAsync(string name, string kind, decimal balance, bool forRetirement = false) =>
        (await PostAsync("/api/accounts", new { name, kind, balance, forRetirement })).Text("id");

    public async Task<decimal> BalanceOfAsync(string accountId) =>
        (await GetAsync("/api/accounts")).AsArray().Single(account => account!.Text("id") == accountId)!.Number("balance");

    public async Task<string> SpendAsync(string accountId, decimal amount, string date, string category = "Groceries") =>
        (await PostAsync("/api/transactions", new { date, description = "Shop", amount, kind = "expense", category, accountId }))
            .Text("id");

    public Task<JsonNode> MoveAsync(string? fromId, string? toId, decimal amount, string date) =>
        PostAsync("/api/transactions",
            new { date, description = "Move", amount, kind = "transfer", accountId = fromId, toAccountId = toId });

    private async Task<JsonNode> ReadAsync(HttpMethod method, string path, object? body)
    {
        HttpResponseMessage response = await SendAsync(method, path, body);
        string text = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, $"{method} {path} answered {(int)response.StatusCode}: {text}");
        return text.Length == 0 ? new JsonObject() : JsonNode.Parse(text)!;
    }

    private void KeepSignInCookie(HttpResponseMessage response)
    {
        if (!response.Headers.TryGetValues("Set-Cookie", out IEnumerable<string>? cookies))
        {
            return;
        }
        string? cookie = cookies.FirstOrDefault(value => value.StartsWith(SignInCookie, StringComparison.Ordinal));
        if (cookie is not null)
        {
            _browser.DefaultRequestHeaders.Remove("Cookie");
            _browser.DefaultRequestHeaders.Add("Cookie", cookie.Split(';')[0]);
        }
    }
}
