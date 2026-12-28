using PerFi.Application.Services.Insights;
using PerFi.Domain.Entities;
using PerFi.Domain.Entities.Insights;

namespace PerFi.Application.Services.Retirement;

// Values typed into What if. Null keeps the plan, budget or saved assumption.
public sealed record WhatIf(
    int? RetireAge = null,
    decimal? MonthlyAmount = null,
    int? StopAge = null,
    decimal? Spending = null,
    decimal? StockReturn = null,
    decimal? BondReturn = null);

// Turns the recorded data into engine inputs. Counts invested accounts only.
internal static class RetirementCalculator
{
    public static RetirementOverview Overview(FinanceData data, WhatIf? whatIf = null)
    {
        if (data.Configuration is not { } configuration)
        {
            return new RetirementOverview(false, 0, 0, 0, 0, 0, null, [], [], [], 0, null,
                new RetirementInputs(0, 0, null, 0, null, 0, 0), []);
        }

        var ledger = new Ledger(data);
        var (plan, inputs) = Plan(data, ledger, configuration, whatIf ?? new WhatIf());
        var result = RetirementEngine.Run(plan);
        var value = result.AtRetirement.Total;
        var income = value * plan.WithdrawalRatePercentage / 100;
        var salary = SalaryInTodaysDollars(data, configuration, configuration.BirthDate.AddYears(plan.RetirementAge));

        List<AgePoint> history = [.. Enumerable.Range(0, ledger.Count)
            .Select(i => new AgePoint(FractionalAge(configuration, ledger.Dates[i]), ledger.Dates[i], ledger.Total(i, a => a.IsInvested)))];

        List<AgePoint> projection =
        [
            new AgePoint(FractionalAge(configuration, data.Today), data.Today, plan.Balances.Total),
            .. result.Years.Select(y => new AgePoint(y.Age + 1, y.End, y.Balance))
        ];

        return new RetirementOverview(
            true,
            plan.RetirementAge,
            value,
            plan.WithdrawalRatePercentage,
            income,
            salary,
            salary > 0 ? income / salary * 100 : null,
            history,
            projection,
            [.. result.Years.Select(y => new RetirementYear(y.Age, y.Start.Year, y.Added, y.Growth, y.Withdrawn, y.Tax, y.Balance))],
            result.Years.Count(y => y.Short > 1),
            StopInvesting(plan, result, inputs.CurrentAge, salary),
            inputs,
            Untaxed(data, ledger));
    }

    public static RetirementBudget Budget(FinanceData data)
    {
        if (data.Configuration is not { } configuration)
            return BudgetCalculator.Build(data, 65, null, []);

        var ledger = new Ledger(data);
        var (plan, _) = Plan(data, ledger, configuration, new WhatIf());

        return BudgetCalculator.Build(data, configuration.RetirementAge, RetirementEngine.Run(plan).AtRetirement, Untaxed(data, ledger));
    }

    private static StopInvesting StopInvesting(EnginePlan plan, EngineResult full, int currentAge, decimal salary)
    {
        var points = new List<StopPoint>();
        for (var age = currentAge; age <= Math.Max(currentAge, plan.RetirementAge); age++)
        {
            // Nothing after retirement changes the value at retirement, so those years are skipped.
            var run = RetirementEngine.Run(plan with { StopAge = age, PlanToAge = plan.RetirementAge + 1 });
            points.Add(new StopPoint(age, run.AtRetirement.Total));
        }

        var rate = plan.WithdrawalRatePercentage / 100;
        var spending = plan.Spending(plan.RetirementAge);
        decimal? budgetNeed = spending > 0 ? RetirementEngine.BeforeTax(spending, full.AtRetirement) / rate : null;
        decimal? salaryNeed = salary > 0 ? salary / rate : null;

        int? FirstReaching(decimal? need) => need is null ? null : points.FirstOrDefault(p => p.Value >= need)?.Age;

        return new StopInvesting(budgetNeed, FirstReaching(budgetNeed), salaryNeed, FirstReaching(salaryNeed), points);
    }

