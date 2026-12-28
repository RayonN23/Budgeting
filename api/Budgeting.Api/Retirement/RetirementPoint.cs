namespace Budgeting.Api.Retirement;

/// <summary>What is saved at the start of the year the user turns this age.</summary>
internal sealed record RetirementPoint(int Age, decimal Balance);
