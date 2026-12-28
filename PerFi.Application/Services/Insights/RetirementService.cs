using PerFi.Application.Interfaces;
using PerFi.Domain.Entities.Insights;

namespace PerFi.Application.Services.Insights;

internal class RetirementService(FinanceDataLoader loader, INetWorthProjectionService projectionService) : IRetirementService
{
    public async Task<RetirementOverview> GetOverviewAsync(CancellationToken cancellationToken = default)
    {
        var periods = await projectionService.GetProjectionAsync(cancellationToken);
        return RetirementCalculator.Overview(await loader.LoadAsync(cancellationToken), periods);
    }
}
