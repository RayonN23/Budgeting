using System.Text;
using Budgeting.Api.Accounts;
using Budgeting.Api.Categories;
using Budgeting.Api.Transactions;

namespace Budgeting.Api.Statements;

/// <summary>
/// Suggests a category from the words on a statement line. The user sees every suggestion before it is saved,
/// so only words that nearly always mean one thing are listed.
/// </summary>
internal static class CategoryGuesser
{
    private static readonly string[] CardCompanies =
        ["AMEX", "AMERICAN EXPRESS", "VISA", "MASTERCARD", "CREDIT CARD"];

    private static readonly string[] OwnTransfers =
        ["ONLINE BANKING TRANSFER", "ONLINE TRANSFER", "INTERNAL TRANSFER", "FUNDS TRANSFER"];

    private static readonly (string Words, string Category)[] Hints =
    [
        ("PAYROLL", CategoryNames.Salary),
        ("SALARY", CategoryNames.Salary),
        ("CANADA CHILD BENEFIT", CategoryNames.GovernmentBenefits),
        ("CRA", CategoryNames.GovernmentBenefits),
        ("INTEREST", CategoryNames.Interest),
        ("DIVIDEND", CategoryNames.Interest),
        ("LOBLAWS", CategoryNames.Groceries),
        ("SUPERSTORE", CategoryNames.Groceries),
        ("NO FRILLS", CategoryNames.Groceries),
        ("FRESHCO", CategoryNames.Groceries),
        ("FOOD BASICS", CategoryNames.Groceries),
        ("METRO", CategoryNames.Groceries),
        ("SOBEYS", CategoryNames.Groceries),
        ("FARM BOY", CategoryNames.Groceries),
        ("TIM HORTONS", CategoryNames.Dining),
        ("STARBUCKS", CategoryNames.Dining),
        ("MCDONALDS", CategoryNames.Dining),
        ("UBER EATS", CategoryNames.Dining),
        ("DOORDASH", CategoryNames.Dining),
        ("SKIPTHEDISHES", CategoryNames.Dining),
        ("RESTAURANT", CategoryNames.Dining),
        ("CAFE", CategoryNames.Dining),
        ("CAFÉ", CategoryNames.Dining),
        ("UBER", CategoryNames.Transport),
        ("PRESTO", CategoryNames.Transport),
        ("PARKING", CategoryNames.Transport),
        ("PETRO CANADA", CategoryNames.Transport),
        ("ESSO", CategoryNames.Transport),
        ("SHELL", CategoryNames.Transport),
        ("HYDRO", CategoryNames.Utilities),
        ("ENBRIDGE", CategoryNames.Utilities),
        ("ROGERS", CategoryNames.PhoneAndInternet),
        ("BELL CANADA", CategoryNames.PhoneAndInternet),
        ("TELUS", CategoryNames.PhoneAndInternet),
        ("FIDO", CategoryNames.PhoneAndInternet),
        ("KOODO", CategoryNames.PhoneAndInternet),
        ("FREEDOM MOBILE", CategoryNames.PhoneAndInternet),
        ("INSURANCE", CategoryNames.Insurance),
        ("NETFLIX", CategoryNames.Subscriptions),
        ("SPOTIFY", CategoryNames.Subscriptions),
        ("SHOPPERS DRUG MART", CategoryNames.Health),
        ("REXALL", CategoryNames.Health),
        ("PHARMACY", CategoryNames.Health),
        ("AMAZON", CategoryNames.Shopping),
        ("AMZN", CategoryNames.Shopping),
        ("CANADIAN TIRE", CategoryNames.Shopping),
        ("DOLLARAMA", CategoryNames.Shopping),
        ("IKEA", CategoryNames.Shopping),
        ("CINEPLEX", CategoryNames.Entertainment),
        ("AIR CANADA", CategoryNames.Travel),
        ("WESTJET", CategoryNames.Travel),
        ("AIRBNB", CategoryNames.Travel),
        ("MONTHLY FEE", CategoryNames.BankFees),
        ("SERVICE CHARGE", CategoryNames.BankFees),
    ];

    /// <param name="description">The text on the statement line.</param>
    /// <param name="amount">Above zero for money in.</param>
    /// <param name="account">The kind of account the statement is for.</param>
    public static string Guess(string description, decimal amount, AccountKind account)
    {
        ArgumentNullException.ThrowIfNull(description);
        string words = WholeWords(description);
        bool isMoneyIn = amount > 0;
        if (MovesOwnMoney(words, isMoneyIn, account))
        {
            return CategoryNames.Transfer;
        }
        if (isMoneyIn && account == AccountKind.CreditCard)
        {
            return CategoryNames.Refund;
        }
        EntryKind kind = isMoneyIn ? EntryKind.Income : EntryKind.Expense;
        string fallback = isMoneyIn ? CategoryNames.OtherIncome : CategoryNames.OtherExpense;
        return Hints.Where(hint => CategoryNames.Fits(hint.Category, kind) && Mentions(words, hint.Words))
            .Select(hint => hint.Category)
            .FirstOrDefault(fallback);
    }

    // Paying a card moves money the purchases already counted. Calling it spending would count them twice.
    private static bool MovesOwnMoney(string words, bool isMoneyIn, AccountKind account)
    {
        bool isCardPayment = account == AccountKind.CreditCard
            ? isMoneyIn && Mentions(words, "PAYMENT")
            : !isMoneyIn && CardCompanies.Any(company => Mentions(words, company));
        return isCardPayment || OwnTransfers.Any(transfer => Mentions(words, transfer));
    }

    private static bool Mentions(string wholeWords, string phrase) =>
        wholeWords.Contains($" {phrase} ", StringComparison.Ordinal);

    // Spaces around every word keep ESSO from matching ACCESSORIES.
    private static string WholeWords(string description)
    {
        var words = new StringBuilder(" ");
        foreach (char character in description.Replace("'", "", StringComparison.Ordinal))
        {
            if (char.IsLetterOrDigit(character))
            {
                words.Append(char.ToUpperInvariant(character));
            }
            else if (words[^1] != ' ')
            {
                words.Append(' ');
            }
        }
        return words.Append(' ').ToString();
    }
}
