using System.Globalization;
using Budgeting.Api.Statements;

namespace Budgeting.Tests.Statements;

public sealed class StatementReaderTests
{
    [Fact]
    public void ReadsAnRbcFileThatHoldsTwoAccountsAndUsDollars()
    {
        const string csv = """
            "Account Type","Account Number","Transaction Date","Cheque Number","Description 1","Description 2","CAD$","USD$"
            Chequing,01234-5678901,3/6/2026,,"PAYROLL DEPOSIT","ACME INC",2500.00,,
            Chequing,01234-5678901,3/9/2026,,"HYDRO ONE",,-84.12,,
            MasterCard,5400123412341234,3/7/2026,,"LOBLAWS 1029",,-61.40,,
            Chequing,01234-5678901,3/9/2026,,"US TRANSFER",,,-20.00,
            """;

        StatementFile file = StatementReader.Read(csv);

        Assert.Equal(1, file.Skipped);
        Assert.Equal(
            [
                Line("2026-03-06", "PAYROLL DEPOSIT ACME INC", 2500.00m, "01234-5678901"),
                Line("2026-03-09", "HYDRO ONE", -84.12m, "01234-5678901"),
                Line("2026-03-07", "LOBLAWS 1029", -61.40m, "5400123412341234"),
            ],
            file.Lines);
    }

    [Fact]
    public void ReadsAnAmexFileWithMonthNames()
    {
        const string csv = """
            Date,Date Processed,Description,Cardmember,Amount
            28 Sept. 2025,29 Sept. 2025,"UBER *EATS, TORONTO",R EXAMPLE,$31.90
            02 May 2025,03 May 2025,PAYMENT RECEIVED - THANK YOU,R EXAMPLE,"-$1,204.55"
            """;

        Assert.Equal(
            [
                Line("2025-09-28", "UBER *EATS, TORONTO", 31.90m),
                Line("2025-05-02", "PAYMENT RECEIVED - THANK YOU", -1204.55m),
            ],
            StatementReader.Read(csv).Lines);
    }

    [Fact]
    public void ReadsAWealthsimpleFileAndLeavesOutWhatIsNotFinished()
    {
        const string csv = """
            transaction_date,transaction_time,account_number,account_type,transaction_type,transaction_sub_type,status,payee,payee_email,amount,currency,notes
            2026-03-02,09:14:00,WK1,CASH,INTEREST,INTEREST_PAID,Completed,,,1.27,CAD,
            2026-03-03,10:00:00,WK1,CASH,SPEND,PURCHASE,Completed,Farm Boy,,-42.10,CAD,
            2026-03-04,10:00:00,WK1,CASH,SPEND,PURCHASE,Pending,Presto,,-20.00,CAD,
            2026-03-04,11:00:00,WK1,CASH,SPEND,PURCHASE,Cancelled,Presto,,-20.00,CAD,
            2026-03-05,12:00:00,WK1,CASH,SPEND,PURCHASE,Completed,Kiosk,,-5.00,USD,
            """;

        StatementFile file = StatementReader.Read(csv);

        Assert.Equal(3, file.Skipped);
        Assert.Equal(
            [Line("2026-03-02", "INTEREST PAID", 1.27m, "WK1"), Line("2026-03-03", "Farm Boy", -42.10m, "WK1")],
            file.Lines);
    }

    [Fact]
    public void ReadsSeparateColumnsForMoneyInAndOut()
    {
        const string csv = """
            Date,Description,Debit,Credit
            2026-03-01,Rent,1500.00,
            2026-03-02,Refund,,25.50
            """;

        Assert.Equal([-1500.00m, 25.50m], StatementReader.Read(csv).Lines.Select(line => line.Amount));
    }

    [Fact]
    public void FindsTheHeaderBelowATitle()
    {
        const string csv = "Account activity\nPrepared for,R Example\n\nDate,Description,Amount\n2026-03-01,Rent,-1500\n";

        Assert.Equal([Line("2026-03-01", "Rent", -1500m)], StatementReader.Read(csv).Lines);
    }

    [Fact]
    public void ADayAbove12ShowsThatTheWholeFilePutsTheDayFirst()
    {
        const string csv = "Date,Description,Amount\n03/04/2026,One,1\n25/04/2026,Two,2\n";

        Assert.Equal(["2026-04-03", "2026-04-25"], DatesIn(csv));
    }

    [Fact]
    public void MonthFirstIsAssumedWhenNothingShowsTheOrder()
    {
        const string csv = "Date,Description,Amount\n03/04/2026,One,1\n";

        Assert.Equal(["2026-03-04"], DatesIn(csv));
    }

    [Theory]
    [InlineData("2026-03-04T18:22:01Z")]
    [InlineData("2026-03-04 18:22:01")]
    [InlineData("3/4/2026 12:00:00 AM")]
    [InlineData("\"Mar 4, 2026\"")]
    [InlineData("\"March 4, 2026\"")]
    [InlineData("4-Mar-26")]
    [InlineData("20260304")]
    public void ReadsOtherWaysToWriteADate(string written) =>
        Assert.Equal(["2026-03-04"], DatesIn($"Date,Description,Amount\n{written},One,1\n"));

    [Theory]
    [InlineData("15 January 2026", "2026-01-15")]
    [InlineData("\"October 4, 2025\"", "2025-10-04")]
    [InlineData("\"September 14, 2025\"", "2025-09-14")]
    public void AMonthNameOfAnyLengthIsRead(string written, string expected) =>
        Assert.Equal([expected], DatesIn($"Date,Description,Amount\n{written},One,1\n"));

    [Theory]
    [InlineData("(12.50)", -12.50)]
    [InlineData("-$12.50", -12.50)]
    [InlineData("\u221212.50", -12.50)]
    [InlineData("\"1,012.50\"", 1012.50)]
    [InlineData("CAD 12.50", 12.50)]
    public void ReadsOtherWaysToWriteAnAmount(string written, double expected) =>
        Assert.Equal((decimal)expected, StatementReader.Read($"Date,Description,Amount\n2026-03-04,One,{written}\n").Lines[0].Amount);

    [Fact]
    public void IgnoresTheInvisibleMarkSomeFilesStartWith()
    {
        const string csv = "\uFEFF\"Date\",\"Description\",\"Amount\"\n2026-03-04,One,1\n";

        Assert.Single(StatementReader.Read(csv).Lines);
    }

    [Fact]
    public void CutsADescriptionThatIsTooLongToSave()
    {
        string csv = $"Date,Description,Amount\n2026-03-04,{new string('x', 500)},1\n";

        Assert.Equal(200, StatementReader.Read(csv).Lines[0].Description.Length);
    }

    [Theory]
    [InlineData("")]
    [InlineData("hello")]
    [InlineData("Date,Description\n2026-03-04,One\n")]
    [InlineData("Date,Description,Amount\n2026-03-04,\"One,1\n")]
    public void RefusesTextThatIsNotAStatement(string csv) =>
        Assert.Throws<FormatException>(() => StatementReader.Read(csv));

    private static StatementLine Line(string date, string description, decimal amount, string? account = null) =>
        new(DateOnly.ParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture), description, amount, account);

    private static IEnumerable<string> DatesIn(string csv) => StatementReader.Read(csv).Lines
        .Select(line => line.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
}
