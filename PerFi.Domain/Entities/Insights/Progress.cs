namespace PerFi.Domain.Entities.Insights;

public enum MilestoneSeries
{
    NetWorth,
    Invested,
    Retirement,
    Health,
    Investing
}

public sealed record MilestoneSummary(
    MilestoneSeries Series,
    IReadOnlyList<MilestoneLevel> Levels,
    IReadOnlyList<DatedRow> Birthdays,
    IReadOnlyList<DatedRow> NewYears,
    MilestoneRecords? Records);

public sealed record MilestoneLevel(decimal Level, DateOnly Date, int? Age, int? MonthsTaken, bool IsEstimate);

// Number is the age for birthdays and the year for January 1.
public sealed record DatedRow(int Number, DateOnly EntryDate, decimal Value, decimal? Change);

public sealed record MilestoneRecords(DatedValue? BestEntry, DatedValue? BestMarket, DatedValue? WorstMarket, decimal You, decimal Market);

public enum UpcomingType
{
    Plan,
    Level,
    Debt,
    Age
}

public enum AgeEvent
{
    RuleOf55,
    EarlyWithdrawal,
    SocialSecurity,
    Medicare,
    RequiredDistributions
}

public sealed record UpcomingSummary(IReadOnlyList<UpcomingItem> NextYear, IReadOnlyList<UpcomingItem> Later);

public sealed record UpcomingItem(
    DateOnly Date,
    UpcomingType Type,
    int? Age,
    string? AccountName = null,
    ContributionContributorType? Contributor = null,
    AccountContributionPlan? Plan = null,
    MilestoneSeries? Series = null,
    decimal? Level = null,
    AgeEvent? AgeEvent = null);

public sealed record YearsSummary(DateOnly? FirstEntry, IReadOnlyList<YearRow> Years);

public sealed record YearRow(
    int Year,
    bool IsCurrent,
    decimal Start,
    decimal End,
    ChangeBreakdown Change,
    decimal? YourRate,
    decimal? TotalRate,
    decimal? Spending,
    decimal? BestEntry,
    decimal? WorstEntry);

public sealed record DebtSummary(
    decimal? TotalOwed,
    decimal? PaidSinceTracking,
    decimal? PropertyLessMortgage,
    IReadOnlyList<LoanSummary> Loans);

public sealed record LoanSummary(
    int AccountId,
    string Name,
    AccountKind Kind,
    decimal Owed,
    decimal Paid,
    decimal? PercentPaid,
    decimal LargestOwed,
    DateOnly? PaidOff,
    DateOnly? Estimate,
    decimal? MonthlyPace,
    IReadOnlyList<DatedValue> Series);
