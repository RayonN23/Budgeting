using System.Buffers;
using System.Globalization;

namespace Budgeting.Api.Statements;

/// <summary>
/// Reads dates in the order the whole file uses. One date such as 03/04/2026 can mean two different days,
/// so a single line is not enough to tell.
/// </summary>
internal sealed class StatementDates
{
    // As in 3/4/2026 and 20260304.
    private const int ShortestNumericDate = 8;

    private static readonly SearchValues<char> NumericDateCharacters = SearchValues.Create("0123456789-/");

    private static readonly string[] UnmistakableFormats =
    [
        "yyyy-MM-dd", "yyyy/MM/dd", "yyyyMMdd",
        "d MMM yyyy", "d MMMM yyyy", "d-MMM-yyyy", "d-MMM-yy", "MMM d yyyy", "MMMM d yyyy",
    ];

    private static readonly string[] MonthFirstFormats = [.. UnmistakableFormats, "M/d/yyyy"];
    private static readonly string[] DayFirstFormats = [.. UnmistakableFormats, "d/M/yyyy"];

    private readonly string[] _formats;

    private StatementDates(string[] formats)
    {
        _formats = formats;
    }

    /// <summary>
    /// Picks the order that reads the most dates. When both read them all, month first is assumed, and the
    /// user sees the dates in the preview before anything is saved.
    /// </summary>
    public static StatementDates For(IReadOnlyCollection<string> dates)
    {
        ArgumentNullException.ThrowIfNull(dates);
        var monthFirst = new StatementDates(MonthFirstFormats);
        var dayFirst = new StatementDates(DayFirstFormats);
        return dayFirst.CountReadable(dates) > monthFirst.CountReadable(dates) ? dayFirst : monthFirst;
    }

    public DateOnly? Read(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        bool isRead = DateOnly.TryParseExact(
            Plain(text), _formats, CultureInfo.InvariantCulture, DateTimeStyles.AllowWhiteSpaces, out DateOnly date);
        return isRead ? date : null;
    }

    private int CountReadable(IReadOnlyCollection<string> dates) => dates.Count(date => Read(date) is not null);

    // Drops a time after the date, and writes "28 Sept. 2026" and "Sep 28, 2026" the way .NET knows them.
    private static string Plain(string text)
    {
        int numericPart = text.AsSpan().IndexOfAnyExcept(NumericDateCharacters);
        string date = numericPart >= ShortestNumericDate ? text[..numericPart] : text;
        return date.Replace(".", "", StringComparison.Ordinal)
            .Replace(",", "", StringComparison.Ordinal)
            .Replace("Sept ", "Sep ", StringComparison.OrdinalIgnoreCase);
    }
}
