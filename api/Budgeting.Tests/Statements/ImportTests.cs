using System.Net;
using System.Text.Json.Nodes;
using Budgeting.Tests.Support;

namespace Budgeting.Tests.Statements;

public sealed class ImportTests : IDisposable
{
    private const string Import = "/api/import";
    private const string Preview = "/api/import/preview";
    private const string Transactions = "/api/transactions";

    private const string BankFile = """
        Date,Description,Amount
        2026-03-09,FARM BOY #12,-42.10
        2026-03-08,TIM HORTONS,-2.15
        2026-03-08,TIM HORTONS,-2.15
        2026-03-06,PAYROLL ACME,2500.00
        2026-03-05,ONLINE BANKING TRANSFER,300.00
        """;

    private readonly ApiFactory _api = new();

    public void Dispose() => _api.Dispose();

    [Fact]
    public async Task ImportingTheSameFileTwiceAddsNothingTheSecondTime()
    {
        TestUser user = await TestUser.RegisterAsync(_api);
        string chequing = await user.AddAccountAsync("Everyday", "chequing", 1000);

        JsonNode first = await ImportAsync(user, chequing, BankFile);
        JsonNode preview = await PreviewAsync(user, chequing, BankFile);
        JsonNode second = await ImportAsync(user, chequing, BankFile);

        Assert.Equal((5m, 0m), (first.Number("added"), first.Number("alreadyThere")));
        Assert.All(preview["rows"]!.AsArray(), row => Assert.Equal("imported", row!.Text("status")));
        Assert.Equal((0m, 5m), (second.Number("added"), second.Number("alreadyThere")));
        Assert.Equal(5, (await user.GetAsync(Transactions)).AsArray().Count);
    }

    [Fact]
    public async Task AThirdCoffeeInALaterFileIsNew()
    {
        TestUser user = await TestUser.RegisterAsync(_api);
        string chequing = await user.AddAccountAsync("Everyday", "chequing", 1000);
        await ImportAsync(user, chequing, BankFile);

        JsonNode later = await ImportAsync(user, chequing, BankFile + "\n2026-03-08,TIM HORTONS,-2.15");

        Assert.Equal((1m, 5m), (later.Number("added"), later.Number("alreadyThere")));
    }

    [Fact]
    public async Task ATransferInIsRecordedAsReachingTheAccount()
    {
        TestUser user = await TestUser.RegisterAsync(_api);
        string chequing = await user.AddAccountAsync("Everyday", "chequing", 1000);

        await ImportAsync(user, chequing, BankFile);

        JsonNode transfer = (await user.GetAsync(Transactions)).AsArray().Single(entry => entry!.Text("kind") == "transfer")!;
        Assert.Null(transfer["accountId"]);
        Assert.Equal(chequing, transfer.Text("toAccountId"));
        Assert.Equal(300, transfer.Number("amount"));
    }

    [Fact]
    public async Task AnEntryTypedInEarlierExplainsOnlyOneLine()
    {
        TestUser user = await TestUser.RegisterAsync(_api);
        string chequing = await user.AddAccountAsync("Everyday", "chequing", 1000);
        await user.SpendAsync(chequing, 2.15m, "2026-03-07", "Dining");
        await user.SpendAsync(chequing, 42.10m, "2026-03-05");

        JsonNode preview = await PreviewAsync(user, chequing, BankFile);

        // The groceries were typed in four days before the line in the file, which is too far apart.
        Assert.Equal(
            ["new", "maybeRecorded", "new", "new", "new"],
            preview["rows"]!.AsArray().Select(row => row!.Text("status")));
    }

    [Theory]
    [InlineData("50", "-20")]
    [InlineData("-50", "20")]
    public async Task PurchasesOnACardAreMoneyOutWhicheverWayTheFileWritesThem(string purchase, string refund)
    {
        TestUser user = await TestUser.RegisterAsync(_api);
        string card = await user.AddAccountAsync("Amex", "creditCard", 0);
        string csv = $"Date,Description,Amount\n2026-03-09,SHOP,{purchase}\n2026-03-08,CAFE,{purchase}\n2026-03-07,SHOP,{refund}\n";

        JsonNode preview = await PreviewAsync(user, card, csv);
        JsonNode flipped = await PreviewAsync(user, card, csv, flipSign: true);

        Assert.Equal([-50m, -50m, 20m], AmountsIn(preview));
        Assert.Equal([50m, 50m, -20m], AmountsIn(flipped));
    }

