namespace PerFi.Domain.Entities.Insights;

public sealed record RetirementBudget(
    int RetirementAge,
    int MonthsOfData,
    decimal Today,
    decimal Retired,
    RetirementIncome? Income,
    IReadOnlyList<BudgetGroup> Groups,
    IReadOnlyList<ExtraExpense> Extras);

public sealed record BudgetGroup(string Name, decimal Today, decimal Retired, IReadOnlyList<BudgetLine> Lines);

// Retired is the yearly amount; IsCustom means it was edited rather than copied from the last 12 months.
public sealed record BudgetLine(int CategoryId, string Name, decimal Today, decimal Retired, bool IsCustom, int? StartAge, int? EndAge);

// Yearly income at retirement. ShareUsed is the budget as a percentage of after-tax income.
public sealed record RetirementIncome(
    decimal BeforeTax,
    decimal SocialSecurity,
    decimal Tax,
    decimal Penalty,
    decimal AfterTax,
    decimal Surplus,
    decimal? ShareUsed,
    IReadOnlyList<string> UntaxedAccounts);
