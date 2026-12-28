using PerFi.Domain.Entities;
using PerFi.Domain.Interfaces;

namespace PerFi.Application.Services.Insights;

// Everything the read models are built from, already limited to the current user by the repositories.
internal sealed record FinanceData(
    DateOnly Today,
    IReadOnlyList<Account> Accounts,
    IReadOnlyList<Institution> Institutions,
    IReadOnlyList<FinanceSnapshot> Snapshots,
    IReadOnlyList<Contribution> Contributions,
    IReadOnlyList<AccountContributionPlan> Plans,
    IReadOnlyList<SalaryProgression> Salaries,
    UserConfiguration? Configuration,
    IReadOnlyList<Transaction> Transactions,
    IReadOnlyList<TransactionCategory> Categories,
    IReadOnlyList<TransactionCategoryGroup> CategoryGroups)
{
    public IReadOnlyList<Goal> Goals { get; init; } = [];
    public RetirementAssumptions Assumptions { get; init; } = RetirementAssumptions.Default;
    public IReadOnlyList<AllocationStep> AllocationSteps { get; init; } = [];
    public IReadOnlyList<CategoryBudget> CategoryBudgets { get; init; } = [];
    public IReadOnlyList<ExtraExpense> ExtraExpenses { get; init; } = [];
    public IReadOnlyList<Paycheck> Paychecks { get; init; } = [];
}

internal sealed class FinanceDataLoader(
    IAccountRepository accounts,
    IInstitutionRepository institutions,
    IFinanceSnapshotRepository snapshots,
    IContributionRepository contributions,
    IAccountContributionPlanRepository plans,
    ISalaryProgressionRepository salaries,
    IUserConfigurationRepository configuration,
    ITransactionRepository transactions,
    ITransactionCategoryRepository categories,
    ITransactionCategoryGroupRepository categoryGroups,
    IGoalRepository goals,
    IRetirementPlanRepository retirementPlans,
    IRetirementBudgetRepository retirementBudgets,
    IPaycheckRepository paychecks,
    TimeProvider timeProvider)
{
    // Sequential on purpose: the repositories share one DbContext.
    public async Task<FinanceData> LoadAsync(CancellationToken cancellationToken)
        => new(
            DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime),
            await accounts.GetAllAccountsAsync(cancellationToken),
            await institutions.GetAllInstitutionsAsync(cancellationToken),
            await snapshots.GetAllSnapshotsAsync(cancellationToken),
            await contributions.GetAllContributionsAsync(cancellationToken),
            await plans.GetAllForCurrentUserAsync(cancellationToken),
            await salaries.GetAllSalaryProgressionsAsync(cancellationToken),
            await configuration.GetUserConfigurationAsync(cancellationToken),
            await transactions.GetAllTransactionsAsync(cancellationToken),
            await categories.GetAllTransactionCategoriesAsync(cancellationToken),
            await categoryGroups.GetAllTransactionCategoryGroupsAsync(cancellationToken))
        {
            Goals = await goals.GetAllAsync(cancellationToken),
            Assumptions = await retirementPlans.GetAssumptionsAsync(cancellationToken) ?? RetirementAssumptions.Default,
            AllocationSteps = await retirementPlans.GetAllocationAsync(cancellationToken),
            CategoryBudgets = await retirementBudgets.GetCategoryBudgetsAsync(cancellationToken),
            ExtraExpenses = await retirementBudgets.GetExtraExpensesAsync(cancellationToken),
            Paychecks = await paychecks.GetPaychecksAsync(cancellationToken)
        };
}
