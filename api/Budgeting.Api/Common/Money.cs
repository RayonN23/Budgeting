namespace Budgeting.Api.Common;

internal static class Money
{
    private const int DecimalPlaces = 2;
    private const decimal LargestAmount = 1_000_000_000;

    /// <summary>False for an amount so large that it has to be a mistake, such as an account number.</summary>
    public static bool IsBelievable(decimal amount) => Math.Abs(amount) <= LargestAmount;

    public static decimal Round(decimal amount) => Math.Round(amount, DecimalPlaces, MidpointRounding.AwayFromZero);

    /// <summary>Rounds a payment so that enough of them always reach the target.</summary>
    public static decimal RoundUp(decimal amount) => Math.Round(amount, DecimalPlaces, MidpointRounding.ToPositiveInfinity);
}
