using Budgeting.Api.Ledgers;

namespace Budgeting.Api.Common;

internal static class OwnedEndpoints
{
    public const string ById = "/{id:guid}";

    /// <summary>
    /// Adds a DELETE by id. Another user's row answers 404, the same as a row that does not exist.
    /// </summary>
    public static void MapDeleteMine<T>(this IEndpointRouteBuilder group)
        where T : class, IOwned
    {
        ArgumentNullException.ThrowIfNull(group);
        group.MapDelete(ById, DeleteAsync<T>);
    }

    private static async Task<IResult> DeleteAsync<T>(Guid id, Ledger ledger)
        where T : class, IOwned =>
        await ledger.DeleteAsync<T>(id) ? Results.NoContent() : Results.NotFound();
}
