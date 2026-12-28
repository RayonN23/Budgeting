using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace Budgeting.Api.Statements;

/// <summary>Recognises a statement line that was imported before, even from a different file.</summary>
internal static class ImportKey
{
    public const int Length = 2 * SHA256.HashSizeInBytes;

    /// <param name="accountId">The account the line is imported into.</param>
    /// <param name="line">The line, with the amount as the bank wrote it.</param>
    /// <param name="occurrence">
    /// 1 for the first line like this in the file, 2 for the second. Two coffees at the same price on the same
    /// day are two purchases.
    /// </param>
    public static string For(Guid accountId, StatementLine line, int occurrence)
    {
        ArgumentNullException.ThrowIfNull(line);
        string identity = string.Create(
            CultureInfo.InvariantCulture,
            $"{accountId}|{line.Date:yyyy-MM-dd}|{line.Description}|{line.Amount:0.00}|{occurrence}");
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(identity)));
    }
}
