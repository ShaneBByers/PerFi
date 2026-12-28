namespace PerFi.Domain.Entities.Insights;

// Many retirements with random yearly returns. Amounts are in today's dollars and rates are 0 to 100.
// SuccessRate is the share of runs with no year under budget.
public sealed record SimulationResult(
    int Runs,
    int RetireAge,
    RetirementAssumptions Assumptions,
    decimal SuccessRate,
    decimal Ending10,
    decimal Ending50,
    decimal Ending90,
    IReadOnlyList<PercentilePoint> ByAge,
    IReadOnlyList<SimulationOrder> Orders,
    IReadOnlyList<SimulationRun> Examples);

// Balances at the age reached. At the 10th percentile, 9 in 10 runs have more.
public sealed record PercentilePoint(int Age, decimal P10, decimal P50, decimal P90);

public sealed record SimulationOrder(WithdrawalOrder Order, decimal SuccessRate, decimal Median);

// The run whose ending balance sits at the percentile.
public sealed record SimulationRun(int Percentile, IReadOnlyList<SimulationYear> Years);

public sealed record SimulationYear(int Age, decimal Return, decimal Withdrawn, decimal Tax, decimal Short, decimal Balance);
