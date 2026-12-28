using System.Security.Claims;
using Budgeting.Api.Accounts;
using Budgeting.Api.Common;
using Budgeting.Api.Data;
using Budgeting.Api.Investments;
using Budgeting.Api.Recurring;
using Budgeting.Api.Transactions;
using Microsoft.EntityFrameworkCore;

namespace Budgeting.Api.Ledgers;

/// <summary>
/// The signed-in user's own rows. Endpoints read and write through it, never through the database
/// directly, so none of them can reach another user's data by leaving out a filter.
/// </summary>
internal sealed class Ledger
{
    private readonly AppDb _db;
    private readonly string _userId;

    public Ledger(AppDb db, IHttpContextAccessor http)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(http);
        _db = db;
        _userId = http.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new InvalidOperationException("The ledger needs a signed-in user.");
    }

    public IQueryable<T> Mine<T>()
        where T : class, IOwned =>
        _db.Set<T>().Where(row => row.UserId == _userId);

    public Task<T?> FindAsync<T>(Guid id)
        where T : class, IOwned =>
        Mine<T>().FirstOrDefaultAsync(row => row.Id == id);

    public T Add<T>(T row)
        where T : class, IOwned
    {
        ArgumentNullException.ThrowIfNull(row);
        row.UserId = _userId;
        _db.Add(row);
        return row;
    }

    /// <summary>False when the user has no such row.</summary>
    public async Task<bool> DeleteAsync<T>(Guid id)
        where T : class, IOwned =>
        await Mine<T>().Where(row => row.Id == id).ExecuteDeleteAsync() > 0;

    public Task SaveAsync() => _db.SaveChangesAsync();

    public void ForgetChanges() => _db.ChangeTracker.Clear();

    /// <summary>True when every id that is given belongs to the user. Nulls are ignored.</summary>
    public async Task<bool> OwnsAccountsAsync(params Guid?[] ids)
    {
        ArgumentNullException.ThrowIfNull(ids);
        List<Guid> wanted = [.. ids.OfType<Guid>().Distinct()];
        return await Mine<Account>().CountAsync(account => wanted.Contains(account.Id)) == wanted.Count;
    }

    public async Task<Book> OpenBookAsync() => new()
    {
        Accounts = await Mine<Account>().AsNoTracking().OrderBy(account => account.Name).ToListAsync(),
        Transactions = await Mine<Transaction>().AsNoTracking().ToListAsync(),
        Recurring = await Mine<RecurringItem>().AsNoTracking().ToListAsync(),
        Holdings = await Mine<Holding>().AsNoTracking().ToListAsync(),
    };
}
