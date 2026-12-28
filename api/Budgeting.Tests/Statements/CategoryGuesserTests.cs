using Budgeting.Api.Accounts;
using Budgeting.Api.Statements;

namespace Budgeting.Tests.Statements;

public sealed class CategoryGuesserTests
{
    [Theory]
    [InlineData("PAYROLL DEPOSIT ACME", 2500, "Salary")]
    [InlineData("ESSO CIRCLE K 1234", -60, "Transport")]
    [InlineData("PHONE ACCESSORIES PLUS", -30, "Other")]
    [InlineData("UBER *EATS TORONTO", -31.90, "Dining")]
    [InlineData("UBER TRIP", -14, "Transport")]
    [InlineData("McDonald's #40281", -9.80, "Dining")]
    [InlineData("PETRO-CANADA 881", -48, "Transport")]
    [InlineData("CANADIAN TIRE #123", -118.40, "Shopping")]
    [InlineData("Café Zuzu", -7.25, "Dining")]
    [InlineData("SUN LIFE INSURANCE", -61, "Insurance")]
    [InlineData("INTEREST PAID", 1.27, "Interest and dividends")]
    [InlineData("OVERDRAFT INTEREST", -3.10, "Other")]
    [InlineData("AMEX CARDS PAYMENT", -900, "Transfer")]
    [InlineData("ONLINE BANKING TRANSFER - 4411", -200, "Transfer")]
    [InlineData("INTERAC E-TRANSFER SENT SAM", -40, "Other")]
    [InlineData("E-TRANSFER RECEIVED", 40, "Other income")]
    public void SuggestsACategoryOnABankAccount(string description, double amount, string expected) =>
        Assert.Equal(expected, CategoryGuesser.Guess(description, (decimal)amount, AccountKind.Chequing));

    [Theory]
    [InlineData("PAYMENT RECEIVED - THANK YOU", 900, "Transfer")]
    [InlineData("AMAZON.CA RETURN", 20, "Refund")]
    [InlineData("AMAZON.CA*2K4L19", -20, "Shopping")]
    public void SuggestsACategoryOnACard(string description, double amount, string expected) =>
        Assert.Equal(expected, CategoryGuesser.Guess(description, (decimal)amount, AccountKind.CreditCard));
}
