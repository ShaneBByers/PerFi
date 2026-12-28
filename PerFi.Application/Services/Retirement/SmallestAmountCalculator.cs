using PerFi.Application.Services.Insights;
using PerFi.Domain.Entities.Insights;

namespace PerFi.Application.Services.Retirement;

internal static class SmallestAmountCalculator
{
    private const double Most = 500_000;
    private const double Step = 100;

    public static SmallestAmount Find(FinanceData data, int? fromAge)
    {
        if (data.Configuration is not { } configuration)
            return new SmallestAmount(0, 0, 0, null, null, null);

        var model = new RetirementModel(data, configuration);
        var retireAge = configuration.RetirementAge;
        var current = RetirementEngine.AgeOn(configuration.BirthDate, data.Today);
        var from = Math.Clamp(fromAge ?? current, current, Math.Max(current, retireAge - 1));
        var plan = model.Plan(data.Assumptions, retireAge, retireAge);
        var match = model.MatchAmount;

        // Nothing after retirement changes the value at retirement, so those years are skipped.
        double ValueWith(double yearly) => RetirementEngine.Run(plan with
        {
            Contributions = model.OwnAmount(from, yearly),
            PlanToAge = retireAge + 1
        }).AtRetirement.Total;

        SmallestTarget Target(decimal need)
        {
            var target = (double)need;
            double low = (double)(match ?? 0), high = Most;
            if (ValueWith(low) >= target)
                return new SmallestTarget(need, match ?? 0);
            if (ValueWith(high) < target)
                return new SmallestTarget(need, null);

            while (high - low > Step / 2)
            {
                var middle = (low + high) / 2;
                if (ValueWith(middle) >= target)
                    high = middle;
                else
                    low = middle;
            }

            return new SmallestTarget(need, (decimal)(Math.Ceiling(high / Step) * Step));
        }

        var spending = plan.Spending(retireAge);
        var salary = model.SalaryInTodaysDollars(retireAge);

        return new SmallestAmount(
            from,
            retireAge,
            model.PlannedOwn,
            match,
            spending > 0 ? Target(RetirementCalculator.NeedFor(plan, RetirementEngine.Run(plan).AtRetirement, spending)) : null,
            salary > 0 ? Target(salary / (data.Assumptions.WithdrawalRatePercentage / 100)) : null);
    }
}
