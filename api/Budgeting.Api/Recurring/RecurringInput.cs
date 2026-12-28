using Budgeting.Api.Categories;
using Budgeting.Api.Common;
using Budgeting.Api.Ledgers;
using Budgeting.Api.Transactions;

namespace Budgeting.Api.Recurring;

internal sealed record RecurringInput : IMoneyMovement
{
    private const int LongestMonth = 31;
    private const int FurthestStartInYears = 5;

    public required string Name { get; init; }

    public required decimal Amount { get; init; }

    public required EntryKind Kind { get; init; }

    /// <summary>Not needed for a transfer, which has no category to choose.</summary>
    public string? Category { get; init; }

    public required Cadence Cadence { get; init; }

    public required DateOnly NextDate { get; init; }

    public DateOnly? EndDate { get; init; }

    public int? SecondDay { get; init; }

    public Guid? AccountId { get; init; }

    public Guid? ToAccountId { get; init; }

    public async Task<FieldErrors> CheckAsync(Ledger ledger, DateOnly today) =>
        (await MovementCheck.CheckAsync(this, Category, ledger))
            .RequireText(Name, nameof(Name), TextLimits.Name)
            .Require(NextDate <= today.AddYears(FurthestStartInYears), nameof(NextDate),
                $"Use a date within the next {FurthestStartInYears} years")
            .Require(EndDate is null || EndDate >= NextDate, nameof(EndDate), "The end date is before the next date")
            .Require(HasUsableSecondDay(), nameof(SecondDay), "Choose a different day of the month, from 1 to 31");

    /// <summary>
    /// The form shows the next date, not the first one. A bill due on the 31st shows February 28 in February,
    /// and saving it unchanged must not move it to the 28th for good.
    /// </summary>
    public bool ChangesScheduleOf(RecurringItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        return Cadence != item.Cadence || UsedSecondDay() != item.SecondDay || NextDate != item.UpcomingDate();
    }

    public void ApplyScheduleTo(RecurringItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        item.Cadence = Cadence;
        item.StartDate = NextDate;
        item.SecondDay = UsedSecondDay();
    }

    public void ApplyDetailsTo(RecurringItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        bool isTransfer = Kind == EntryKind.Transfer;
        item.Name = Name.Trim();
        item.Amount = Money.Round(Amount);
        item.Kind = Kind;
        item.Category = isTransfer ? CategoryNames.Transfer : Category ?? "";
        item.EndDate = EndDate;
        item.AccountId = AccountId;
        item.ToAccountId = isTransfer ? ToAccountId : null;
    }

    private bool HasUsableSecondDay() =>
        Cadence != Cadence.TwiceAMonth || (SecondDay is >= 1 and <= LongestMonth && SecondDay != NextDate.Day);

    private int? UsedSecondDay() => Cadence == Cadence.TwiceAMonth ? SecondDay : null;
}
