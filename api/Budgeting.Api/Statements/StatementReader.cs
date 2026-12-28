namespace Budgeting.Api.Statements;

internal static class StatementReader
{
    private const int HeaderIsWithinRows = 30;

    private const string NoHeader =
        "No row with the column names was found. The file needs a date, a description and an amount. "
        + "Export it as CSV and try again.";

    /// <exception cref="FormatException">The text is not a CSV statement. The message is written for the user.</exception>
    public static StatementFile Read(string csv)
    {
        List<string[]> rows = CsvRows.Read(csv);
        int headerAt = rows.Take(HeaderIsWithinRows).ToList().FindIndex(row => new StatementColumns(row).AreUsable);
        if (headerAt < 0)
        {
            throw new FormatException(NoHeader);
        }
        var columns = new StatementColumns(rows[headerAt]);
        List<string[]> data = rows[(headerAt + 1)..];
        var dates = StatementDates.For([.. data.Select(columns.Date)]);
        List<StatementLine> lines = [.. data.Select(row => LineFrom(row, columns, dates)).OfType<StatementLine>()];
        return new StatementFile(lines, data.Count - lines.Count);
    }

    /// <summary>Null for a row that has to be left out.</summary>
    private static StatementLine? LineFrom(string[] row, StatementColumns columns, StatementDates dates)
    {
        if (!columns.IsFinished(row) || !columns.IsCanadian(row))
        {
            return null;
        }
        if (dates.Read(columns.Date(row)) is not { } date || columns.Amount(row) is not { } amount || amount == 0)
        {
            return null;
        }
        return new StatementLine(date, columns.Description(row), amount, columns.SourceAccount(row));
    }
}
