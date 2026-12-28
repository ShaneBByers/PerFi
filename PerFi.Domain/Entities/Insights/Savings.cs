namespace PerFi.Domain.Entities.Insights;

public sealed record ContributionsYear(
    int Year,
    IReadOnlyList<int> Years,
    bool InProgress,
    int Paychecks,
    ContributionTotals SoFar,
    ContributionTotals FullYear,
    IReadOnlyList<PacePoint> Pace,
    IReadOnlyList<LimitStatus> Limits,
    IReadOnlyList<MonthContributions> Months,
    IReadOnlyList<YearContributions> ByYear,
    IReadOnlyList<KindContributions> Kinds,
    IReadOnlyList<ContributionEntry> Entries,
    decimal SavingsBalance,
    decimal SavingsAdded,
    decimal? YourRateGoal,
    decimal? TotalRateGoal);

// Rates are percentages of gross pay, and null when gross pay is unknown.
public sealed record ContributionTotals(
    decimal You,
    decimal Employer,
    decimal Total,
    decimal? Gross,
    decimal? YourRate,
    decimal? EmployerRate,
    decimal? TotalRate);

public sealed record PacePoint(DateOnly PayDate, decimal? LastYear, decimal? ThisYear, decimal? Projected);

// Remaining is the limit less the full-year figure; negative means over.
public sealed record LimitStatus(AccountKind Kind, decimal Used, decimal? Limit, decimal? Remaining);

public sealed record MonthContributions(int Month, IReadOnlyList<KindAmount> Kinds);

public sealed record KindAmount(AccountKind Kind, decimal Amount);

public sealed record YearContributions(int Year, decimal You, decimal Employer, decimal? YourRate);

public sealed record KindContributions(AccountKind Kind, decimal You, decimal Employer, decimal FullYear);

public sealed record PlanOverview(
    decimal YouPerYear,
    decimal EmployerPerYear,
    decimal TotalPerYear,
    decimal SavingsPerYear,
    IReadOnlyList<PlanLine> Lines,
    IReadOnlyList<PlanAccount> Accounts);

public sealed record PlanLine(
    int AccountId,
    string AccountName,
    AccountKind Kind,
    ContributionContributorType Contributor,
    AccountContributionPlan? Current,
    AccountContributionPlan? Next,
    decimal PerPaycheck,
    decimal PerYear,
    IReadOnlyList<AccountContributionPlan> Rows,
    bool IsClosed = false);

public sealed record PlanAccount(int AccountId, string Name, AccountKind Kind);

public sealed record PlanPreview(decimal PerPaycheck, decimal PerYear, AccountKind Kind, decimal? Limit, decimal LimitUsed);
