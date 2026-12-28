using Budgeting.Api.Common;

namespace Budgeting.Api.Retirement;

/// <summary>
/// Follows the savings month by month in today's dollars. Growth is what the return leaves after inflation,
/// so every figure can be compared with what things cost now. Income tax is not included.
/// </summary>
internal sealed class RetirementProjector
{
    private const int MonthsPerYear = 12;
    private const double Percent = 100;

    // Rounding must not make a plan that ends on exactly zero look short of money.
    private const double OneCent = 0.01;

    private readonly RetirementPlan _plan;
    private readonly int _currentAge;
    private readonly int _retireAge;
    private readonly double _growth;

    public RetirementProjector(RetirementPlan plan, int currentAge)
    {
        ArgumentNullException.ThrowIfNull(plan);
        _plan = plan;
        _currentAge = currentAge;
        // The plan stays valid after the user passes the age in it. By then retirement has begun.
        _retireAge = Math.Max(plan.RetireAge, currentAge);
        double realReturn = (1 + ((double)plan.ReturnPercent / Percent)) / (1 + ((double)plan.InflationPercent / Percent));
        _growth = Math.Pow(realReturn, 1.0 / MonthsPerYear);
    }

    public RetirementProjection Project(decimal saved, decimal monthlyContribution)
    {
        List<double> workingYears = WorkingYears((double)saved, (double)monthlyContribution);
        List<double> retiredYears = RetiredYears(workingYears[^1]);
        double needed = NeededAtRetirement();
        return new RetirementProjection
        {
            AtRetirement = ToMoney(workingYears[^1]),
            Needed = ToMoney(needed),
            ContributionNeeded = ContributionToReach(needed, (double)saved),
            RunsOutAtAge = RunsOutAtAge(retiredYears),
            Points = [.. workingYears.Concat(retiredYears).Select(ToPoint)],
        };
    }

    /// <summary>The balance now and after each year until retirement.</summary>
    private List<double> WorkingYears(double saved, double monthlyContribution)
    {
        List<double> balances = [saved];
        for (int age = _currentAge; age < _retireAge; age++)
        {
            balances.Add(AfterYearOfSaving(balances[^1], monthlyContribution));
        }
        return balances;
    }

    /// <summary>The balance after each year of retirement. It is below zero for the year the money runs out.</summary>
    private List<double> RetiredYears(double atRetirement)
    {
        List<double> balances = [];
        double balance = atRetirement;
        for (int age = _retireAge; age < _plan.PlanToAge; age++)
        {
            balance = AfterYearOfSpending(Math.Max(0, balance), MonthlyWithdrawalAt(age));
            balances.Add(balance);
        }
        return balances;
    }

    // Works back from an empty account on the last day of the plan.
    private double NeededAtRetirement()
    {
        double needed = 0;
        for (int age = _plan.PlanToAge - 1; age >= _retireAge; age--)
        {
            needed = NeededBeforeYearOfSpending(needed, MonthlyWithdrawalAt(age));
        }
        return needed;
    }

    private decimal? ContributionToReach(double needed, double saved)
    {
        if (_retireAge == _currentAge)
        {
            return null;
        }
        double withoutSaving = WorkingYears(saved, 0)[^1];
        double fromOneDollarAMonth = WorkingYears(0, 1)[^1];
        return ToMoney(Math.Max(0, (needed - withoutSaving) / fromOneDollarAMonth));
    }

    private int? RunsOutAtAge(List<double> retiredYears)
    {
        int year = retiredYears.FindIndex(balance => balance < -OneCent);
        return year < 0 ? null : _retireAge + year;
    }

    private double MonthlyWithdrawalAt(int age)
    {
        decimal benefits = age >= _plan.BenefitsFromAge ? _plan.YearlyBenefits : 0;
        return (double)Math.Max(0, _plan.YearlySpending - benefits) / MonthsPerYear;
    }

    private double AfterYearOfSaving(double balance, double contribution)
    {
        for (int month = 0; month < MonthsPerYear; month++)
        {
            balance = (balance * _growth) + contribution;
        }
        return balance;
    }

    private double AfterYearOfSpending(double balance, double withdrawal)
    {
        for (int month = 0; month < MonthsPerYear; month++)
        {
            balance = (balance - withdrawal) * _growth;
        }
        return balance;
    }

    private double NeededBeforeYearOfSpending(double neededAfter, double withdrawal)
    {
        for (int month = 0; month < MonthsPerYear; month++)
        {
            neededAfter = withdrawal + (neededAfter / _growth);
        }
        return neededAfter;
    }

    private RetirementPoint ToPoint(double balance, int year) => new(_currentAge + year, ToMoney(Math.Max(0, balance)));

    private static decimal ToMoney(double amount) => Money.Round((decimal)amount);
}