    [Fact]
    public async Task ACategoryTheUserChoseIsSuggestedNextTime()
    {
        TestUser user = await TestUser.RegisterAsync(_api);
        string chequing = await user.AddAccountAsync("Everyday", "chequing", 1000);
        JsonNode row = (await PreviewAsync(user, chequing, "Date,Description,Amount\n2026-03-01,Kumon,-90\n"))["rows"]![0]!;
        Assert.Equal("Other", row.Text("category"));
        row["category"] = "Childcare";
        await user.PostAsync(Import, new { accountId = chequing, rows = new[] { row } });

        JsonNode next = await PreviewAsync(user, chequing, "Date,Description,Amount\n2026-03-08,KUMON,-90\n");

        Assert.Equal("Childcare", next["rows"]![0]!.Text("category"));
    }

    [Fact]
    public async Task AFileWithTwoAccountsShowsOneAtATime()
    {
        const string csv = """
            Account Number,Transaction Date,Description 1,CAD$
            111,3/6/2026,PAY,100
            222,3/7/2026,SHOP,-5
            """;
        TestUser user = await TestUser.RegisterAsync(_api);
        string chequing = await user.AddAccountAsync("Everyday", "chequing", 1000);

        JsonNode first = await PreviewAsync(user, chequing, csv);
        JsonNode second = await PreviewAsync(user, chequing, csv, sourceAccount: "222");

        Assert.Equal(["111", "222"], first["sourceAccounts"]!.AsArray().Select(name => name!.GetValue<string>()));
        Assert.Equal(("111", 100m), (first.Text("sourceAccount"), AmountsIn(first).Single()));
        Assert.Equal(("222", -5m), (second.Text("sourceAccount"), AmountsIn(second).Single()));
    }

    [Fact]
    public async Task OlderLinesDoNotChangeABalanceThatAlreadyIncludesThem()
    {
        TestUser user = await TestUser.RegisterAsync(_api);
        string chequing = await user.AddAccountAsync("Everyday", "chequing", 1000);

        await ImportAsync(user, chequing, BankFile);

        Assert.Equal(1000, await user.BalanceOfAsync(chequing));
    }

    [Theory]
    [InlineData("hello")]
    [InlineData("Date,Description,Amount\n")]
    [InlineData("Date,Description,Amount\n2026-03-01,\"Never closed,1\n")]
    public async Task AFileThatCannotBeReadIsExplained(string csv)
    {
        TestUser user = await TestUser.RegisterAsync(_api);
        string accountId = await user.AddAccountAsync("Everyday", "chequing", 1000);

        JsonObject errors = await user.RefusedAsync(HttpMethod.Post, Preview, new { accountId, csv });

        Assert.Equal(["csv"], errors.Select(error => error.Key));
    }

    [Theory]
    [InlineData("2026-03-11", "-5", "Dining")]
    [InlineData("2026-03-01", "-5", "Salary")]
    [InlineData("2026-03-01", "0.001", "Salary")]
    [InlineData("2026-03-01", "-5000000000", "Dining")]
    public async Task ARowThatDoesNotFitIsRefused(string date, string amount, string category)
    {
        TestUser user = await TestUser.RegisterAsync(_api);
        string accountId = await user.AddAccountAsync("Everyday", "chequing", 1000);
        JsonNode row = (await PreviewAsync(user, accountId, "Date,Description,Amount\n2026-03-01,Lunch,-5\n"))["rows"]![0]!;
        row["date"] = date;
        row["amount"] = decimal.Parse(amount, System.Globalization.CultureInfo.InvariantCulture);
        row["category"] = category;

        JsonObject errors = await user.RefusedAsync(HttpMethod.Post, Import, new { accountId, rows = new[] { row } });

        Assert.True(errors.ContainsKey("rows"));
    }

    [Fact]
    public async Task AnotherUsersAccountCannotBeImportedInto()
    {
        TestUser owner = await TestUser.RegisterAsync(_api);
        TestUser other = await TestUser.RegisterAsync(_api, "other@example.com");
        string accountId = await owner.AddAccountAsync("Everyday", "chequing", 1000);
        JsonNode rows = (await PreviewAsync(owner, accountId, BankFile))["rows"]!;

        HttpResponseMessage preview = await other.SendAsync(HttpMethod.Post, Preview, new { accountId, csv = BankFile });
        JsonObject errors = await other.RefusedAsync(HttpMethod.Post, Import, new { accountId, rows });

        Assert.Equal(HttpStatusCode.NotFound, preview.StatusCode);
        Assert.True(errors.ContainsKey("accountId"));
    }

    private static Task<JsonNode> PreviewAsync(
        TestUser user, string accountId, string csv, bool flipSign = false, string? sourceAccount = null) =>
        user.PostAsync(Preview, new { accountId, csv, flipSign, sourceAccount });

    private static async Task<JsonNode> ImportAsync(TestUser user, string accountId, string csv) =>
        await user.PostAsync(Import, new { accountId, rows = (await PreviewAsync(user, accountId, csv))["rows"] });

    private static IEnumerable<decimal> AmountsIn(JsonNode preview) =>
        preview["rows"]!.AsArray().Select(row => row!.Number("amount"));
}
