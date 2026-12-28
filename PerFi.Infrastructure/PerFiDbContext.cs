using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using PerFi.Infrastructure.Configuration;
using PerFi.Infrastructure.Entities;

namespace PerFi.Infrastructure;

public class PerFiDbContext(DbContextOptions<PerFiDbContext> options)
   : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<InstitutionEntity> Institutions { get; set; }
    public DbSet<AccountEntity> Accounts { get; set; }
    public DbSet<AccountBalanceEntity> AccountBalances { get; set; }
    public DbSet<FinanceSnapshotEntity> FinanceSnapshots { get; set; }
    public DbSet<TransactionCategoryGroupEntity> TransactionCategoryGroups { get; set; }
    public DbSet<TransactionCategoryEntity> TransactionCategories { get; set; }
    public DbSet<TransactionEntity> Transactions { get; set; }
    public DbSet<ContributionEntity> Contributions { get; set; }
    public DbSet<UserConfigurationEntity> UserConfigurations { get; set; }
    public DbSet<SalaryProgressionEntity> SalaryProgressions { get; set; }
    public DbSet<AccountContributionPlanEntity> AccountContributionPlans { get; set; }
    public DbSet<RefreshTokenEntity> RefreshTokens { get; set; }
    public DbSet<GoalEntity> Goals { get; set; }
    public DbSet<RetirementAssumptionsEntity> RetirementAssumptions { get; set; }
    public DbSet<AllocationStepEntity> AllocationSteps { get; set; }
    public DbSet<RetirementScenarioEntity> RetirementScenarios { get; set; }
    public DbSet<RetirementCategoryBudgetEntity> RetirementCategoryBudgets { get; set; }
    public DbSet<RetirementExtraExpenseEntity> RetirementExtraExpenses { get; set; }
    public DbSet<PaycheckEntity> Paychecks { get; set; }
    public DbSet<PaycheckDeductionEntity> PaycheckDeductions { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyLookups();
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(PerFiDbContext).Assembly);
    }
}
