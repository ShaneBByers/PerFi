namespace PerFi.Domain.Entities.Insights;

public sealed record HomeOverview(
    HomeUpdate Update,
    decimal NetWorth,
    DateOnly? BaselineDate,
    ChangeBreakdown Change,
    HomeInvested Invested,
    HomeSpending Spending);

public sealed record HomeUpdate(DateOnly? LastEntry, DateOnly? Due, decimal ToCopy);

public sealed record HomeInvested(int Year, decimal SoFar, decimal FullYear, decimal? YourRate, decimal? TotalRate);

public sealed record HomeSpending(DateOnly? Month, decimal Total, decimal? Difference, IReadOnlyList<SpendingMover> Movers);

public sealed record SpendingMover(string Name, decimal Amount, decimal Difference);
