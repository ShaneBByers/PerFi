using PerFi.Domain.Entities;

namespace PerFi.Application.Services.Retirement;

// How withdrawals are taxed. Roth and HSA money both come out tax-free here.
internal enum Pot
{
    PreTax,
    TaxFree,
    Taxable
}

internal sealed record PotAmounts(decimal PreTax, decimal TaxFree, decimal Taxable)
{
    public static readonly PotAmounts Zero = new(0, 0, 0);

    public decimal Total => PreTax + TaxFree + Taxable;

    public static PotAmounts Of(Pot pot, decimal amount) => pot switch
    {
        Pot.PreTax => new(amount, 0, 0),
        Pot.TaxFree => new(0, amount, 0),
        _ => new(0, 0, amount)
    };

    public static PotAmounts operator +(PotAmounts a, PotAmounts b) => new(a.PreTax + b.PreTax, a.TaxFree + b.TaxFree, a.Taxable + b.Taxable);

    public PotAmounts Scale(decimal factor) => new(PreTax * factor, TaxFree * factor, Taxable * factor);
}

// Everything is in today's dollars and returns are after inflation.
internal sealed record EnginePlan(
    DateOnly Today,
    DateOnly BirthDate,
    int RetirementAge,
    int PlanToAge,
    int StopAge,
    decimal StockReturnPercentage,
    decimal BondReturnPercentage,
    IReadOnlyList<AllocationStep> Allocation,
    decimal SocialSecurityAnnualAmount,
    int SocialSecurityStartAge,
    decimal WithdrawalRatePercentage,
    PotAmounts Balances,
    // Contributions dated after the first date and on or before the second.
    Func<DateOnly, DateOnly, PotAmounts> Contributions,
    // Yearly after-tax spending at an age. Zero withdraws the withdrawal rate instead.
    Func<int, decimal> Spending);

// Age is the age during the year; Balance is at its end.
internal sealed record EngineYear(
    int Age, DateOnly Start, DateOnly End, decimal Added, decimal Growth, decimal Withdrawn, decimal Tax,
    decimal Short, decimal Balance);

internal sealed record EngineResult(IReadOnlyList<EngineYear> Years, PotAmounts AtRetirement);

internal static class RetirementEngine
{
    // Half of each taxable withdrawal is treated as gain.
    private const decimal GainShare = 0.5m;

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

    public static decimal TaxOn(decimal gross, PotAmounts mix, decimal socialSecurity = 0)
    {
        var total = mix.Total;
        var preTax = total > 0 ? gross * mix.PreTax / total : gross;
        var taxable = total > 0 ? gross * mix.Taxable / total : 0;
        return FederalTax.Tax(preTax, taxable * GainShare, socialSecurity);
    }

    // The withdrawal before tax that leaves the given amount after tax, drawn pro rata from the mix.
    public static decimal BeforeTax(decimal afterTax, PotAmounts mix, decimal socialSecurity = 0)
    {
        var gross = Math.Max(0, afterTax - socialSecurity);
        for (var i = 0; i < 100; i++)
        {
            var next = Math.Max(0, afterTax - socialSecurity + TaxOn(gross, mix, socialSecurity));
            if (Math.Abs(next - gross) < 0.005m)
                return next;
            gross = next;
        }

        return gross;
    }

    public static EngineResult Run(EnginePlan plan)
    {
        var pots = plan.Balances;
        var years = new List<EngineYear>();
        PotAmounts? atRetirement = null;
        var start = plan.Today;
        var last = Math.Max(plan.PlanToAge, plan.RetirementAge + 1);

        for (var age = AgeOn(plan.BirthDate, plan.Today); age < last; age++)
        {
            var end = plan.BirthDate.AddYears(age + 1);
            // The first year runs from today to the next birthday; the rest are whole years.
            var fraction = start == plan.BirthDate.AddYears(age) ? 1m : (end.DayNumber - start.DayNumber) / 365.25m;
            var retired = age >= plan.RetirementAge;
            if (retired)
                atRetirement ??= pots;

            var before = pots.Total;
            var rate = ReturnAt(plan.Allocation, plan.StockReturnPercentage, plan.BondReturnPercentage, age);
            pots = pots.Scale(fraction == 1m ? 1 + rate / 100 : (decimal)Math.Pow(1 + (double)rate / 100, (double)fraction));
            var growth = pots.Total - before;

            decimal added = 0, withdrawn = 0, tax = 0, shortfall = 0;

            if (!retired)
            {
                if (age < plan.StopAge)
                {
                    var contributions = plan.Contributions(start, end);
                    added = contributions.Total;
                    pots += contributions;
                }
            }
            else
            {
                var benefit = age >= plan.SocialSecurityStartAge ? plan.SocialSecurityAnnualAmount : 0;
                var spending = plan.Spending(age);
                var gross = spending > 0
                    ? BeforeTax(spending, pots, benefit)
                    : atRetirement!.Total * plan.WithdrawalRatePercentage / 100;

                tax = TaxOn(gross, pots, benefit) * fraction;
                var wanted = gross * fraction;
                withdrawn = Math.Min(wanted, pots.Total);
                shortfall = wanted - withdrawn;
                if (pots.Total > 0)
                    pots = pots.Scale(1 - withdrawn / pots.Total);
            }

            years.Add(new EngineYear(age, start, end, added, growth, withdrawn, tax, shortfall, pots.Total));
            start = end;
        }

        return new EngineResult(years, atRetirement ?? pots);
    }
}
