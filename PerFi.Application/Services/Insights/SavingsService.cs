using PerFi.Application.Commands;
using PerFi.Application.Interfaces;
using PerFi.Domain.Entities;
using PerFi.Domain.Entities.Insights;
using PerFi.Domain.Results;

namespace PerFi.Application.Services.Insights;

internal class SavingsService(FinanceDataLoader loader) : ISavingsService
{
    public async Task<ContributionsYear> GetContributionsAsync(int? year, CancellationToken cancellationToken = default)
        => SavingsCalculator.Contributions(await loader.LoadAsync(cancellationToken), year);

    public async Task<PaycheckYear> GetPaycheckAsync(int? year, CancellationToken cancellationToken = default)
        => PaycheckCalculator.Year(await loader.LoadAsync(cancellationToken), year);

    public async Task<PlanOverview> GetPlanAsync(CancellationToken cancellationToken = default)
        => SavingsCalculator.Plan(await loader.LoadAsync(cancellationToken));

    public async Task<Result<PlanPreview>> PreviewPlanAsync(CreateAccountContributionPlanCommand command, CancellationToken cancellationToken = default)
    {
        AccountContributionPlan row;
        try
        {
            row = new AccountContributionPlan(
                command.AccountId,
                command.ContributorType,
                command.EffectiveDate,
                command.DollarAmountPerPayCycle,
                command.DollarAmountPerPayCycleAnnualIncrease,
                command.DollarAmountAnnual,
                command.DollarAmountAnnualIncrease,
                command.PercentagePerPayCycle,
                command.PercentagePerPayCycleAnnualIncrease,
                command.PercentageAnnual,
                command.PercentageAnnualIncrease);
        }
        catch (ArgumentException ex)
        {
            return Result<PlanPreview>.Failure(ex.Message);
        }

        var preview = SavingsCalculator.Preview(await loader.LoadAsync(cancellationToken), row);
        return preview is null
            ? Result<PlanPreview>.Failure($"Account with ID '{command.AccountId}' not found.")
            : Result<PlanPreview>.Success(preview);
    }
}
