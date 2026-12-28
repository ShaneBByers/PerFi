using PerFi.Application.Services.Insights;
using PerFi.Domain.Entities.Insights;

namespace PerFi.Application.Services.Retirement;

internal static class RetireAgeCalculator
{
    private static readonly int[] Ages = [50, 52, 54, 55, 57, 60];

    public static RetireAgeComparison Compare(FinanceData data)
    {
        if (data.Configuration is not { } configuration)
            return new RetireAgeComparison([], data.Assumptions);

        var model = new RetirementModel(data, configuration);
        var current = RetirementEngine.AgeOn(configuration.BirthDate, data.Today);
        var ages = Ages.Append(configuration.RetirementAge).Where(age => age > current).Distinct().Order();

        return new RetireAgeComparison(
            [.. ages.Select(age => Option(data, model, age, age == configuration.RetirementAge))],
            data.Assumptions);
    }

    private static RetireAgeOption Option(FinanceData data, RetirementModel model, int age, bool isPlan)
    {
        var result = RetirementEngine.Run(model.Plan(data.Assumptions, age, age));
        var pots = result.AtRetirement;
        var ruleOf55 = Withdrawals.RuleOf55Applies(age);

        var invested = RetirementCalculator.Money(pots.Total);
        var income = invested * data.Assumptions.WithdrawalRatePercentage / 100;
        var salary = model.SalaryInTodaysDollars(age);

        var taxable = RetirementCalculator.Money(pots.Taxable);
        var roth = RetirementCalculator.Money(Math.Min(pots.RothContributions, pots.Roth));
        var from401k = ruleOf55 ? RetirementCalculator.Money(pots.Current401k) : 0;
        var reachable = taxable + roth + from401k;
        // Spending before 59½ that these have to cover; the HSA pays medical costs on its own.
        var needed = RetirementCalculator.Money(result.Years
            .Where(y => y.Age >= age)
            .Sum(y => Math.Max(0, y.Withdrawn - y.Flows.Hsa - y.Penalty + y.Short) * Withdrawals.PenaltyShare(y.Age)));

        return new RetireAgeOption(
            age,
            isPlan,
            invested,
            income,
            salary,
            salary > 0 ? income / salary * 100 : null,
            ruleOf55,
            Math.Max(0, 59.5m - age),
            taxable,
            roth,
            from401k,
            reachable,
            needed,
            reachable - needed,
            RetirementCalculator.Money(result.Years.Sum(y => y.Penalty)),
            result.Years.Count(y => y.UnderBudget));
    }
}
