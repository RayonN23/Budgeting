using Budgeting.Api.Accounts;
using Budgeting.Api.Transactions;

namespace Budgeting.Api.Statements;

/// <summary>Shows how statement lines would be saved, and which of them look recorded already.</summary>
internal sealed class ImportPreviewer
{
    // A payment can reach the bank a few days after the date it was scheduled for.
    private const int SamePaymentWithinDays = 3;

    private readonly Account _account;
    private readonly HashSet<string> _importedKeys;
    private readonly List<Transaction> _entriesToMatch;
    private readonly Dictionary<(string Description, bool IsMoneyIn), string> _chosenBefore;

    public ImportPreviewer(Account account, IReadOnlyList<Transaction> entries)
    {
        ArgumentNullException.ThrowIfNull(account);
        ArgumentNullException.ThrowIfNull(entries);
        _account = account;
        _importedKeys = [.. entries.Select(entry => entry.ImportKey).OfType<string>()];
        _entriesToMatch = [.. entries.Where(entry => entry.ImportKey is null && entry.EffectOn(account.Id) != 0)];
        _chosenBefore = entries.Where(entry => entry.Source == EntrySource.Import)
            .GroupBy(entry => (entry.Description.ToUpperInvariant(), entry.Kind == EntryKind.Income))
            .ToDictionary(group => group.Key, group => group.MaxBy(entry => entry.Date)!.Category);
    }

    public List<PreviewRow> Preview(IReadOnlyList<StatementLine> lines, bool flipSign)
    {
        ArgumentNullException.ThrowIfNull(lines);
        int sign = PurchasesArePositive(lines) == flipSign ? 1 : -1;
        return [.. lines.GroupBy(line => line)
            .SelectMany(same => same.Select((line, index) => RowFor(line, sign, index + 1)))
            .OrderByDescending(row => row.Date)];
    }

    // Card files don't agree on whether a purchase is above or below zero, but most lines on a card are purchases.
    private bool PurchasesArePositive(IReadOnlyList<StatementLine> lines) =>
        _account.Kind == AccountKind.CreditCard && 2 * lines.Count(line => line.Amount > 0) >= lines.Count;

    private PreviewRow RowFor(StatementLine line, int sign, int occurrence)
    {
        decimal amount = sign * line.Amount;
        string key = ImportKey.For(_account.Id, line, occurrence);
        return new PreviewRow
        {
            Date = line.Date,
            Description = line.Description,
            Amount = amount,
            Category = CategoryFor(line.Description, amount),
            Key = key,
            Status = StatusOf(key, line.Date, amount),
        };
    }

    private string CategoryFor(string description, decimal amount) =>
        _chosenBefore.TryGetValue((description.ToUpperInvariant(), amount > 0), out string? category)
            ? category
            : CategoryGuesser.Guess(description, amount, _account.Kind);

    private RowStatus StatusOf(string key, DateOnly date, decimal amount)
    {
        if (_importedKeys.Contains(key))
        {
            return RowStatus.Imported;
        }
        Transaction? match = _entriesToMatch.Find(entry => entry.EffectOn(_account.Id) == amount
            && Math.Abs(entry.Date.DayNumber - date.DayNumber) <= SamePaymentWithinDays);
        if (match is null)
        {
            return RowStatus.New;
        }
        // One recorded entry explains one line. A second line for the same amount is a new purchase.
        _entriesToMatch.Remove(match);
        return RowStatus.MaybeRecorded;
    }
}
