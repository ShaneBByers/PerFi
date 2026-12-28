namespace PerFi.Domain.Entities.Insights;

public sealed record NetWorthSummary(
    DateOnly? LatestDate,
    DateOnly? BaselineDate,
    decimal NetWorth,
    ChangeBreakdown Change,
    IReadOnlyList<DateOnly> Dates,
    IReadOnlyList<GroupSeries> Groups,
    IReadOnlyList<MilestoneLevel> Milestones);

public sealed record GroupSeries(
    AccountGroup Group,
    IReadOnlyList<decimal> Values,
    decimal Now,
    decimal Then,
    decimal? Percent,
    IReadOnlyList<AccountAmount> Accounts);

public sealed record InvestmentsSummary(
    DateOnly? LatestDate,
    DateOnly? BaselineDate,
    decimal Invested,
    ChangeBreakdown Total,
    IReadOnlyList<InvestmentStep> Steps,
    IReadOnlyList<InvestmentKindRow> Kinds);

public sealed record InvestmentStep(DateOnly Date, ChangeBreakdown Change);

public sealed record InvestmentKindRow(AccountKind Kind, decimal Balance, ChangeBreakdown Change, IReadOnlyList<AccountAmount> Accounts);

public sealed record HistorySummary(
    DateOnly? BaselineDate,
    int TrendStart,
    IReadOnlyList<HistoryEntry> Entries,
    IReadOnlyList<HistoryRow> Groups,
    HistoryRow NetWorth);

public sealed record HistoryEntry(int Id, DateOnly Date);

// Values, Changes and Recorded line up with HistorySummary.Entries. Recorded is false for a carried balance.
public sealed record HistoryRow(
    string Name,
    AccountGroup? Group,
    int? AccountId,
    IReadOnlyList<decimal> Values,
    IReadOnlyList<decimal> Changes,
    IReadOnlyList<bool> Recorded,
    decimal Change,
    decimal? Percent,
    IReadOnlyList<HistoryRow> Accounts);
