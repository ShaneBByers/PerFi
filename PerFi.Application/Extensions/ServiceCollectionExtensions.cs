
using Microsoft.Extensions.DependencyInjection;
using PerFi.Application.Interfaces;
using PerFi.Application.Services;
using PerFi.Application.Services.Insights;
using PerFi.Application.Services.Retirement;

namespace PerFi.Application.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddPerFiApplication(
        this IServiceCollection services)
    {
        services.AddScoped<IAccountService, AccountService>();
        services.AddScoped<IContributionService, ContributionService>();
        services.AddScoped<ITransactionCategoryService, TransactionCategoryService>();
        services.AddScoped<ITransactionCategoryGroupService, TransactionCategoryGroupService>();
        services.AddScoped<IInstitutionService, InstitutionService>();
        services.AddScoped<ITransactionService, TransactionService>();
        services.AddScoped<IFinanceSnapshotService, FinanceSnapshotService>();
        services.AddScoped<ISalaryProgressionService, SalaryProgressionService>();
        services.AddScoped<IAccountContributionPlanService, AccountContributionPlanService>();
        services.AddScoped<IUserConfigurationService, UserConfigurationService>();
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<FinanceDataLoader>();
        services.AddScoped<IUpdateFormService, UpdateFormService>();
        services.AddScoped<INetWorthService, NetWorthService>();
        services.AddScoped<ISavingsService, SavingsService>();
        services.AddScoped<ISpendingService, SpendingService>();
        services.AddScoped<IHomeService, HomeService>();
        services.AddScoped<IProgressService, ProgressService>();
        services.AddScoped<IRetirementService, RetirementService>();
        services.AddScoped<IGoalService, GoalService>();
        services.AddScoped<IRetirementPlanService, RetirementPlanService>();
        services.AddScoped<IPaycheckService, PaycheckService>();
        services.AddScoped<IUpdateSaveService, UpdateSaveService>();

        return services;
    }
}