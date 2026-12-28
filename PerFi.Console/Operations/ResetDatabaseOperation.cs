using Microsoft.EntityFrameworkCore;
using PerFi.Infrastructure;

namespace PerFi.Console.Operations;

// Wipes all financial data (not user accounts) so migrations/tests can start from a clean slate.
public sealed class ResetDatabaseOperation(PerFiDbContext dbContext)
{
    public async Task ExecuteAsync(bool skipConfirmation, CancellationToken cancellationToken = default)
    {
        var institutionCount = await dbContext.Institutions.CountAsync(cancellationToken);
        var accountCount = await dbContext.Accounts.CountAsync(cancellationToken);
        var snapshotCount = await dbContext.FinanceSnapshots.CountAsync(cancellationToken);
        var balanceCount = await dbContext.AccountBalances.CountAsync(cancellationToken);
        var transactionCount = await dbContext.Transactions.CountAsync(cancellationToken);
        var transactionCategoryCount = await dbContext.TransactionCategories.CountAsync(cancellationToken);
        var transactionCategoryGroupCount = await dbContext.TransactionCategoryGroups.CountAsync(cancellationToken);
        var contributionCount = await dbContext.Contributions.CountAsync(cancellationToken);
        var userConfigCount = await dbContext.UserConfigurations.CountAsync(cancellationToken);
        var salaryProgressionCount = await dbContext.SalaryProgressions.CountAsync(cancellationToken);
        var contributionPlanCount = await dbContext.AccountContributionPlans.CountAsync(cancellationToken);

        System.Console.WriteLine("This will permanently delete ALL rows from:");
        System.Console.WriteLine($"- AccountBalances: {balanceCount}");
        System.Console.WriteLine($"- FinanceSnapshots: {snapshotCount}");
        System.Console.WriteLine($"- Transactions: {transactionCount}");
        System.Console.WriteLine($"- Contributions: {contributionCount}");
        System.Console.WriteLine($"- Paychecks: {await dbContext.Paychecks.CountAsync(cancellationToken)}");
        System.Console.WriteLine($"- Accounts: {accountCount}");
        System.Console.WriteLine($"- Institutions: {institutionCount}");
        System.Console.WriteLine($"- TransactionCategories: {transactionCategoryCount}");
        System.Console.WriteLine($"- TransactionCategoryGroups: {transactionCategoryGroupCount}");
        System.Console.WriteLine($"- UserConfigurations: {userConfigCount}");
        System.Console.WriteLine($"- SalaryProgressions: {salaryProgressionCount}");
        System.Console.WriteLine($"- AccountContributionPlans: {contributionPlanCount}");
        System.Console.WriteLine($"- Goals: {await dbContext.Goals.CountAsync(cancellationToken)}");
        System.Console.WriteLine($"- RetirementScenarios: {await dbContext.RetirementScenarios.CountAsync(cancellationToken)}");
        System.Console.WriteLine("User accounts (AspNetUsers) are not affected.");
        System.Console.WriteLine();

        if (!skipConfirmation)
        {
            System.Console.Write("Type RESET to confirm: ");
            var response = System.Console.ReadLine();

            if (!string.Equals(response?.Trim(), "RESET", StringComparison.Ordinal))
            {
                System.Console.WriteLine("Aborted. No changes were made.");
                return;
            }
        }

        // Children must be deleted before the parents they reference.
        await dbContext.AccountContributionPlans.ExecuteDeleteAsync(cancellationToken);
        await dbContext.AccountBalances.ExecuteDeleteAsync(cancellationToken);
        await dbContext.FinanceSnapshots.ExecuteDeleteAsync(cancellationToken);
        await dbContext.Transactions.ExecuteDeleteAsync(cancellationToken);
        await dbContext.Contributions.ExecuteDeleteAsync(cancellationToken);
        await dbContext.PaycheckDeductions.ExecuteDeleteAsync(cancellationToken);
        await dbContext.Paychecks.ExecuteDeleteAsync(cancellationToken);
        await dbContext.Accounts.ExecuteDeleteAsync(cancellationToken);
        await dbContext.Institutions.ExecuteDeleteAsync(cancellationToken);
        await dbContext.RetirementExtraExpenses.ExecuteDeleteAsync(cancellationToken);
        await dbContext.RetirementCategoryBudgets.ExecuteDeleteAsync(cancellationToken);
        await dbContext.TransactionCategories.ExecuteDeleteAsync(cancellationToken);
        await dbContext.TransactionCategoryGroups.ExecuteDeleteAsync(cancellationToken);
        await dbContext.SalaryProgressions.ExecuteDeleteAsync(cancellationToken);
        await dbContext.Goals.ExecuteDeleteAsync(cancellationToken);
        await dbContext.RetirementAssumptions.ExecuteDeleteAsync(cancellationToken);
        await dbContext.AllocationSteps.ExecuteDeleteAsync(cancellationToken);
        await dbContext.RetirementScenarios.ExecuteDeleteAsync(cancellationToken);
        await dbContext.UserConfigurations.ExecuteDeleteAsync(cancellationToken);

        System.Console.WriteLine("All financial data deleted.");
    }
}
