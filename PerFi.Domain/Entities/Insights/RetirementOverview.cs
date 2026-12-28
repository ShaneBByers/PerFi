namespace PerFi.Domain.Entities.Insights;

// Every amount is in today's dollars except History, which is what was recorded.
public sealed record RetirementOverview(
    bool HasConfiguration,
    int RetirementAge,
    decimal Value,
    decimal WithdrawalRate,
    decimal Income,
    decimal Salary,
    decimal? IncomeVsSalary,
    IReadOnlyList<AgePoint> History,
    IReadOnlyList<AgePoint> Projection,
    IReadOnlyList<RetirementYear> Years,
    int YearsShort,
    StopInvesting? StopInvesting,
    RetirementInputs Inputs,
    IReadOnlyList<string> UntaxedAccounts,
    // The assumptions this result came from.
    RetirementAssumptions Assumptions);

public sealed record AgePoint(decimal Age, DateOnly Date, decimal Value);

public sealed record RetirementYear(
    int Age, int Year, decimal Added, decimal Growth, decimal Withdrawn, decimal Tax, decimal Penalty, decimal Balance);

// The values the projection used. Spending is yearly and after tax; null when nothing is entered.
public sealed record RetirementInputs(
    int RetireAge,
    int CurrentAge,
    decimal? MonthlyAmount,
    int StopAge,
    decimal? Spending,
    decimal StockReturn,
    decimal BondReturn);

// The earliest age contributions can stop and still reach each target at retirement. Null age: not yet.
public sealed record StopInvesting(
    decimal? BudgetNeed,
    int? BudgetAge,
    decimal? SalaryNeed,
    int? SalaryAge,
    IReadOnlyList<StopPoint> Points);

public sealed record StopPoint(int Age, decimal Value);
