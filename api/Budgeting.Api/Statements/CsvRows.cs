using Microsoft.VisualBasic.FileIO;

namespace Budgeting.Api.Statements;

internal static class CsvRows
{
    // Some banks start the file with this invisible mark, which would hide the first quote from the parser.
    private const char ByteOrderMark = '\uFEFF';

    /// <summary>The rows of the file with their quotes removed. Blank lines are left out.</summary>
    /// <exception cref="FormatException">A quote is never closed. The message is written for the user.</exception>
    public static List<string[]> Read(string csv)
    {
        ArgumentNullException.ThrowIfNull(csv);
        using var reader = new StringReader(csv.TrimStart(ByteOrderMark));
        using var parser = new TextFieldParser(reader) { Delimiters = [","], HasFieldsEnclosedInQuotes = true };
        List<string[]> rows = [];
        try
        {
            while (parser.ReadFields() is { } row)
            {
                rows.Add(row);
            }
        }
        catch (MalformedLineException e)
        {
            throw new FormatException($"Line {parser.ErrorLineNumber} of the file could not be read.", e);
        }
        return rows;
    }
}
