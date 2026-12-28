using Budgeting.Api.Transactions;

namespace Budgeting.Api.Categories;

internal static class CategoryNames
{
    public const string Salary = "Salary";
    public const string GovernmentBenefits = "Government benefits";
    public const string Interest = "Interest and dividends";
    public const string Refund = "Refund";
    public const string OtherIncome = "Other income";

    public const string Groceries = "Groceries";
    public const string Dining = "Dining";
    public const string Transport = "Transport";
    public const string Utilities = "Utilities";
    public const string PhoneAndInternet = "Phone and internet";
    public const string Insurance = "Insurance";
    public const string Health = "Health";
    public const string Shopping = "Shopping";
    public const string Entertainment = "Entertainment";
    public const string Subscriptions = "Subscriptions";
    public const string Travel = "Travel";
    public const string BankFees = "Bank fees";
    public const string OtherExpense = "Other";

    public const string Transfer = "Transfer";

    public static IReadOnlyList<string> Income { get; } =
        [Salary, "Freelance", GovernmentBenefits, Interest, Refund, OtherIncome];

    public static IReadOnlyList<string> Expense { get; } =
    [
        "Housing", Groceries, Dining, Transport, Utilities, PhoneAndInternet, Insurance, Health, "Childcare",
        Shopping, Entertainment, Subscriptions, Travel, BankFees, OtherExpense,
    ];

    public static bool Fits(string? category, EntryKind kind) => kind switch
    {
        EntryKind.Income => Income.Contains(category),
        EntryKind.Expense => Expense.Contains(category),
        _ => category is null or Transfer,
    };
}
