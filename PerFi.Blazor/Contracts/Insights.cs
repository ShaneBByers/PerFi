namespace PerFi.Blazor.Contracts;

// Mirrors the read models in PerFi.Domain. Enum ordinals are the wire format and must stay in sync.
public enum AccountKind { Plan401k, Ira, Hsa, Brokerage, Hysa, Cash, Property, Mortgage, Loan, CreditCard, Other }

public enum AccountGroup { Retirement, Health, Investing, Property, Debt, Cash, Hysa, Other }

public sealed record ChangeBreakdown(
    decimal You, decimal Employer, decimal Other, decimal Market, decimal NewAccounts,
    decimal Property, decimal Debt, decimal Cash, decimal Hysa, decimal OtherAccounts, decimal Net);

public sealed record DatedValue(DateOnly Date, decimal Value);

public sealed record AccountAmount(int AccountId, string Name, decimal Balance, decimal Change);

public sealed record ContributionEntry(
    int Id, DateOnly Date, decimal Amount, ContributionContributorType Contributor, int AccountId, string AccountName, AccountKind Kind);

// Home
public sealed record HomeOverview(
    HomeUpdate Update, decimal NetWorth, DateOnly? BaselineDate, ChangeBreakdown Change, HomeInvested Invested, HomeSpending Spending);

public sealed record HomeUpdate(DateOnly? LastEntry, DateOnly? Due, decimal ToCopy);

public sealed record HomeInvested(int Year, decimal SoFar, decimal FullYear, decimal? YourRate, decimal? TotalRate);

public sealed record HomeSpending(DateOnly? Month, decimal Total, decimal? Difference, IReadOnlyList<SpendingMover> Movers);

public sealed record SpendingMover(string Name, decimal Amount, decimal Difference);

// Net worth
public sealed record NetWorthSummary(
    DateOnly? LatestDate, DateOnly? BaselineDate, decimal NetWorth, ChangeBreakdown Change,
    IReadOnlyList<DateOnly> Dates, IReadOnlyList<GroupSeries> Groups, IReadOnlyList<MilestoneLevel> Milestones);

public sealed record GroupSeries(
    AccountGroup Group, IReadOnlyList<decimal> Values, decimal Now, decimal Then, decimal? Percent, IReadOnlyList<AccountAmount> Accounts);

public sealed record InvestmentsSummary(
    DateOnly? LatestDate, DateOnly? BaselineDate, decimal Invested, ChangeBreakdown Total,
    IReadOnlyList<InvestmentStep> Steps, IReadOnlyList<InvestmentKindRow> Kinds);

public sealed record InvestmentStep(DateOnly Date, ChangeBreakdown Change);

public sealed record InvestmentKindRow(AccountKind Kind, decimal Balance, ChangeBreakdown Change, IReadOnlyList<AccountAmount> Accounts);

public sealed record HistorySummary(
    DateOnly? BaselineDate, int TrendStart, IReadOnlyList<HistoryEntry> Entries, IReadOnlyList<HistoryRow> Groups, HistoryRow NetWorth);

public sealed record HistoryEntry(int Id, DateOnly Date);

public sealed record HistoryRow(
    string Name, AccountGroup? Group, int? AccountId, IReadOnlyList<decimal> Values, IReadOnlyList<decimal> Changes,
    IReadOnlyList<bool> Recorded, decimal Change, decimal? Percent, IReadOnlyList<HistoryRow> Accounts);

// Savings
public sealed record ContributionsYear(
    int Year, IReadOnlyList<int> Years, bool InProgress, int Paychecks, ContributionTotals SoFar, ContributionTotals FullYear,
    IReadOnlyList<PacePoint> Pace, IReadOnlyList<LimitStatus> Limits, IReadOnlyList<MonthContributions> Months,
    IReadOnlyList<YearContributions> ByYear, IReadOnlyList<KindContributions> Kinds, IReadOnlyList<ContributionEntry> Entries,
    decimal HysaBalance, decimal HysaAdded);

public sealed record ContributionTotals(
    decimal You, decimal Employer, decimal Total, decimal? Gross, decimal? YourRate, decimal? EmployerRate, decimal? TotalRate);

public sealed record PacePoint(DateOnly PayDate, decimal? LastYear, decimal? ThisYear, decimal? Projected);

public sealed record LimitStatus(AccountKind Kind, decimal Used, decimal? Limit, decimal? Remaining);

public sealed record MonthContributions(int Month, IReadOnlyList<KindAmount> Kinds);

public sealed record KindAmount(AccountKind Kind, decimal Amount);

public sealed record YearContributions(int Year, decimal You, decimal Employer, decimal? YourRate);

public sealed record KindContributions(AccountKind Kind, decimal You, decimal Employer, decimal FullYear);

