namespace PerFi.Blazor.Contracts;

// Mirrors the read models in PerFi.Domain. Enum ordinals are the wire format and must stay in sync.
public enum AccountKind
{
    Other = 0,
    Plan401k = 1,
    IRA = 2,
    HSA = 3,
    Brokerage = 4,
    Savings = 5,
    Checking = 6,
    Asset = 7,
    Mortgage = 8,
    Loan = 9,
    CreditCard = 10
}

public enum AccountGroup { Retirement, HSA, Brokerage, Assets, Debt, Checking, Savings, Other }

public enum TaxTreatment { PreTax = 1, Roth = 2, HSA = 3, Taxable = 4 }

public sealed record ChangeBreakdown(
    decimal You, decimal Employer, decimal Other, decimal Market, decimal NewAccounts,
    decimal Assets, decimal Debt, decimal Checking, decimal Savings, decimal OtherAccounts, decimal Net);

public sealed record DatedValue(DateOnly Date, decimal Value);

public sealed record AccountAmount(int AccountId, string Name, decimal Balance, decimal Change);

public sealed record ContributionEntry(
    int Id, DateOnly Date, decimal Amount, ContributionContributorType Contributor, int AccountId, string AccountName, AccountKind Kind);

// Home
public sealed record HomeOverview(
    HomeUpdate Update, decimal NetWorth, DateOnly? BaselineDate, ChangeBreakdown Change, HomeInvested Invested, HomeSpending Spending,
    HomeRetirement Retirement);

public sealed record HomeRetirement(int Age, decimal Value, decimal? IncomeVsSalary, int? BudgetStopAge, int? SalaryStopAge, bool Rebalance);

public sealed record AllocationStatus(
    decimal? Stocks, decimal? Plan, decimal? Difference, decimal Coverage, bool Rebalance, IReadOnlyList<AllocationAccount> Accounts);

public sealed record AllocationAccount(int AccountId, string Name, decimal Balance, decimal? Stocks, decimal? Difference);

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
    decimal SavingsBalance, decimal SavingsAdded, decimal? YourRateGoal, decimal? TotalRateGoal);

public enum PaycheckType { Regular, Bonus }

public enum DeductionType { FederalTax, StateTax, SocialSecurity, Medicare, Other }

public sealed record PaycheckDeduction(DeductionType Type, decimal Amount);

public sealed record SavePaycheckRequest(
    DateOnly PayDate, PaycheckType Type, decimal GrossAmount, IReadOnlyList<PaycheckDeduction> Deductions,
    IReadOnlyList<PaycheckContributionRequest>? Contributions = null, IReadOnlyList<int>? UnlinkedContributionIds = null);

public sealed record PaycheckContributionRequest(
    int AccountId, ContributionContributorType Contributor, decimal Amount, DateOnly? Date, int? Id = null);

public sealed record SaveUpdateRequest(
    Guid SaveId, DateOnly Date, IReadOnlyDictionary<int, decimal> AccountIdToBalanceMap,
    IReadOnlyList<SavePaycheckRequest> Paychecks, IReadOnlyList<CreateContributionRequest> Contributions);

public sealed record PaycheckYear(
    int Year, IReadOnlyList<int> Years, IReadOnlyList<PaycheckSummary> Paychecks, PaycheckBreakdown Total, decimal? TaxRate);

public sealed record PaycheckSummary(
    int Id, DateOnly PayDate, PaycheckType Type, PaycheckBreakdown Breakdown, IReadOnlyList<PaycheckDeduction> Deductions,
    IReadOnlyList<PaycheckContribution> Contributions, IReadOnlyList<ContributionEntry> Linkable);

public sealed record PaycheckContribution(
    int Id, int AccountId, string AccountName, AccountKind Kind, ContributionContributorType Contributor, decimal Amount,
    decimal? PlanAmount, bool IsRoth, DateOnly Date);

public sealed record PaycheckBreakdown(
    decimal Gross, decimal PreTax, decimal Taxes, decimal Roth, decimal Other, decimal TakeHome, decimal Invested, decimal Saved, decimal Employer);

public sealed record ContributionTotals(
    decimal You, decimal Employer, decimal Total, decimal? Gross, decimal? YourRate, decimal? EmployerRate, decimal? TotalRate);

public sealed record PacePoint(DateOnly PayDate, decimal? LastYear, decimal? ThisYear, decimal? Projected);

public sealed record LimitStatus(AccountKind Kind, decimal Used, decimal? Limit, decimal? Remaining);

public sealed record MonthContributions(int Month, IReadOnlyList<KindAmount> Kinds);

public sealed record KindAmount(AccountKind Kind, decimal Amount);

public sealed record YearContributions(int Year, decimal You, decimal Employer, decimal? YourRate);

public sealed record KindContributions(AccountKind Kind, decimal You, decimal Employer, decimal FullYear);

public sealed record PlanOverview(
    decimal YouPerYear, decimal EmployerPerYear, decimal TotalPerYear, decimal SavingsPerYear,
    IReadOnlyList<PlanLine> Lines, IReadOnlyList<PlanAccount> Accounts);

