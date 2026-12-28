namespace Budgeting.Api.Transactions;

/// <summary>Money that moves or will move: a transaction, a scheduled item, or a form for either.</summary>
internal interface IMoneyMovement
{
    EntryKind Kind { get; }

    /// <summary>Always above zero. The kind says which way it goes.</summary>
    decimal Amount { get; }

    /// <summary>
    /// The account the money came in to or went out of. For a transfer, the account it left, or null when
    /// it came from somewhere the user doesn't track.
    /// </summary>
    Guid? AccountId { get; }

    /// <summary>
    /// Transfers only: the account the money reached, or null when it went somewhere the user doesn't track.
    /// </summary>
    Guid? ToAccountId { get; }
}