public sealed record PlanOverview(
    decimal YouPerYear, decimal EmployerPerYear, decimal TotalPerYear, decimal HysaPerYear,
    IReadOnlyList<PlanLine> Lines, IReadOnlyList<PlanAccount> Accounts);

public sealed record PlanLine(
    int AccountId, string AccountName, AccountKind Kind, ContributionContributorType Contributor,
    AccountContributionPlanResponse? Current, AccountContributionPlanResponse? Next, decimal PerPaycheck, decimal PerYear,
    IReadOnlyList<AccountContributionPlanResponse> Rows);

public sealed record PlanAccount(int AccountId, string Name, AccountKind Kind);

public sealed record PlanPreview(decimal PerPaycheck, decimal PerYear, AccountKind Kind, decimal? Limit, decimal LimitUsed);

// Spending
public sealed record SpendingSummary(
    DateOnly? Month, IReadOnlyList<DateOnly> Months, decimal Total, decimal? Usual, decimal? Difference, IReadOnlyList<SpendingGroup> Groups);

public sealed record SpendingGroup(int Id, string Name, SpendingLine Summary, IReadOnlyList<SpendingCategory> Categories);

public sealed record SpendingCategory(int Id, string Name, SpendingLine Summary);

public sealed record SpendingLine(decimal Amount, decimal? Usual, decimal? Difference, IReadOnlyList<DatedValue> Recent);

// Update
public sealed record UpdateForm(
    DateOnly Date, DateOnly? PreviousDate, int? ExistingEntryId, IReadOnlyList<UpdateInstitution> Institutions,
    IReadOnlyList<DraftContribution> Draft, IReadOnlyList<ContributionEntry> Recorded);

public sealed record UpdateInstitution(string Name, IReadOnlyList<UpdateAccount> Accounts);

public sealed record UpdateAccount(int AccountId, string Name, AccountKind Kind, bool IsDebt, bool IsInvested, decimal? Previous, decimal? Saved);

public sealed record DraftContribution(
    int AccountId, string AccountName, AccountKind Kind, ContributionContributorType Contributor, DateOnly Date, decimal Amount, decimal? PlanAmount);

// Progress
public enum MilestoneSeries { NetWorth, Invested, Retirement, Health, Investing }

public enum UpcomingType { Plan, Level, Debt, Age }

public enum AgeEvent { RuleOf55, EarlyWithdrawal, SocialSecurity, Medicare, RequiredDistributions }

public sealed record MilestoneSummary(
    MilestoneSeries Series, IReadOnlyList<MilestoneLevel> Levels, IReadOnlyList<DatedRow> Birthdays,
    IReadOnlyList<DatedRow> NewYears, MilestoneRecords? Records);

public sealed record MilestoneLevel(decimal Level, DateOnly Date, int? Age, int? MonthsTaken, bool IsEstimate);

public sealed record DatedRow(int Number, DateOnly EntryDate, decimal Value, decimal? Change);

public sealed record MilestoneRecords(DatedValue? BestEntry, DatedValue? BestMarket, DatedValue? WorstMarket, decimal You, decimal Market);

public sealed record UpcomingSummary(IReadOnlyList<UpcomingItem> NextYear, IReadOnlyList<UpcomingItem> Later);

public sealed record UpcomingItem(
    DateOnly Date, UpcomingType Type, int? Age, string? AccountName, ContributionContributorType? Contributor,
    AccountContributionPlanResponse? Plan, MilestoneSeries? Series, decimal? Level, AgeEvent? AgeEvent);

public sealed record YearsSummary(DateOnly? FirstEntry, IReadOnlyList<YearRow> Years);

public sealed record YearRow(
    int Year, bool IsCurrent, decimal Start, decimal End, ChangeBreakdown Change, decimal? YourRate, decimal? TotalRate,
    decimal? Spending, decimal? BestEntry, decimal? WorstEntry);

public sealed record DebtSummary(decimal? TotalOwed, decimal? PaidSinceTracking, decimal? PropertyLessMortgage, IReadOnlyList<LoanSummary> Loans);

public sealed record LoanSummary(
    int AccountId, string Name, AccountKind Kind, decimal Owed, decimal Paid, decimal? PercentPaid, decimal LargestOwed,
    DateOnly? PaidOff, DateOnly? Estimate, decimal? MonthlyPace, IReadOnlyList<DatedValue> Series);

// Retirement
public sealed record RetirementOverview(
    bool HasConfiguration, int RetirementAge, decimal Value, decimal FourPercent, decimal Salary, decimal? IncomeVsSalary,
    IReadOnlyList<AgePoint> History, IReadOnlyList<AgePoint> Projection, IReadOnlyList<RetirementYear> Years);

public sealed record AgePoint(decimal Age, DateOnly Date, decimal Value);

public sealed record RetirementYear(int Age, int Year, decimal Added, decimal Growth, decimal Balance);

public sealed record AccountTypeKind(int AccountTypeId, AccountKind Kind);
