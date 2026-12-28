using System.Text.Json;
using PerFi.Application.Interfaces;
using PerFi.Console.Backup;
using PerFi.Domain.Entities;
using PerFi.Domain.Interfaces;
using Microsoft.AspNetCore.Identity;
using PerFi.Infrastructure.Entities;

namespace PerFi.Console.Operations;

public sealed class ExportBackupOperation(
    UserManager<ApplicationUser> userManager,
    ConsoleCurrentUserService currentUser,
    IUserConfigurationService userConfigurationService,
    ISalaryProgressionService salaryProgressionService,
    IInstitutionService institutionService,
    IAccountContributionPlanService accountContributionPlanService,
    IFinanceSnapshotService financeSnapshotService,
    ITransactionCategoryGroupService transactionCategoryGroupService,
    ITransactionCategoryService transactionCategoryService,
    ITransactionService transactionService,
    IContributionService contributionService,
    IGoalService goalService,
    IRetirementPlanRepository retirementPlans,
    IRetirementBudgetRepository retirementBudgets,
    IPaycheckService paycheckService)
{
    public async Task ExecuteAsync(string outputPath, string username, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(outputPath);
        ArgumentException.ThrowIfNullOrWhiteSpace(username);

        var user = await userManager.FindByNameAsync(username);
        if (user is null)
            throw new InvalidOperationException($"User '{username}' was not found.");

        currentUser.UserId = user.Id;

        var resolvedPath = Path.GetFullPath(outputPath);

        System.Console.WriteLine($"Exporting backup for user: {username}");
        System.Console.WriteLine($"Output path: {resolvedPath}");
        System.Console.WriteLine();

        var institutions = await institutionService.GetAllInstitutionsAsync(cancellationToken);
        var snapshots = await financeSnapshotService.GetAllSnapshotsAsync(cancellationToken);
        var categoryGroups = await transactionCategoryGroupService.GetAllTransactionCategoryGroupsAsync(cancellationToken);
        var categories = await transactionCategoryService.GetAllTransactionCategoriesAsync(cancellationToken);
        var transactions = await transactionService.GetAllTransactionsAsync(cancellationToken);
        var contributions = await contributionService.GetAllContributionsAsync(cancellationToken);
        var userConfiguration = await userConfigurationService.GetUserConfigurationAsync(cancellationToken);
        var salaryProgressions = await salaryProgressionService.GetAllSalaryProgressionsAsync(cancellationToken);
        var paychecks = await paycheckService.GetPaychecksAsync(cancellationToken);

        var contributionPlansByAccountId = new Dictionary<int, IReadOnlyList<AccountContributionPlan>>();
        foreach (var institution in institutions)
        {
            foreach (var account in institution.Accounts)
            {
                contributionPlansByAccountId[account.Id] =
                    await accountContributionPlanService.GetAllByAccountIdAsync(account.Id, cancellationToken);
            }
        }

        var accountLookup = BuildAccountLookup(institutions);

        var document = new BackupDocument(
            BackupDocument.CurrentSchemaVersion,
            DateTimeOffset.UtcNow,
            username,
            BuildUserConfiguration(userConfiguration),
            BuildSalaryProgressions(salaryProgressions),
            BuildInstitutions(institutions, contributionPlansByAccountId),
            BuildFinanceSnapshots(snapshots, accountLookup),
            BuildTransactionCategoryGroups(categoryGroups, categories),
            BuildTransactions(transactions, accountLookup),
            BuildContributions(contributions.Where(contribution => contribution.PaycheckId is null), accountLookup))
        {
            Paychecks = OmitEmpty(paychecks.Select(paycheck => new BackupPaycheck(
                paycheck.PayDate,
                paycheck.Type.ToString(),
                paycheck.GrossAmount,
                [.. paycheck.Deductions.Select(d => new BackupDeduction(d.Type.ToString(), d.Amount))],
                BuildContributions(contributions.Where(c => c.PaycheckId == paycheck.Id), accountLookup)))),
            Goals = OmitEmpty((await goalService.GetGoalsAsync(cancellationToken))
                .Select(goal => new BackupGoal(goal.Name, goal.Measure.ToString(), goal.TargetAmount, goal.TargetDate,
                    goal.AccountId is { } id ? accountLookup[id].Institution : null,
                    goal.AccountId is { } accountId ? accountLookup[accountId].Account : null))),
            RetirementAssumptions = await retirementPlans.GetAssumptionsAsync(cancellationToken),
            RetirementScenarios = OmitEmpty((await retirementPlans.GetScenariosAsync(cancellationToken))
                .Select(s => new BackupScenario(
                    s.Name, s.RetireAge, s.StopAge, s.MonthlyAmount, s.Spending, s.StockReturn, s.BondReturn))),
            AllocationSteps = OmitEmpty(await retirementPlans.GetAllocationAsync(cancellationToken)),
            CategoryBudgets = OmitEmpty(BuildCategoryBudgets(await retirementBudgets.GetCategoryBudgetsAsync(cancellationToken), categories)),
            ExtraExpenses = OmitEmpty((await retirementBudgets.GetExtraExpensesAsync(cancellationToken))
                .Select(expense => new BackupExtraExpense(expense.Name, expense.YearlyAmount, expense.StartAge, expense.EndAge)))
        };

        Directory.CreateDirectory(Path.GetDirectoryName(resolvedPath) is { Length: > 0 } directory ? directory : ".");
        await using (var stream = File.Create(resolvedPath))
        {
            await JsonSerializer.SerializeAsync(stream, document, BackupJsonOptions.Default, cancellationToken);
        }

        System.Console.WriteLine("Export summary");
        System.Console.WriteLine($"User configuration: {(userConfiguration is null ? "none" : "1")}");
        System.Console.WriteLine($"Salary progressions: {salaryProgressions.Count}");
        System.Console.WriteLine($"Institutions: {institutions.Count}");
        System.Console.WriteLine($"Snapshots: {snapshots.Count}");
        System.Console.WriteLine($"Transaction category groups: {categoryGroups.Count}");
        System.Console.WriteLine($"Transactions: {transactions.Count}");
        System.Console.WriteLine($"Contributions: {contributions.Count}");
        System.Console.WriteLine($"Paychecks: {paychecks.Count}");
        System.Console.WriteLine();
        System.Console.WriteLine($"Backup written to {resolvedPath}");
    }

    private static Dictionary<int, (string Institution, string Account)> BuildAccountLookup(
        IReadOnlyList<Institution> institutions)
    {
        var lookup = new Dictionary<int, (string Institution, string Account)>();

        foreach (var institution in institutions)
        {
            foreach (var account in institution.Accounts)
            {
                lookup[account.Id] = (institution.Name, account.Name);
            }
        }

        return lookup;
    }

    // Sections added after 1.1 are left out when empty.
    private static IReadOnlyList<T>? OmitEmpty<T>(IEnumerable<T> items)
    {
        var list = items.ToList();
        return list.Count == 0 ? null : list;
    }

    private static IEnumerable<BackupCategoryBudget> BuildCategoryBudgets(
        IReadOnlyList<CategoryBudget> budgets,
        IReadOnlyList<TransactionCategory> categories)
    {
        var categoriesById = categories.ToDictionary(category => category.Id);

        return budgets.Select(budget =>
        {
            var category = categoriesById[budget.TransactionCategoryId];
            return new BackupCategoryBudget(category.Group.Name, category.Name, budget.YearlyAmount, budget.StartAge, budget.EndAge);
        });
    }

    private static BackupUserConfiguration? BuildUserConfiguration(UserConfiguration? userConfiguration)
        => userConfiguration is null
            ? null
            : new BackupUserConfiguration(
                userConfiguration.BirthDate,
                userConfiguration.PayCycleType.ToString(),
                userConfiguration.ReferencePayDate,
                userConfiguration.ExpectedAnnualSalaryRaisePercentage,
                userConfiguration.ExpectedAnnualInflationPercentage,
                userConfiguration.RetirementAge,
                userConfiguration.YourSavingsRateGoalPercentage,
                userConfiguration.TotalSavingsRateGoalPercentage);

    private static IReadOnlyList<BackupSalaryProgression> BuildSalaryProgressions(IReadOnlyList<SalaryProgression> salaryProgressions)
        => [.. salaryProgressions
            .OrderBy(progression => progression.EffectiveDate)
            .Select(progression => new BackupSalaryProgression(progression.EffectiveDate, progression.AnnualSalary))];

    private static IReadOnlyList<BackupInstitution> BuildInstitutions(
        IReadOnlyList<Institution> institutions,
        IReadOnlyDictionary<int, IReadOnlyList<AccountContributionPlan>> contributionPlansByAccountId)
        => [.. institutions.Select(institution => new BackupInstitution(
            institution.Name,
            institution.DisplayOrder,
            [.. institution.Accounts.Select(account => new BackupAccount(
                account.Name,
                account.DisplayOrder,
                account.Kind.ToString(),
                BuildAccountContributionPlans(contributionPlansByAccountId[account.Id]),
                account.TaxTreatment?.ToString(),
                account.ClosedDate,
                account.StockPercentage))]))];

    private static IReadOnlyList<BackupAccountContributionPlan> BuildAccountContributionPlans(
        IReadOnlyList<AccountContributionPlan> plans)
        => [.. plans
            .OrderBy(plan => plan.EffectiveDate)
            .ThenBy(plan => plan.ContributorType)
            .Select(plan => new BackupAccountContributionPlan(
                plan.ContributorType.ToString(),
                plan.EffectiveDate,
                plan.DollarAmountPerPayCycle,
                plan.DollarAmountPerPayCycleAnnualIncrease,
                plan.DollarAmountAnnual,
                plan.DollarAmountAnnualIncrease,
                plan.PercentagePerPayCycle,
                plan.PercentagePerPayCycleAnnualIncrease,
                plan.PercentageAnnual,
                plan.PercentageAnnualIncrease))];

    private static IReadOnlyList<BackupFinanceSnapshot> BuildFinanceSnapshots(
        IReadOnlyList<FinanceSnapshot> snapshots,
        IReadOnlyDictionary<int, (string Institution, string Account)> accountLookup)
        => [.. snapshots
            .OrderBy(snapshot => snapshot.Date)
            .Select(snapshot => new BackupFinanceSnapshot(
                snapshot.Date,
                [.. snapshot.AccountBalances.Select(balance =>
                {
                    var (institutionName, accountName) = accountLookup[balance.Account.Id];
                    return new BackupAccountBalance(institutionName, accountName, balance.Balance);
                })]))];

    private static IReadOnlyList<BackupTransactionCategoryGroup> BuildTransactionCategoryGroups(
        IReadOnlyList<TransactionCategoryGroup> categoryGroups,
        IReadOnlyList<TransactionCategory> categories)
        => [.. categoryGroups.Select(group => new BackupTransactionCategoryGroup(
            group.Name,
            group.DisplayOrder,
            [.. categories
                .Where(category => category.Group.Id == group.Id)
                .Select(category => new BackupTransactionCategory(category.Name, category.DisplayOrderInGroup))]))];

    private static IReadOnlyList<BackupTransaction> BuildTransactions(
        IReadOnlyList<Transaction> transactions,
        IReadOnlyDictionary<int, (string Institution, string Account)> accountLookup)
        => [.. transactions
            .OrderBy(transaction => transaction.Date)
            .ThenBy(transaction => transaction.Id)
            .Select(transaction =>
            {
                var (institutionName, accountName) = accountLookup[transaction.AccountId];
                return new BackupTransaction(
                    transaction.Date,
                    transaction.CounterpartyName,
                    transaction.Amount,
                    transaction.Category.Group.Name,
                    transaction.Category.Name,
                    institutionName,
                    accountName,
                    transaction.Description);
            })];

    private static IReadOnlyList<BackupContribution> BuildContributions(
        IEnumerable<Contribution> contributions,
        IReadOnlyDictionary<int, (string Institution, string Account)> accountLookup)
        => [.. contributions
            .OrderBy(contribution => contribution.Date)
            .ThenBy(contribution => contribution.Id)
            .Select(contribution =>
            {
                var (institutionName, accountName) = accountLookup[contribution.AccountId];
                return new BackupContribution(
                    contribution.Date,
                    contribution.Amount,
                    contribution.Contributor.ToString(),
                    institutionName,
                    accountName);
            })];
}
