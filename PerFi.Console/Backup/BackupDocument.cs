using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using PerFi.Domain.Entities;

namespace PerFi.Console.Backup;

// Full-fidelity, human-readable snapshot of one user's data, keyed by name (not DB id) so it can be
// edited by hand and restored into any database without caring what the original row IDs were.
public sealed record BackupDocument(
    string SchemaVersion,
    DateTimeOffset ExportedAtUtc,
    string Username,
    BackupUserConfiguration? UserConfiguration,
    IReadOnlyList<BackupSalaryProgression>? SalaryProgressions,
    IReadOnlyList<BackupInstitution> Institutions,
    IReadOnlyList<BackupFinanceSnapshot> FinanceSnapshots,
    IReadOnlyList<BackupTransactionCategoryGroup> TransactionCategoryGroups,
    IReadOnlyList<BackupTransaction> Transactions,
    IReadOnlyList<BackupContribution> Contributions)
{
    public const string CurrentSchemaVersion = "2.0";

    // Older files still import; anything they lack stays empty.
    public static readonly IReadOnlyList<string> SupportedSchemaVersions = ["1.1", "1.2", "1.3", "1.4", "1.5", "1.6", "1.7", "1.8", "1.9", CurrentSchemaVersion];

    public IReadOnlyList<BackupGoal>? Goals { get; init; }
    public RetirementAssumptions? RetirementAssumptions { get; init; }
    public IReadOnlyList<AllocationStep>? AllocationSteps { get; init; }
    public IReadOnlyList<BackupCategoryBudget>? CategoryBudgets { get; init; }
    public IReadOnlyList<BackupExtraExpense>? ExtraExpenses { get; init; }
    public IReadOnlyList<BackupPaycheck>? Paychecks { get; init; }
    public IReadOnlyList<BackupScenario>? RetirementScenarios { get; init; }
}

public sealed record BackupScenario(
    string Name,
    int? RetireAge = null,
    int? StopAge = null,
    decimal? MonthlyAmount = null,
    decimal? Spending = null,
    decimal? StockReturn = null,
    decimal? BondReturn = null);

public sealed record BackupGoal(
    string Name, string Measure, decimal TargetAmount, DateOnly? TargetDate, string? Institution = null, string? Account = null);

// Contributions that are part of a paycheck are listed here rather than in the top-level list.
public sealed record BackupPaycheck(
    DateOnly PayDate,
    string Type,
    decimal GrossAmount,
    IReadOnlyList<BackupDeduction> Deductions,
    IReadOnlyList<BackupContribution> Contributions);

public sealed record BackupDeduction(string Type, decimal Amount);

public sealed record BackupCategoryBudget(string CategoryGroup, string Category, decimal YearlyAmount, int? StartAge, int? EndAge);

public sealed record BackupExtraExpense(string Name, decimal YearlyAmount, int? StartAge, int? EndAge);

public sealed record BackupUserConfiguration(
    DateOnly BirthDate,
    string PayCycleType,
    DateOnly ReferencePayDate,
    decimal ExpectedAnnualSalaryRaisePercentage,
    decimal ExpectedAnnualInflationPercentage,
    int RetirementAge = 65,
    decimal? YourSavingsRateGoalPercentage = null,
    decimal? TotalSavingsRateGoalPercentage = null);

public sealed record BackupSalaryProgression(DateOnly EffectiveDate, decimal AnnualSalary);

public sealed record BackupInstitution(string Name, int DisplayOrder, IReadOnlyList<BackupAccount> Accounts);

public sealed record BackupAccount(
    string Name,
    int DisplayOrderInGroup,
    string? Kind,
    IReadOnlyList<BackupAccountContributionPlan>? ContributionPlans,
    string? TaxTreatment = null,
    DateOnly? ClosedDate = null,
    decimal? StockPercentage = null);

public sealed record BackupAccountContributionPlan(
    string ContributorType,
    DateOnly EffectiveDate,
    decimal DollarAmountPerPayCycle,
    decimal DollarAmountPerPayCycleAnnualIncrease,
    decimal DollarAmountAnnual,
    decimal DollarAmountAnnualIncrease,
    decimal PercentagePerPayCycle,
    decimal PercentagePerPayCycleAnnualIncrease,
    decimal PercentageAnnual,
    decimal PercentageAnnualIncrease);

public sealed record BackupFinanceSnapshot(DateOnly Date, IReadOnlyList<BackupAccountBalance> AccountBalances);

public sealed record BackupAccountBalance(string Institution, string Account, decimal Balance);

public sealed record BackupTransactionCategoryGroup(string Name, int DisplayOrder, IReadOnlyList<BackupTransactionCategory> Categories);

public sealed record BackupTransactionCategory(string Name, int DisplayOrderInGroup);

public sealed record BackupTransaction(
    DateOnly Date,
    string Counterparty,
    decimal Amount,
    string CategoryGroup,
    string Category,
    string Institution,
    string Account,
    string? Description);

public sealed record BackupContribution(
    DateOnly Date,
    decimal Amount,
    string Contributor,
    string Institution,
    string Account);

public static class BackupJsonOptions
{
    // This file is only ever read/written by the CLI, never rendered in a browser, so relaxed
    // escaping (no \u0026 for '&', etc.) is safe here and keeps hand-edited backups readable.
    public static readonly JsonSerializerOptions Default = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        // Enums in the retirement assumptions are written by name, like the rest of the file.
        Converters = { new JsonStringEnumConverter() },
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };
}
