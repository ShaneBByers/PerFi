namespace PerFi.Domain.Entities.Insights;

// Every amount is in today's dollars except History, which is what was recorded.
public sealed record RetirementOverview(
    bool HasConfiguration,
    int RetirementAge,
    decimal Value,
    decimal FourPercent,
    decimal Salary,
    decimal? IncomeVsSalary,
    IReadOnlyList<AgePoint> History,
    IReadOnlyList<AgePoint> Projection,
    IReadOnlyList<RetirementYear> Years);

public sealed record AgePoint(decimal Age, DateOnly Date, decimal Value);

public sealed record RetirementYear(int Age, int Year, decimal Added, decimal Growth, decimal Balance);