public sealed record PlanLine(
    int AccountId, string AccountName, AccountKind Kind, ContributionContributorType Contributor,
    AccountContributionPlanResponse? Current, AccountContributionPlanResponse? Next, decimal PerPaycheck, decimal PerYear,
    IReadOnlyList<AccountContributionPlanResponse> Rows, bool IsClosed);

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
    IReadOnlyList<DraftContribution> Draft, IReadOnlyList<ContributionEntry> Recorded,
    IReadOnlyList<DraftPaycheck> Paychecks, IReadOnlyList<RecordedPaycheck> RecordedPaychecks);

public sealed record DraftPaycheck(DateOnly PayDate, decimal? GrossAmount, IReadOnlyList<PaycheckDeduction> Deductions);

public sealed record RecordedPaycheck(int Id, DateOnly PayDate, PaycheckType Type, decimal GrossAmount);

public sealed record UpdateInstitution(string Name, IReadOnlyList<UpdateAccount> Accounts);

public sealed record UpdateAccount(int AccountId, string Name, AccountKind Kind, bool IsDebt, bool IsInvested, decimal? Previous, decimal? Saved);

public sealed record DraftContribution(
    int AccountId, string AccountName, AccountKind Kind, ContributionContributorType Contributor, DateOnly Date, decimal Amount,
    decimal? PlanAmount, bool FromPaycheck);

// Progress
public enum GoalMeasure { NetWorth, AllInvestments, RetirementAccounts, HSA, Brokerage, Savings, AccountBalance, DebtPayoff }

public enum UpcomingType { Plan, Level, Debt, Age, Goal }

public sealed record GoalProgress(
    int Id, string Name, GoalMeasure Measure, decimal TargetAmount, DateOnly? TargetDate, decimal Current, decimal Percent,
    bool Reached, DateOnly? Estimate, bool? OnTrack, int? AccountId, string? AccountName);

public sealed record SaveGoalRequest(string Name, GoalMeasure Measure, decimal TargetAmount, DateOnly? TargetDate, int? AccountId);

public enum AgeEvent { RuleOf55, EarlyWithdrawal, SocialSecurity, Medicare, RequiredDistributions }

public sealed record MilestoneSummary(
    GoalMeasure Series, IReadOnlyList<MilestoneLevel> Levels, IReadOnlyList<DatedRow> Birthdays,
    IReadOnlyList<DatedRow> NewYears, MilestoneRecords? Records);

public sealed record MilestoneLevel(decimal Level, DateOnly Date, int? Age, int? MonthsTaken, bool IsEstimate);

public sealed record DatedRow(int Number, DateOnly EntryDate, decimal Value, decimal? Change);

public sealed record MilestoneRecords(DatedValue? BestEntry, DatedValue? BestMarket, DatedValue? WorstMarket, decimal You, decimal Market);

public sealed record UpcomingSummary(IReadOnlyList<UpcomingItem> NextYear, IReadOnlyList<UpcomingItem> Later);

public sealed record UpcomingItem(
    DateOnly Date, UpcomingType Type, int? Age, string? AccountName, ContributionContributorType? Contributor,
    AccountContributionPlanResponse? Plan, GoalMeasure? Series, decimal? Level, AgeEvent? AgeEvent);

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
    bool HasConfiguration, int RetirementAge, decimal Value, decimal WithdrawalRate, decimal Income, decimal Salary,
    decimal? IncomeVsSalary, IReadOnlyList<AgePoint> History, IReadOnlyList<AgePoint> Projection,
    IReadOnlyList<RetirementYear> Years, int YearsShort, StopInvesting? StopInvesting, RetirementInputs Inputs,
    IReadOnlyList<string> UntaxedAccounts, RetirementAssumptions Assumptions);

public sealed record AgePoint(decimal Age, DateOnly Date, decimal Value);

public sealed record RetirementYear(
    int Age, int Year, decimal Added, decimal Growth, decimal Withdrawn, decimal Tax, decimal Penalty, decimal Balance);

public sealed record RetirementInputs(
    int RetireAge, int CurrentAge, decimal? MonthlyAmount, int StopAge, decimal? Spending, decimal StockReturn, decimal BondReturn);

public sealed record StopInvesting(decimal? BudgetNeed, int? BudgetAge, decimal? SalaryNeed, int? SalaryAge, IReadOnlyList<StopPoint> Points);

public sealed record StopPoint(int Age, decimal Value);

// Null fields keep the plan, budget or saved assumption.
public sealed record WhatIfRequest(
    int? RetireAge, decimal? MonthlyAmount, int? StopAge, decimal? Spending, decimal? StockReturn, decimal? BondReturn);

public sealed record RetirementBudget(
    int RetirementAge, int MonthsOfData, decimal Today, decimal Retired, RetirementIncome? Income,
    IReadOnlyList<BudgetGroup> Groups, IReadOnlyList<ExtraExpense> Extras);

public sealed record BudgetGroup(string Name, decimal Today, decimal Retired, IReadOnlyList<BudgetLine> Lines);

