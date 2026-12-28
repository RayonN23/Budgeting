using Budgeting.Api.Common;

namespace Budgeting.Api.Accounts;

internal sealed record AccountInput
{
    public required string Name { get; init; }

    public string? Institution { get; init; }

    public required AccountKind Kind { get; init; }

    public RegisteredPlan Plan { get; init; }

    /// <summary>Cash only: holdings are priced on their own. For a credit card, the amount owed.</summary>
    public required decimal Balance { get; init; }

    public bool ForRetirement { get; init; }

    public FieldErrors Check() => new FieldErrors()
        .RequireText(Name, nameof(Name), TextLimits.Name)
        .RequireAtMost(Institution, nameof(Institution), TextLimits.Name)
        .RequireBelievable(Balance, nameof(Balance));

    /// <summary>Copies everything except the balance, which <see cref="Account.Confirm"/> records with its date.</summary>
    public void ApplyTo(Account account)
    {
        ArgumentNullException.ThrowIfNull(account);
        bool holdsSavings = Kind is AccountKind.Savings or AccountKind.Investment;
        account.Name = Name.Trim();
        account.Institution = Institution?.Trim() ?? "";
        account.Kind = Kind;
        account.Plan = holdsSavings ? Plan : RegisteredPlan.None;
        account.ForRetirement = holdsSavings && ForRetirement;
    }
}
