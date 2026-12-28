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
                new RetirementInputs(0, 0, null, 0, null, 0, 0), [], data.Assumptions);
        }

        var model = new RetirementModel(data, configuration);
        var ledger = model.Ledger;
        var (plan, inputs) = Plan(data, model, configuration, whatIf ?? new WhatIf());
        var result = RetirementEngine.Run(plan);
        var rate = plan.Assumptions.WithdrawalRatePercentage;
        var value = Money(result.AtRetirement.Total);
        var income = value * rate / 100;
        var salary = model.SalaryInTodaysDollars(plan.RetirementAge);

        List<AgePoint> history = [.. Enumerable.Range(0, ledger.Count)
            .Select(i => new AgePoint(FractionalAge(configuration, ledger.Dates[i]), ledger.Dates[i], ledger.Total(i, a => a.IsInvested)))];

        List<AgePoint> projection =
        [
            new AgePoint(FractionalAge(configuration, data.Today), data.Today, Money(plan.Balances.Total)),
            .. result.Years.Select(y => new AgePoint(y.Age + 1, y.End, Money(y.Balance)))
        ];

        return new RetirementOverview(
            true,
            plan.RetirementAge,
            value,
            rate,
            income,
            salary,
            salary > 0 ? income / salary * 100 : null,
            history,
            projection,
            [.. result.Years.Select(y => new RetirementYear(y.Age, y.Start.Year, Money(y.Added), Money(y.Growth),
                Money(y.Withdrawn), Money(y.Tax), Money(y.Penalty), Money(y.Balance)))],
            result.Years.Count(y => y.UnderBudget),
            StopInvesting(plan, result, inputs.CurrentAge, salary),
            inputs,
            model.Untaxed,
            plan.Assumptions);
    }

    public static RetirementBudget Budget(FinanceData data)
    {
        if (data.Configuration is not { } configuration)
            return BudgetCalculator.Build(data, 65, null, null, []);

        var model = new RetirementModel(data, configuration);
        var (plan, _) = Plan(data, model, configuration, new WhatIf());

        return BudgetCalculator.Build(data, configuration.RetirementAge, plan, RetirementEngine.Run(plan).AtRetirement, model.Untaxed);
    }

    // The value at retirement that pays for spending at the withdrawal rate, with its tax and penalties.
    public static decimal NeedFor(EnginePlan plan, Pots atRetirement, double spending)
    {
        // Sized up so there is always enough to draw from, keeping the mix.
        var pots = atRetirement.Total > 0
            ? atRetirement.Scaled(Math.Max(1, spending * 30 / atRetirement.Total))
            : new Pots { PreTax = spending * 30 };
        var gross = RetirementEngine.FirstYear(plan, pots, spending, 0).Withdrawn;

        return Money(gross) / (plan.Assumptions.WithdrawalRatePercentage / 100);
    }

    private static StopInvesting StopInvesting(EnginePlan plan, EngineResult full, int currentAge, decimal salary)
    {
        var points = new List<StopPoint>();
        for (var age = currentAge; age <= Math.Max(currentAge, plan.RetirementAge); age++)
        {
            // Nothing after retirement changes the value at retirement, so those years are skipped.
            var run = RetirementEngine.Run(plan with { StopAge = age, PlanToAge = plan.RetirementAge + 1 });
            points.Add(new StopPoint(age, Money(run.AtRetirement.Total)));
        }

        var spending = plan.Spending(plan.RetirementAge);
        decimal? budgetNeed = spending > 0 ? NeedFor(plan, full.AtRetirement, spending) : null;
        decimal? salaryNeed = salary > 0 ? salary / (plan.Assumptions.WithdrawalRatePercentage / 100) : null;

        int? FirstReaching(decimal? need) => need is null ? null : points.FirstOrDefault(p => p.Value >= need)?.Age;

        return new StopInvesting(budgetNeed, FirstReaching(budgetNeed), salaryNeed, FirstReaching(salaryNeed), points);
    }

    private static (EnginePlan, RetirementInputs) Plan(
        FinanceData data, RetirementModel model, UserConfiguration configuration, WhatIf whatIf)
    {
        var currentAge = RetirementEngine.AgeOn(configuration.BirthDate, data.Today);
        var retireAge = whatIf.RetireAge ?? configuration.RetirementAge;
        var stopAge = Math.Min(whatIf.StopAge ?? retireAge, retireAge);
        var assumptions = data.Assumptions with
        {
            StockReturnPercentage = whatIf.StockReturn ?? data.Assumptions.StockReturnPercentage,
            BondReturnPercentage = whatIf.BondReturn ?? data.Assumptions.BondReturnPercentage
        };

        var plan = model.Plan(assumptions, retireAge, stopAge, whatIf.MonthlyAmount, whatIf.Spending);
        var shownSpending = whatIf.Spending ?? model.Budget(retireAge);

        return (plan, new RetirementInputs(retireAge, currentAge, whatIf.MonthlyAmount, stopAge,
            shownSpending > 0 ? shownSpending : null, assumptions.StockReturnPercentage, assumptions.BondReturnPercentage));
    }

    public static decimal Money(double value) => Math.Round((decimal)value, 2);

    private static decimal FractionalAge(UserConfiguration configuration, DateOnly date)
        => Math.Round((date.DayNumber - configuration.BirthDate.DayNumber) / 365.25m, 2);
}
