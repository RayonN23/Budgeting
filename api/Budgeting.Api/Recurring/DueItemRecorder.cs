using Budgeting.Api.Data;
using Budgeting.Api.Ledgers;
using Microsoft.EntityFrameworkCore;

namespace Budgeting.Api.Recurring;

/// <summary>Turns scheduled pay, bills and transfers into transactions once their date arrives.</summary>
internal sealed class DueItemRecorder
{
    private readonly Ledger _ledger;
    private readonly UserCalendar _calendar;

    public DueItemRecorder(Ledger ledger, UserCalendar calendar)
    {
        ArgumentNullException.ThrowIfNull(ledger);
        ArgumentNullException.ThrowIfNull(calendar);
        _ledger = ledger;
        _calendar = calendar;
    }

    public async Task RecordAsync()
    {
        List<RecurringItem> items = await _ledger.Mine<RecurringItem>()
            .Where(item => item.RecordedThrough < _calendar.Today)
            .ToListAsync();
        if (items.Count == 0)
        {
            return;
        }
        items.ForEach(Record);
        try
        {
            await _ledger.SaveAsync();
        }
        catch (DbUpdateException e) when (e.IsDuplicate())
        {
            // A page asks for several things at once, and another of its requests has just recorded these.
            _ledger.ForgetChanges();
        }
    }

    private void Record(RecurringItem item)
    {
        foreach (DateOnly date in item.DatesBetween(item.RecordedThrough.AddDays(1), _calendar.Today))
        {
            _ledger.Add(item.EntryFor(date, _calendar.UtcNow));
        }
        item.RecordedThrough = _calendar.Today;
    }
}
