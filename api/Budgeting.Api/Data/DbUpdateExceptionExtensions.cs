using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Budgeting.Api.Data;

internal static class DbUpdateExceptionExtensions
{
    // SQLITE_CONSTRAINT_UNIQUE in https://www.sqlite.org/rescode.html
    private const int UniqueConstraintFailed = 2067;

    /// <summary>True when the save failed only because a row like it is already there.</summary>
    public static bool IsDuplicate(this DbUpdateException exception)
    {
        ArgumentNullException.ThrowIfNull(exception);
        return exception.InnerException is SqliteException { SqliteExtendedErrorCode: UniqueConstraintFailed };
    }
}