public sealed record BudgetLine(int CategoryId, string Name, decimal Today, decimal Retired, bool IsCustom, int? StartAge, int? EndAge);

public sealed record ExtraExpense(int Id, string Name, decimal YearlyAmount, int? StartAge, int? EndAge);

public sealed record SaveBudgetRequest(decimal YearlyAmount, int? StartAge, int? EndAge);

public sealed record SaveExtraExpenseRequest(string Name, decimal YearlyAmount, int? StartAge, int? EndAge);

public sealed record RetirementIncome(
    decimal BeforeTax, decimal SocialSecurity, decimal Tax, decimal Penalty, decimal AfterTax, decimal Surplus, decimal? ShareUsed,
    IReadOnlyList<string> UntaxedAccounts);

public sealed record SimulationRequest(
    int Runs, int? RetireAge, int? PlanToAge, decimal? Spending, decimal? StockPercentage, decimal? StockReturn,
    decimal? BondReturn, decimal? StockVolatility, decimal? BondVolatility, decimal? CrashPercentage, decimal? CutPercentage,
    decimal? SocialSecurityAmount, int? SocialSecurityStartAge, WithdrawalChoicesRequest Choices);

public sealed record SimulationResult(
    int Runs, int RetireAge, RetirementAssumptions Assumptions, decimal SuccessRate, decimal Ending10, decimal Ending50,
    decimal Ending90, IReadOnlyList<PercentilePoint> ByAge, IReadOnlyList<SimulationOrder> Orders,
    IReadOnlyList<SimulationRun> Examples);

public sealed record PercentilePoint(int Age, decimal P10, decimal P50, decimal P90);

public sealed record SimulationOrder(WithdrawalOrder Order, decimal SuccessRate, decimal Median);

public sealed record SimulationRun(int Percentile, IReadOnlyList<SimulationYear> Years);

public sealed record SimulationYear(int Age, decimal Return, decimal Withdrawn, decimal Tax, decimal Short, decimal Balance);

public sealed record RetirementScenario(
    int Id, string Name, int? RetireAge, int? StopAge, decimal? MonthlyAmount, decimal? Spending, decimal? StockReturn,
    decimal? BondReturn);

public sealed record SmallestAmount(
    int FromAge, int RetireAge, decimal Planned, decimal? MatchAmount, SmallestTarget? Budget, SmallestTarget? Salary);

public sealed record SmallestTarget(decimal Need, decimal? YearlyAmount);

public sealed record RetireAgeComparison(IReadOnlyList<RetireAgeOption> Options, RetirementAssumptions Assumptions);

public sealed record RetireAgeOption(
    int Age, bool IsPlan, decimal Invested, decimal Income, decimal Salary, decimal? IncomeVsSalary, bool RuleOf55,
    decimal YearsToFiftyNineAndAHalf, decimal ReachableTaxable, decimal ReachableRoth, decimal Reachable401k,
    decimal Reachable, decimal Needed, decimal Margin, decimal Penalties, int YearsShort);

public sealed record WithdrawalChoicesRequest(
    WithdrawalOrder? Order, decimal? Bracket, RothConversionMode? Conversion, decimal? ConversionAmount);

public sealed record WithdrawalPlan(
    RetirementAssumptions Assumptions, int RetireAge, PotBalances AtRetirement, IReadOnlyList<OrderResult> Orders,
    IReadOnlyList<WithdrawalYear> Years);

public sealed record PotBalances(decimal PreTax, decimal Roth, decimal Hsa, decimal Taxable, decimal Total);

public sealed record OrderResult(WithdrawalOrder Order, decimal Tax, decimal Penalties, decimal Left, int YearsShort);

public sealed record WithdrawalYear(
    int Age, int Year, decimal PreTax, decimal Taxable, decimal Roth, decimal Hsa, decimal Converted,
    decimal Tax, decimal Penalty, decimal Short, decimal Balance);

public enum FilingStatus { Single, MarriedFilingJointly }

public enum WithdrawalOrder { FillBracket, PreTaxFirst, TaxableFirst, Proportional }

public enum RothConversionMode { None, FillBracket, FixedAmount }

public sealed record RetirementAssumptions(
    decimal SocialSecurityAnnualAmount, int SocialSecurityStartAge, int PlanToAge, decimal WithdrawalRatePercentage,
    decimal StockReturnPercentage, decimal BondReturnPercentage, FilingStatus FilingStatus, decimal StateTaxPercentage,
    decimal BracketToFillPercentage, decimal AssumedBasisPercentage, decimal? FullMatchPercentage, decimal YearlyMedicalAmount,
    WithdrawalOrder WithdrawalOrder, RothConversionMode RothConversionMode, decimal? RothConversionAmount,
    decimal StockVolatilityPercentage, decimal BondVolatilityPercentage);

public sealed record AllocationStep(int Age, decimal StockPercentage);

public sealed record AllocationPoint(int Age, decimal StockPercentage, decimal ReturnPercentage);

public sealed record RetirementSettings(
    RetirementAssumptions Assumptions, IReadOnlyList<AllocationStep> Allocation, IReadOnlyList<AllocationPoint> Mix);
