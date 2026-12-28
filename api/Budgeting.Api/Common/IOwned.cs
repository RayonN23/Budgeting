namespace Budgeting.Api.Common;

/// <summary>A row that belongs to one user.</summary>
internal interface IOwned
{
    Guid Id { get; }

    string UserId { get; set; }
}
