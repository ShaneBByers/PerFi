namespace PerFi.Domain.Entities.Insights;

// Actual stock share of invested accounts against the plan for today's age. Percents are 0 to 100.
// Coverage is the share of invested money whose stock share is entered.
public sealed record AllocationStatus(
    decimal? Stocks,
    decimal? Plan,
    decimal? Difference,
    decimal Coverage,
    bool Rebalance,
    IReadOnlyList<AllocationAccount> Accounts);

public sealed record AllocationAccount(int AccountId, string Name, decimal Balance, decimal? Stocks, decimal? Difference);
