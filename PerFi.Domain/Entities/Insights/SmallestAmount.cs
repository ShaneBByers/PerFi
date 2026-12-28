namespace PerFi.Domain.Entities.Insights;

// The least you can put in each year from an age and still reach a target at retirement, keeping
// the whole employer match. Amounts are yearly, in today's dollars. MatchAmount is null when the
// full match isn't set, and Planned is what your plan puts in over the next year.
public sealed record SmallestAmount(
    int FromAge,
    int RetireAge,
    decimal Planned,
    decimal? MatchAmount,
    SmallestTarget? Budget,
    SmallestTarget? Salary);

// YearlyAmount is null when no amount gets there.
public sealed record SmallestTarget(decimal Need, decimal? YearlyAmount);
