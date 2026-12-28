using PerFi.Application.Services.Retirement;
using PerFi.Domain.Entities;
using PerFi.Domain.Entities.Insights;

namespace PerFi.Application.Services.Insights;

// Built from the same calculators as the other screens, so the numbers agree.
internal static class HomeCalculator
{
    private const int Movers = 3;

    public static HomeOverview Calculate(FinanceData data, EntryRange range)
    {
        var ledger = new Ledger(data);
        var baseline = ledger.Baseline(range);
        var form = UpdateFormCalculator.Calculate(data, null, DraftSource.LastEntry);
        var year = SavingsCalculator.Contributions(data, null);
        var spending = SpendingCalculator.Summary(data, null);
        var retirement = RetirementCalculator.Overview(data);

        DateOnly? lastEntry = ledger.Count == 0 ? null : ledger.Dates[ledger.Last];
        DateOnly? due = lastEntry is null || data.Configuration is null ? null : PaySchedule.NextPayDate(data.Configuration, lastEntry.Value);

        return new HomeOverview(
            new HomeUpdate(lastEntry, due, form.Draft.Where(d => AccountKindMap.IsInvested(d.Kind)).Sum(d => d.Amount)),
            ledger.Total(ledger.Last),
            ledger.Count == 0 ? null : ledger.Dates[baseline],
            ledger.Changes(baseline, ledger.Last),
            new HomeInvested(year.Year, year.SoFar.Total, year.FullYear.Total, year.FullYear.YourRate, year.FullYear.TotalRate),
            new HomeSpending(spending.Month, spending.Total, spending.Difference, SpendingCalculator.Movers(spending, Movers)),
            new HomeRetirement(retirement.RetirementAge, retirement.Value, retirement.IncomeVsSalary,
                retirement.StopInvesting?.BudgetAge, retirement.StopInvesting?.SalaryAge,
                AllocationCalculator.Status(data, ledger).Rebalance));
    }
}
