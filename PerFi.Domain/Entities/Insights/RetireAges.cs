namespace PerFi.Domain.Entities.Insights;

// Retiring at different ages. Amounts are in today's dollars.
public sealed record RetireAgeComparison(IReadOnlyList<RetireAgeOption> Options, RetirementAssumptions Assumptions);

// Reachable is what can be taken at retirement without penalty, and Needed is what is spent before 59½.
// Margin is Reachable minus Needed, so below 0 is short.
public sealed record RetireAgeOption(
    int Age,
    bool IsPlan,
    decimal Invested,
    decimal Income,
    decimal Salary,
    decimal? IncomeVsSalary,
    bool RuleOf55,
    decimal YearsToFiftyNineAndAHalf,
    decimal ReachableTaxable,
    decimal ReachableRoth,
    decimal Reachable401k,
    decimal Reachable,
    decimal Needed,
    decimal Margin,
    decimal Penalties,
    int YearsShort);
