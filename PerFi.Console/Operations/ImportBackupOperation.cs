using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using PerFi.Application.Commands;
using PerFi.Application.Interfaces;
using PerFi.Console.Backup;
using PerFi.Domain.Entities;
using PerFi.Infrastructure;
using PerFi.Infrastructure.Entities;

namespace PerFi.Console.Operations;

public sealed class ImportBackupOperation(
    PerFiDbContext dbContext,
    UserManager<ApplicationUser> userManager,
    ConsoleCurrentUserService currentUser,
    IUserConfigurationService userConfigurationService,
    ISalaryProgressionService salaryProgressionService,
    IInstitutionService institutionService,
    IAccountService accountService,
    IAccountContributionPlanService accountContributionPlanService,
    IFinanceSnapshotService financeSnapshotService,
    ITransactionCategoryGroupService transactionCategoryGroupService,
    ITransactionCategoryService transactionCategoryService,
    ITransactionService transactionService,
    IContributionService contributionService,
    IGoalService goalService,
    IRetirementPlanService retirementPlanService,
    IRetirementService retirementService,
    IPaycheckService paycheckService)
{
    public async Task ExecuteAsync(string backupPath, string username, bool dryRun, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(backupPath);
        ArgumentException.ThrowIfNullOrWhiteSpace(username);

        var user = await userManager.FindByNameAsync(username);
        if (user is null)
            throw new InvalidOperationException($"User '{username}' was not found. Run 'create-user {username} <password>' first.");

        currentUser.UserId = user.Id;

        var resolvedPath = Path.GetFullPath(backupPath);
        if (!File.Exists(resolvedPath))
            throw new FileNotFoundException($"Backup file '{resolvedPath}' was not found.", resolvedPath);

        System.Console.WriteLine($"Backup path: {resolvedPath}");
        System.Console.WriteLine($"Restoring for user: {username}");
        System.Console.WriteLine($"Mode: {(dryRun ? "dry-run" : "import")}");
        System.Console.WriteLine();

        BackupDocument document;
        await using (var stream = File.OpenRead(resolvedPath))
        {
            document = await JsonSerializer.DeserializeAsync<BackupDocument>(stream, BackupJsonOptions.Default, cancellationToken)
                ?? throw new InvalidOperationException("Backup file could not be parsed.");
        }

        if (!BackupDocument.SupportedSchemaVersions.Contains(document.SchemaVersion))
        {
            throw new InvalidOperationException(
                $"Backup schema version '{document.SchemaVersion}' is not supported. Supported: {string.Join(", ", BackupDocument.SupportedSchemaVersions)}.");
        }

        var hasExistingData = await DatabaseHasExistingDataAsync(cancellationToken);

        PrintSummary(document, hasExistingData, dryRun);

        if (hasExistingData)
        {
            throw new InvalidOperationException(
                $"Restore requires an empty account for user '{username}'. Run 'reset-database' first.");
        }

        if (dryRun)
        {
            System.Console.WriteLine("Dry run completed. No changes were written to the database.");
            return;
        }

        var executionStrategy = dbContext.Database.CreateExecutionStrategy();
        await executionStrategy.ExecuteAsync(async () =>
        {
            await using var transaction = await BeginTransactionIfSupportedAsync(cancellationToken);
            await RestoreAsync(document, cancellationToken);

            if (transaction is not null)
                await transaction.CommitAsync(cancellationToken);
        });

        System.Console.WriteLine();
        System.Console.WriteLine("Restore completed.");
    }

    private async Task<bool> DatabaseHasExistingDataAsync(CancellationToken cancellationToken)
        => await dbContext.Institutions.AnyAsync(i => i.UserId == currentUser.UserId, cancellationToken)
            || await dbContext.FinanceSnapshots.AnyAsync(s => s.UserId == currentUser.UserId, cancellationToken)
            || await dbContext.TransactionCategoryGroups.AnyAsync(g => g.UserId == currentUser.UserId, cancellationToken)
            || await dbContext.Transactions.AnyAsync(t => t.Account.Institution.UserId == currentUser.UserId, cancellationToken)
            || await dbContext.Contributions.AnyAsync(c => c.Account.Institution.UserId == currentUser.UserId, cancellationToken)
            || await dbContext.UserConfigurations.AnyAsync(c => c.UserId == currentUser.UserId, cancellationToken)
            || await dbContext.RetirementAssumptions.AnyAsync(a => a.UserId == currentUser.UserId, cancellationToken)
            || await dbContext.AllocationSteps.AnyAsync(s => s.UserId == currentUser.UserId, cancellationToken)
            || await dbContext.RetirementScenarios.AnyAsync(s => s.UserId == currentUser.UserId, cancellationToken)
            || await dbContext.RetirementExtraExpenses.AnyAsync(e => e.UserId == currentUser.UserId, cancellationToken)
            || await dbContext.Goals.AnyAsync(g => g.UserId == currentUser.UserId, cancellationToken)
            || await dbContext.Paychecks.AnyAsync(p => p.UserId == currentUser.UserId, cancellationToken)
            || await dbContext.SalaryProgressions.AnyAsync(s => s.UserId == currentUser.UserId, cancellationToken);

    private async Task RestoreAsync(BackupDocument document, CancellationToken cancellationToken)
    {
        await RestoreUserConfigurationAsync(document.UserConfiguration, cancellationToken);
        await RestoreSalaryProgressionsAsync(document.SalaryProgressions ?? [], cancellationToken);

        var institutionIds = await CreateInstitutionsAsync(document.Institutions, cancellationToken);
        await ReorderInstitutionsAsync(document.Institutions, institutionIds, cancellationToken);

        var accountIds = await CreateAccountsAsync(document.Institutions, institutionIds, cancellationToken);
        await ReorderAccountsAsync(document.Institutions, accountIds, cancellationToken);

        await CreateAccountContributionPlansAsync(document.Institutions, accountIds, cancellationToken);

        await CreateFinanceSnapshotsAsync(document.FinanceSnapshots, accountIds, cancellationToken);

        var categoryGroupIds = await CreateTransactionCategoryGroupsAsync(document.TransactionCategoryGroups, cancellationToken);
        await ReorderTransactionCategoryGroupsAsync(document.TransactionCategoryGroups, categoryGroupIds, cancellationToken);

        var categoryIds = await CreateTransactionCategoriesAsync(document.TransactionCategoryGroups, categoryGroupIds, cancellationToken);
        await ReorderTransactionCategoriesAsync(document.TransactionCategoryGroups, categoryIds, cancellationToken);

        await CreateTransactionsAsync(document.Transactions, categoryIds, accountIds, cancellationToken);

        await CreateContributionsAsync(document.Contributions, accountIds, cancellationToken);
        await CreatePaychecksAsync(document.Paychecks ?? [], accountIds, cancellationToken);

        await RestoreGoalsAsync(document.Goals ?? [], accountIds, cancellationToken);
        await RestoreRetirementPlanAsync(document, cancellationToken);
        await RestoreBudgetAsync(document, categoryIds, cancellationToken);
    }

    private async Task RestoreBudgetAsync(
        BackupDocument document,
        IReadOnlyDictionary<string, int> categoryIds,
        CancellationToken cancellationToken)
    {
        foreach (var budget in document.CategoryBudgets ?? [])
        {
            var result = await retirementService.SaveCategoryBudgetAsync(
                new CategoryBudget(categoryIds[NormalizeKey(budget.Category)], budget.YearlyAmount, budget.StartAge, budget.EndAge),
                cancellationToken);

            if (result.IsFailure)
                throw new InvalidOperationException($"Failed to save the budget for category '{budget.Category}': {result.Error}");
        }

        foreach (var expense in document.ExtraExpenses ?? [])
        {
            var result = await retirementService.AddExtraExpenseAsync(
                new ExtraExpense(0, expense.Name, expense.YearlyAmount, expense.StartAge, expense.EndAge),
                cancellationToken);

            if (result.IsFailure)
                throw new InvalidOperationException($"Failed to add extra expense '{expense.Name}': {result.Error}");
        }
    }

    private async Task RestoreRetirementPlanAsync(BackupDocument document, CancellationToken cancellationToken)
    {
        if (document.RetirementAssumptions is { } assumptions)
        {
            var result = await retirementPlanService.SaveAssumptionsAsync(assumptions, cancellationToken);
            if (result.IsFailure)
                throw new InvalidOperationException($"Failed to save retirement assumptions: {result.Error}");
        }

        if (document.AllocationSteps is { } steps)
        {
            var result = await retirementPlanService.SaveAllocationAsync(steps, cancellationToken);
            if (result.IsFailure)
                throw new InvalidOperationException($"Failed to save allocation steps: {result.Error}");
        }

        foreach (var scenario in document.RetirementScenarios ?? [])
        {
            var result = await retirementPlanService.SaveScenarioAsync(
                new RetirementScenario(0, scenario.Name, scenario.RetireAge, scenario.StopAge, scenario.MonthlyAmount,
                    scenario.Spending, scenario.StockReturn, scenario.BondReturn),
                cancellationToken);
            if (result.IsFailure)
                throw new InvalidOperationException($"Failed to save scenario '{scenario.Name}': {result.Error}");
        }
    }

    private async Task RestoreGoalsAsync(
        IReadOnlyList<BackupGoal> goals, IReadOnlyDictionary<string, int> accountIds, CancellationToken cancellationToken)
    {
        foreach (var goal in goals)
        {
            int? accountId = goal is { Institution: { } institution, Account: { } account }
                ? accountIds[MakeAccountKey(institution, account)]
                : null;
            var result = await goalService.CreateAsync(
                new SaveGoalCommand(goal.Name, ParseEnum(goal.Measure, GoalMeasure.NetWorth), goal.TargetAmount, goal.TargetDate, accountId),
                cancellationToken);

            if (result.IsFailure)
                throw new InvalidOperationException($"Failed to create goal '{goal.Name}': {result.Error}");
        }

        System.Console.WriteLine($"Created {goals.Count} goals.");
    }

    private async Task RestoreUserConfigurationAsync(BackupUserConfiguration? userConfiguration, CancellationToken cancellationToken)
    {
        if (userConfiguration is null)
            return;

        if (!Enum.TryParse<PayCycleType>(userConfiguration.PayCycleType, ignoreCase: true, out var payCycleType))
        {
            throw new InvalidOperationException(
                $"Unknown pay cycle type '{userConfiguration.PayCycleType}'. Expected one of: {string.Join(", ", Enum.GetNames<PayCycleType>())}.");
        }

        var result = await userConfigurationService.CreateUserConfigurationAsync(
            new CreateUserConfigurationCommand(
                userConfiguration.BirthDate,
                payCycleType,
                userConfiguration.ReferencePayDate,
                userConfiguration.ExpectedAnnualSalaryRaisePercentage,
                userConfiguration.ExpectedAnnualInflationPercentage,
                userConfiguration.RetirementAge,
                userConfiguration.YourSavingsRateGoalPercentage,
                userConfiguration.TotalSavingsRateGoalPercentage),
            cancellationToken);

        if (result.IsFailure)
            throw new InvalidOperationException($"Failed to create user configuration: {result.Error}");

        System.Console.WriteLine("Created user configuration.");
    }

    private async Task RestoreSalaryProgressionsAsync(IReadOnlyList<BackupSalaryProgression> salaryProgressions, CancellationToken cancellationToken)
    {
        foreach (var salaryProgression in salaryProgressions.OrderBy(progression => progression.EffectiveDate))
        {
            var result = await salaryProgressionService.CreateSalaryProgressionAsync(
                new CreateSalaryProgressionCommand(salaryProgression.EffectiveDate, salaryProgression.AnnualSalary),
                cancellationToken);

            if (result.IsFailure)
            {
                throw new InvalidOperationException(
                    $"Failed to create salary progression for {salaryProgression.EffectiveDate:yyyy-MM-dd}: {result.Error}");
            }
        }

        System.Console.WriteLine($"Created {salaryProgressions.Count} salary progressions.");
    }

    private async Task CreateAccountContributionPlansAsync(
        IReadOnlyList<BackupInstitution> institutions,
        IReadOnlyDictionary<string, int> accountIds,
        CancellationToken cancellationToken)
    {
        var createdCount = 0;

        foreach (var institution in institutions)
        {
            foreach (var account in institution.Accounts)
            {
                var accountId = accountIds[MakeAccountKey(institution.Name, account.Name)];

                foreach (var plan in account.ContributionPlans ?? [])
                {
                    if (!Enum.TryParse<ContributionContributorType>(plan.ContributorType, ignoreCase: true, out var contributorType))
                    {
                        throw new InvalidOperationException(
                            $"Unknown contributor type '{plan.ContributorType}' for account '{account.Name}'. Expected one of: {string.Join(", ", Enum.GetNames<ContributionContributorType>())}.");
                    }

                    var result = await accountContributionPlanService.CreateAsync(
                        new CreateAccountContributionPlanCommand(
                            accountId,
                            contributorType,
                            plan.EffectiveDate,
                            plan.DollarAmountPerPayCycle,
                            plan.DollarAmountPerPayCycleAnnualIncrease,
                            plan.DollarAmountAnnual,
                            plan.DollarAmountAnnualIncrease,
                            plan.PercentagePerPayCycle,
                            plan.PercentagePerPayCycleAnnualIncrease,
                            plan.PercentageAnnual,
                            plan.PercentageAnnualIncrease),
                        cancellationToken);

                    if (result.IsFailure)
                        throw new InvalidOperationException($"Failed to create contribution plan for account '{account.Name}': {result.Error}");

                    createdCount++;
                }
            }
        }

        System.Console.WriteLine($"Created {createdCount} account contribution plans.");
    }

    private async Task<Dictionary<string, int>> CreateInstitutionsAsync(
        IReadOnlyList<BackupInstitution> institutions,
        CancellationToken cancellationToken)
    {
        var institutionIds = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        foreach (var institution in institutions)
        {
            var result = await institutionService.CreateInstitutionAsync(
                new CreateInstitutionCommand(institution.Name),
                cancellationToken);

            if (result.IsFailure || result.Value is null)
                throw new InvalidOperationException($"Failed to create institution '{institution.Name}': {result.Error}");

            institutionIds[NormalizeKey(institution.Name)] = result.Value.Id;
        }

        return institutionIds;
    }

    private async Task ReorderInstitutionsAsync(
        IReadOnlyList<BackupInstitution> institutions,
        IReadOnlyDictionary<string, int> institutionIds,
        CancellationToken cancellationToken)
    {
        var orderedIds = institutions
            .OrderBy(institution => institution.DisplayOrder)
            .Select(institution => institutionIds[NormalizeKey(institution.Name)])
            .ToList();

        var result = await institutionService.ReorderInstitutionsAsync(
            new ReorderInstitutionCommand(orderedIds),
            cancellationToken);

        if (result.IsFailure)
            throw new InvalidOperationException($"Failed to restore institution order: {result.Error}");
    }

    private async Task<Dictionary<string, int>> CreateAccountsAsync(
        IReadOnlyList<BackupInstitution> institutions,
        IReadOnlyDictionary<string, int> institutionIds,
        CancellationToken cancellationToken)
    {
        var accountIds = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        foreach (var institution in institutions)
        {
            var institutionId = institutionIds[NormalizeKey(institution.Name)];

            foreach (var account in institution.Accounts)
            {
                var result = await accountService.CreateAccountAsync(
                    new CreateAccountCommand(account.Name, institutionId, ParseEnum(account.Kind, AccountKind.Other),
                        account.TaxTreatment is null ? null : ParseEnum(account.TaxTreatment, default(TaxTreatment)), account.ClosedDate,
                        account.StockPercentage),
                    cancellationToken);

                if (result.IsFailure || result.Value is null)
                {
                    throw new InvalidOperationException(
                        $"Failed to create account '{account.Name}' at institution '{institution.Name}': {result.Error}");
                }

                accountIds[MakeAccountKey(institution.Name, account.Name)] = result.Value.Id;
            }
        }

        return accountIds;
    }

    private async Task ReorderAccountsAsync(
        IReadOnlyList<BackupInstitution> institutions,
        IReadOnlyDictionary<string, int> accountIds,
        CancellationToken cancellationToken)
    {
        foreach (var institution in institutions)
        {
            var orderedIds = institution.Accounts
                .OrderBy(account => account.DisplayOrderInGroup)
                .Select(account => accountIds[MakeAccountKey(institution.Name, account.Name)])
                .ToList();

            var result = await accountService.ReorderAccountsAsync(
                new ReorderAccountCommand(orderedIds),
                cancellationToken);

            if (result.IsFailure)
                throw new InvalidOperationException($"Failed to restore account order for institution '{institution.Name}': {result.Error}");
        }
    }

    private async Task CreateFinanceSnapshotsAsync(
        IReadOnlyList<BackupFinanceSnapshot> snapshots,
        IReadOnlyDictionary<string, int> accountIds,
        CancellationToken cancellationToken)
    {
        foreach (var snapshot in snapshots.OrderBy(snapshot => snapshot.Date))
        {
            var balancesByAccountId = snapshot.AccountBalances.ToDictionary(
                balance => accountIds[MakeAccountKey(balance.Institution, balance.Account)],
                balance => balance.Balance);

            var result = await financeSnapshotService.CreateSnapshotAsync(
                new CreateFinanceSnapshotCommand(snapshot.Date, balancesByAccountId),
                cancellationToken);

            if (result.IsFailure)
                throw new InvalidOperationException($"Failed to create snapshot for {snapshot.Date:yyyy-MM-dd}: {result.Error}");
        }

        System.Console.WriteLine($"Created {snapshots.Count} snapshots.");
    }

    private async Task<Dictionary<string, int>> CreateTransactionCategoryGroupsAsync(
        IReadOnlyList<BackupTransactionCategoryGroup> groups,
        CancellationToken cancellationToken)
    {
        var groupIds = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        foreach (var group in groups)
        {
            var result = await transactionCategoryGroupService.CreateTransactionCategoryGroupAsync(
                new CreateTransactionCategoryGroupCommand(group.Name),
                cancellationToken);

            if (result.IsFailure || result.Value is null)
                throw new InvalidOperationException($"Failed to create transaction category group '{group.Name}': {result.Error}");

            groupIds[NormalizeKey(group.Name)] = result.Value.Id;
        }

        return groupIds;
    }

    private async Task ReorderTransactionCategoryGroupsAsync(
        IReadOnlyList<BackupTransactionCategoryGroup> groups,
        IReadOnlyDictionary<string, int> categoryGroupIds,
        CancellationToken cancellationToken)
    {
        var orderedIds = groups
            .OrderBy(group => group.DisplayOrder)
            .Select(group => categoryGroupIds[NormalizeKey(group.Name)])
            .ToList();

        var result = await transactionCategoryGroupService.ReorderTransactionCategoryGroupsAsync(
            new ReorderTransactionCategoryGroupsCommand(orderedIds),
            cancellationToken);

        if (result.IsFailure)
            throw new InvalidOperationException($"Failed to restore transaction category group order: {result.Error}");
    }

    private async Task<Dictionary<string, int>> CreateTransactionCategoriesAsync(
        IReadOnlyList<BackupTransactionCategoryGroup> groups,
        IReadOnlyDictionary<string, int> categoryGroupIds,
        CancellationToken cancellationToken)
    {
        var categoryIds = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        foreach (var group in groups)
        {
            var groupId = categoryGroupIds[NormalizeKey(group.Name)];

            foreach (var category in group.Categories)
            {
                var result = await transactionCategoryService.CreateTransactionCategoryAsync(
                    new CreateTransactionCategoryCommand(category.Name, groupId),
                    cancellationToken);

                if (result.IsFailure || result.Value is null)
                    throw new InvalidOperationException($"Failed to create transaction category '{category.Name}': {result.Error}");

                categoryIds[NormalizeKey(category.Name)] = result.Value.Id;
            }
        }

        return categoryIds;
    }

    private async Task ReorderTransactionCategoriesAsync(
        IReadOnlyList<BackupTransactionCategoryGroup> groups,
        IReadOnlyDictionary<string, int> categoryIds,
        CancellationToken cancellationToken)
    {
        foreach (var group in groups)
        {
            var orderedIds = group.Categories
                .OrderBy(category => category.DisplayOrderInGroup)
                .Select(category => categoryIds[NormalizeKey(category.Name)])
                .ToList();

            var result = await transactionCategoryService.ReorderTransactionCategoriesAsync(
                new ReorderTransactionCategoriesCommand(orderedIds),
                cancellationToken);

            if (result.IsFailure)
                throw new InvalidOperationException($"Failed to restore transaction category order for group '{group.Name}': {result.Error}");
        }
    }

    private async Task CreateTransactionsAsync(
        IReadOnlyList<BackupTransaction> transactions,
        IReadOnlyDictionary<string, int> categoryIds,
        IReadOnlyDictionary<string, int> accountIds,
        CancellationToken cancellationToken)
    {
        foreach (var transaction in transactions.OrderBy(t => t.Date))
        {
            var categoryId = categoryIds[NormalizeKey(transaction.Category)];
            var accountId = accountIds[MakeAccountKey(transaction.Institution, transaction.Account)];

            var result = await transactionService.CreateTransactionAsync(
                new CreateTransactionCommand(transaction.Date, transaction.Counterparty, transaction.Amount, categoryId, accountId, transaction.Description),
                cancellationToken);

            if (result.IsFailure)
                throw new InvalidOperationException($"Failed to create transaction dated {transaction.Date:yyyy-MM-dd}: {result.Error}");
        }

        System.Console.WriteLine($"Created {transactions.Count} transactions.");
    }

    private async Task CreateContributionsAsync(
        IReadOnlyList<BackupContribution> contributions,
        IReadOnlyDictionary<string, int> accountIds,
        CancellationToken cancellationToken)
    {
        foreach (var contribution in contributions.OrderBy(c => c.Date))
        {
            if (!Enum.TryParse<ContributionContributorType>(contribution.Contributor, ignoreCase: true, out var contributorType))
                throw new InvalidOperationException($"Unknown contribution contributor '{contribution.Contributor}'. Expected one of: {string.Join(", ", Enum.GetNames<ContributionContributorType>())}.");

            var accountId = accountIds[MakeAccountKey(contribution.Institution, contribution.Account)];

            var result = await contributionService.CreateContributionAsync(
                new CreateContributionCommand(contribution.Date, contribution.Amount, contributorType, accountId),
                cancellationToken);

            if (result.IsFailure)
                throw new InvalidOperationException($"Failed to create contribution dated {contribution.Date:yyyy-MM-dd}: {result.Error}");
        }

        System.Console.WriteLine($"Created {contributions.Count} contributions.");
    }

    private async Task CreatePaychecksAsync(
        IReadOnlyList<BackupPaycheck> paychecks,
        IReadOnlyDictionary<string, int> accountIds,
        CancellationToken cancellationToken)
    {
        foreach (var paycheck in paychecks.OrderBy(p => p.PayDate))
        {
            var result = await paycheckService.CreateAsync(
                new SavePaycheckCommand(
                    paycheck.PayDate,
                    ParseEnum(paycheck.Type, PaycheckType.Regular),
                    paycheck.GrossAmount,
                    [.. paycheck.Deductions.Select(d => new PaycheckDeduction(ParseEnum(d.Type, DeductionType.Other), d.Amount))],
                    [.. paycheck.Contributions.Select(c => new PaycheckContributionCommand(
                        accountIds[MakeAccountKey(c.Institution, c.Account)],
                        ParseEnum(c.Contributor, ContributionContributorType.Self),
                        c.Amount,
                        c.Date))]),
                cancellationToken);

            if (result.IsFailure)
                throw new InvalidOperationException($"Failed to create paycheck dated {paycheck.PayDate:yyyy-MM-dd}: {result.Error}");
        }

        System.Console.WriteLine($"Created {paychecks.Count} paychecks.");
    }

    private async Task<IDbContextTransaction?> BeginTransactionIfSupportedAsync(CancellationToken cancellationToken)
    {
        if (!dbContext.Database.IsRelational())
            return null;

        return await dbContext.Database.BeginTransactionAsync(cancellationToken);
    }

    private static void PrintSummary(BackupDocument document, bool hasExistingData, bool dryRun)
    {
        System.Console.WriteLine(dryRun ? "Dry-run summary" : "Restore summary");
        System.Console.WriteLine($"Backup exported at: {document.ExportedAtUtc:u}");
        System.Console.WriteLine($"Backup username: {document.Username}");
        System.Console.WriteLine($"Existing data for target user: {hasExistingData}");
        System.Console.WriteLine($"User configuration: {(document.UserConfiguration is null ? "none" : "1")}");
        System.Console.WriteLine($"Salary progressions: {document.SalaryProgressions?.Count ?? 0}");
        System.Console.WriteLine($"Institutions: {document.Institutions.Count}");
        System.Console.WriteLine($"Snapshots: {document.FinanceSnapshots.Count}");
        System.Console.WriteLine($"Transaction category groups: {document.TransactionCategoryGroups.Count}");
        System.Console.WriteLine($"Transactions: {document.Transactions.Count}");
        System.Console.WriteLine($"Contributions: {document.Contributions.Count}");
        System.Console.WriteLine();
    }

    private static T ParseEnum<T>(string? value, T fallback) where T : struct, Enum
    {
        if (string.IsNullOrWhiteSpace(value))
            return fallback;

        return Enum.TryParse<T>(value, ignoreCase: true, out var parsed) && Enum.IsDefined(parsed)
            ? parsed
            : throw new InvalidOperationException($"Unknown value '{value}'. Expected one of: {string.Join(", ", Enum.GetNames<T>())}.");
    }

    private static string MakeAccountKey(string institutionName, string accountName)
        => string.Join('|', NormalizeKey(institutionName), NormalizeKey(accountName));

    private static string NormalizeKey(string value) => value.Trim().ToUpperInvariant();
}