    private static (EnginePlan, RetirementInputs) Plan(FinanceData data, Ledger ledger, UserConfiguration configuration, WhatIf whatIf)
    {
        var assumptions = data.Assumptions;
        var currentAge = RetirementEngine.AgeOn(configuration.BirthDate, data.Today);
        var retireAge = whatIf.RetireAge ?? configuration.RetirementAge;
        var stopAge = Math.Min(whatIf.StopAge ?? retireAge, retireAge);
        var stocks = whatIf.StockReturn ?? assumptions.StockReturnPercentage;
        var bonds = whatIf.BondReturn ?? assumptions.BondReturnPercentage;

        var invested = ledger.Accounts.Where(a => a.IsInvested).ToDictionary(a => a.Id);
        var balances = invested.Values.Aggregate(PotAmounts.Zero,
            (total, a) => total + PotAmounts.Of(PotOf(a.TaxTreatment), Math.Max(0, ledger.Balance(ledger.Last, a.Id))));

        var budget = BudgetCalculator.SpendingByAge(data);
        Func<int, decimal> spending = whatIf.Spending is { } custom ? _ => custom : budget;

        var plan = new EnginePlan(
            data.Today,
            configuration.BirthDate,
            retireAge,
            assumptions.PlanToAge,
            stopAge,
            stocks,
            bonds,
            data.AllocationSteps,
            assumptions.SocialSecurityAnnualAmount,
            assumptions.SocialSecurityStartAge,
            assumptions.WithdrawalRatePercentage,
            balances,
            Contributions(data, configuration, invested, balances, whatIf.MonthlyAmount),
            spending);

        var shownSpending = spending(retireAge);
        return (plan, new RetirementInputs(retireAge, currentAge, whatIf.MonthlyAmount, stopAge,
            shownSpending > 0 ? shownSpending : null, stocks, bonds));
    }

    // Plan amounts on each payday, or a custom monthly amount split the way the plan splits it.
    private static Func<DateOnly, DateOnly, PotAmounts> Contributions(
        FinanceData data,
        UserConfiguration configuration,
        IReadOnlyDictionary<int, LedgerAccount> invested,
        PotAmounts balances,
        decimal? monthly)
    {
        var plans = data.Plans
            .Where(p => invested.ContainsKey(p.AccountId))
            .GroupBy(p => (p.AccountId, p.ContributorType))
            .Select(g => (Account: invested[g.Key.AccountId], Rows: (IReadOnlyList<AccountContributionPlan>)[.. g]))
            .ToList();
        var inflation = 1 + (double)configuration.ExpectedAnnualInflationPercentage / 100;
        var cache = new Dictionary<(DateOnly, DateOnly), PotAmounts>();

        PotAmounts Planned(DateOnly after, DateOnly through)
        {
            if (cache.TryGetValue((after, through), out var cached))
                return cached;

            var total = PotAmounts.Zero;
            if (plans.Count > 0)
            {
                foreach (var payDate in PaySchedule.PayDates(configuration, after.AddDays(1), through))
                {
                    var deflator = (decimal)Math.Pow(inflation, (payDate.DayNumber - data.Today.DayNumber) / 365.25);

                    foreach (var (account, rows) in plans)
                    {
                        if (account.IsClosedOn(payDate))
                            continue;

                        var amount = PaySchedule.PlanAmount(rows, data.Salaries, configuration, payDate) / deflator;
                        total += PotAmounts.Of(PotOf(account.TaxTreatment), amount);
                    }
                }
            }

            cache[(after, through)] = total;
            return total;
        }

        if (monthly is not { } amountPerMonth)
            return Planned;

        return (after, through) =>
        {
            var amount = amountPerMonth * 12 * (through.DayNumber - after.DayNumber) / 365.25m;
            var shares = Planned(after, through);
            if (shares.Total <= 0)
                shares = balances;

            return shares.Total > 0 ? shares.Scale(amount / shares.Total) : PotAmounts.Of(Pot.PreTax, amount);
        };
    }

    private static Pot PotOf(TaxTreatment? treatment) => treatment switch
    {
        TaxTreatment.Roth or TaxTreatment.HSA => Pot.TaxFree,
        TaxTreatment.Taxable => Pot.Taxable,
        _ => Pot.PreTax
    };

    // Open invested accounts with no tax treatment are counted as pre-tax and flagged.
    private static List<string> Untaxed(FinanceData data, Ledger ledger)
        => [.. ledger.Accounts
            .Where(a => a.IsInvested && a.TaxTreatment is null && !a.IsClosedOn(data.Today))
            .Select(a => a.Name)];

    private static decimal SalaryInTodaysDollars(FinanceData data, UserConfiguration configuration, DateOnly date)
    {
        if (data.Salaries.Count == 0)
            return 0;

        var salary = PaySchedule.SalaryAt(data.Salaries, configuration, date);
        var years = Math.Max(0, date.DayNumber - data.Today.DayNumber) / 365.25;
        var inflation = Math.Pow(1 + (double)configuration.ExpectedAnnualInflationPercentage / 100, years);

        return salary / (decimal)inflation;
    }

    private static decimal FractionalAge(UserConfiguration configuration, DateOnly date)
        => Math.Round((date.DayNumber - configuration.BirthDate.DayNumber) / 365.25m, 2);
}
