using System.Globalization;
using Budgeting.Api.Common;

namespace Budgeting.Api.Statements;

/// <summary>
/// Finds what each column holds by its name. Banks rename and reorder columns without notice, so there is
/// no fixed layout for each bank.
/// </summary>
internal sealed class StatementColumns
{
    private const string CanadianDollars = "CAD";
    private const string NoDescription = "No description";

    private const NumberStyles AmountStyle = NumberStyles.AllowLeadingSign | NumberStyles.AllowParentheses
        | NumberStyles.AllowDecimalPoint | NumberStyles.AllowThousands;

    private static readonly string[] DateNames =
        ["transaction date", "transaction_date", "date", "trade date", "posted date", "posting date", "date processed"];

    private static readonly string[] DescriptionNames =
        ["description 1", "description", "merchant", "details", "payee", "name"];

    private static readonly string[] SecondDescriptionNames = ["description 2"];

    // Wealthsimple leaves the payee empty for interest and transfers, and only the type says what they are.
    private static readonly string[] TypeNames =
        ["transaction_sub_type", "activity_sub_type", "transaction_type", "activity_type", "transaction", "type"];

    private static readonly string[] AmountNames = ["cad$", "amount", "amount (cad)", "net amount", "net_cash_amount"];
    private static readonly string[] MoneyOutNames = ["debit", "withdrawals", "withdrawal", "money out"];
    private static readonly string[] MoneyInNames = ["credit", "deposits", "deposit", "money in"];
    private static readonly string[] AccountNames = ["account number", "account_number", "account_id", "account #"];
    private static readonly string[] CurrencyNames = ["currency"];
    private static readonly string[] StatusNames = ["status"];

    // A pending amount can still change, and importing it twice would then count it twice.
    private static readonly string[] UnfinishedStatuses = ["pending", "cancelled", "canceled", "failed", "declined"];

    private readonly List<string> _names;

    public StatementColumns(IEnumerable<string> header)
    {
        ArgumentNullException.ThrowIfNull(header);
        _names = [.. header.Select(name => name.Trim().ToLowerInvariant())];
    }

    /// <summary>True for a header row. Some banks put a title or an address above it.</summary>
    public bool AreUsable => Has(DateNames) && (Has(DescriptionNames) || Has(TypeNames))
        && (Has(AmountNames) || Has(MoneyOutNames) || Has(MoneyInNames));

    public string Date(string[] row) => Cell(row, DateNames);

    public string Description(string[] row)
    {
        string description = $"{Cell(row, DescriptionNames)} {Cell(row, SecondDescriptionNames)}";
        string text = string.IsNullOrWhiteSpace(description)
            ? Cell(row, TypeNames).Replace('_', ' ')
            : description;
        string tidy = string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        if (tidy.Length == 0)
        {
            return NoDescription;
        }
        return tidy.Length <= TextLimits.Description ? tidy : tidy[..TextLimits.Description];
    }

    /// <summary>Null when the row has no amount in Canadian dollars.</summary>
    public decimal? Amount(string[] row)
    {
        if (Has(AmountNames))
        {
            return ReadAmount(Cell(row, AmountNames));
        }
        decimal? moneyIn = ReadAmount(Cell(row, MoneyInNames));
        decimal? moneyOut = ReadAmount(Cell(row, MoneyOutNames));
        return moneyIn is null && moneyOut is null ? null : Math.Abs(moneyIn ?? 0) - Math.Abs(moneyOut ?? 0);
    }

    public string? SourceAccount(string[] row) => Cell(row, AccountNames) is { Length: > 0 } account ? account : null;

    public bool IsCanadian(string[] row) =>
        Cell(row, CurrencyNames) is { } currency
        && (currency.Length == 0 || currency.Equals(CanadianDollars, StringComparison.OrdinalIgnoreCase));

    public bool IsFinished(string[] row) =>
        !UnfinishedStatuses.Contains(Cell(row, StatusNames), StringComparer.OrdinalIgnoreCase);

    private bool Has(string[] names) => names.Any(_names.Contains);

    private string Cell(string[] row, string[] names)
    {
        ArgumentNullException.ThrowIfNull(row);
        int column = names.Select(name => _names.IndexOf(name)).FirstOrDefault(index => index >= 0, -1);
        return column >= 0 && column < row.Length ? row[column].Trim() : "";
    }

    private static decimal? ReadAmount(string text)
    {
        string number = text.Replace(CanadianDollars, "", StringComparison.OrdinalIgnoreCase)
            .Replace("$", "", StringComparison.Ordinal)
            .Replace(" ", "", StringComparison.Ordinal)
            .Replace('\u2212', '-');
        return decimal.TryParse(number, AmountStyle, CultureInfo.InvariantCulture, out decimal amount)
            ? Money.Round(amount)
            : null;
    }
}
