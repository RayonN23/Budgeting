namespace Budgeting.Api.Statements;

internal enum RowStatus
{
    New,

    /// <summary>This exact line came in with an earlier import.</summary>
    Imported,

    /// <summary>An entry the user typed in or scheduled has the same amount within a few days.</summary>
    MaybeRecorded,
}
