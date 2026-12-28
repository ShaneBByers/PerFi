namespace PerFi.Domain.Entities.Insights;

// Months are the first day of each month.
public sealed record SpendingSummary(
    DateOnly? Month,
    IReadOnlyList<DateOnly> Months,
    decimal Total,
    decimal? Usual,
    decimal? Difference,
    IReadOnlyList<SpendingGroup> Groups);

public sealed record SpendingGroup(int Id, string Name, SpendingLine Summary, IReadOnlyList<SpendingCategory> Categories);

public sealed record SpendingCategory(int Id, string Name, SpendingLine Summary);

public sealed record SpendingLine(decimal Amount, decimal? Usual, decimal? Difference, IReadOnlyList<DatedValue> Recent);
