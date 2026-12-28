namespace Budgeting.Api.Transactions;

/// <summary>How a transaction got into the list.</summary>
internal enum EntrySource
{
    Manual,
    Recurring,
    Import,
}
