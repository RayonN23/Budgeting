using System.Text.Json;

namespace Budgeting.Api.Common;

/// <summary>
/// Collects what is wrong with a form, one message for each field. The app shows a message beside its
/// field, so the keys are the names the fields have in JSON.
/// </summary>
internal sealed class FieldErrors
{
    private readonly Dictionary<string, string[]> _messages = [];

    public bool Any => _messages.Count > 0;

    public IResult ToResult() => Results.ValidationProblem(_messages);

    /// <summary>Only the first message for a field is kept, so checks can go from basic to specific.</summary>
    public FieldErrors Require(bool isMet, string field, string message)
    {
        ArgumentException.ThrowIfNullOrEmpty(field);
        if (!isMet)
        {
            _messages.TryAdd(JsonNamingPolicy.CamelCase.ConvertName(field), [message]);
        }
        return this;
    }

    public FieldErrors RequireText(string? text, string field, int maxLength) =>
        Require(!string.IsNullOrWhiteSpace(text) && text.Length <= maxLength, field, $"Enter 1 to {maxLength} characters");

    public FieldErrors RequireAtMost(string? text, string field, int maxLength) =>
        Require((text?.Length ?? 0) <= maxLength, field, $"Use {maxLength} characters or fewer");

    public FieldErrors RequireAboveZero(decimal amount, string field) =>
        Require(Money.Round(amount) > 0, field, "Enter an amount above zero").RequireBelievable(amount, field);

    public FieldErrors RequireZeroOrMore(decimal amount, string field) =>
        Require(amount >= 0, field, "Enter zero or more").RequireBelievable(amount, field);

    public FieldErrors RequireBelievable(decimal amount, string field) =>
        Require(Money.IsBelievable(amount), field, "That amount is too large");
}
