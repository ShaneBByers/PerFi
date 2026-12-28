using PerFi.Domain.Entities;

namespace PerFi.Application.Services.Retirement;

// Everything is in today's dollars and returns are after inflation.
// Assumptions carry the returns, Social Security, tax rules and withdrawal strategy used.
internal sealed record EnginePlan(
    DateOnly Today,
    DateOnly BirthDate,
    int RetirementAge,
    int PlanToAge,
    int StopAge,
    IReadOnlyList<AllocationStep> Allocation,
    RetirementAssumptions Assumptions,
    Pots Balances,
    // Contributions dated after the first date and on or before the second.
    Func<DateOnly, DateOnly, Additions> Contributions,
    // Yearly after-tax spending at an age. Zero withdraws the withdrawal rate instead.
    Func<int, double> Spending)
{
    // Share of spending dropped in a year that follows a losing one.
    public double DownYearCut { get; init; }
}

// One year ending on a birthday. The first runs from today, so it may be a part year.
internal sealed record EnginePeriod(int Age, DateOnly Start, DateOnly End, double Fraction, Additions Added, double Spending);

// Age is the age during the year; Balance is at its end.
internal sealed record EngineYear(
    int Age, DateOnly Start, DateOnly End, double Added, double Growth, Flows Flows, double Balance)
{
    public double Withdrawn => Flows.Withdrawn;
    public double Tax => Flows.Tax;
    public double Penalty => Flows.Penalty;
    public double Short => Flows.Short;
    public bool UnderBudget => Flows.Short > 1;
}

internal sealed record EngineResult(IReadOnlyList<EngineYear> Years, Pots AtRetirement);

internal static class RetirementEngine
{
    public static int AgeOn(DateOnly birthDate, DateOnly date)
    {
        var age = date.Year - birthDate.Year;
        return date < birthDate.AddYears(age) ? age - 1 : age;
    }

    // Without steps everything is in stocks; before the first step the first step applies.
    public static decimal StockShare(IReadOnlyList<AllocationStep> steps, int age)
    {
        if (steps.Count == 0)
            return 1m;

        var step = steps.Where(s => s.Age <= age).MaxBy(s => s.Age) ?? steps.MinBy(s => s.Age)!;
        return step.StockPercentage / 100;
    }

    public static decimal ReturnAt(IReadOnlyList<AllocationStep> steps, decimal stocks, decimal bonds, int age)
    {
        var share = StockShare(steps, age);
        return share * stocks + (1 - share) * bonds;
    }

    public static IReadOnlyList<EnginePeriod> Periods(EnginePlan plan)
    {
        var periods = new List<EnginePeriod>();
        var start = plan.Today;
        var last = Math.Max(plan.PlanToAge, plan.RetirementAge + 1);

        for (var age = AgeOn(plan.BirthDate, plan.Today); age < last; age++)
        {
            var end = plan.BirthDate.AddYears(age + 1);
            var fraction = start == plan.BirthDate.AddYears(age) ? 1 : (end.DayNumber - start.DayNumber) / 365.25;
            var saving = age < plan.RetirementAge && age < plan.StopAge;
            periods.Add(new EnginePeriod(age, start, end, fraction,
                saving ? plan.Contributions(start, end) : default,
                age < plan.RetirementAge ? 0 : plan.Spending(age)));
            start = end;
        }

        return periods;
    }

    // Yearly returns as fractions, blended by the allocation step for each age.
    public static double[] Returns(EnginePlan plan, IReadOnlyList<EnginePeriod> periods)
        => [.. periods.Select(p => (double)ReturnAt(plan.Allocation, plan.Assumptions.StockReturnPercentage,
            plan.Assumptions.BondReturnPercentage, p.Age) / 100)];

    public static EngineResult Run(EnginePlan plan)
    {
        var periods = Periods(plan);
        return Simulate(plan, periods, Returns(plan, periods));
    }

    public static EngineResult Simulate(EnginePlan plan, IReadOnlyList<EnginePeriod> periods, IReadOnlyList<double> returns)
    {
        var pots = plan.Balances.Clone();
        var years = new EngineYear[periods.Count];
        Pots? atRetirement = null;
        var previousReturn = 0d;

        for (var i = 0; i < periods.Count; i++)
        {
            var period = periods[i];
            var retired = period.Age >= plan.RetirementAge;
            if (retired && atRetirement is null)
            {
                atRetirement = pots.Clone();
                if (!Withdrawals.RuleOf55Applies(plan.RetirementAge))
                    pots.MoveCurrent401kToPreTax();
            }

            var before = pots.Total;
            var rate = returns[i];
            pots.Grow(period.Fraction == 1 ? 1 + rate : Math.Pow(1 + rate, period.Fraction));
            var growth = pots.Total - before;

            double added = 0;
            Flows flows = default;

            if (!retired)
            {
                added = period.Added.Total;
                pots.Add(period.Added);
            }
            else
            {
                var cut = previousReturn < 0 ? 1 - plan.DownYearCut : 1;
                var spending = period.Spending * cut;
                var gross = spending > 0 ? 0 : atRetirement!.Total * (double)plan.Assumptions.WithdrawalRatePercentage / 100 * cut;
                flows = Withdrawals.Take(plan, pots, period.Age, spending, gross, period.Fraction, convert: true);
            }

            previousReturn = rate;
            years[i] = new EngineYear(period.Age, period.Start, period.End, added, growth, flows, pots.Total);
        }

        return new EngineResult(years, atRetirement ?? pots);
    }

    // The first retired year taken from these pots, without conversions. Used to size targets.
    public static Flows FirstYear(EnginePlan plan, Pots pots, double spending, double gross)
    {
        var copy = pots.Clone();
        if (!Withdrawals.RuleOf55Applies(plan.RetirementAge))
            copy.MoveCurrent401kToPreTax();

        return Withdrawals.Take(plan, copy, plan.RetirementAge, spending, gross, 1, convert: false);
    }
}
