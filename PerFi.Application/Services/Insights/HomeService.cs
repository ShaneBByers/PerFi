using PerFi.Application.Interfaces;
using PerFi.Domain.Entities.Insights;

namespace PerFi.Application.Services.Insights;

internal class HomeService(FinanceDataLoader loader) : IHomeService
{
    public async Task<HomeOverview> GetOverviewAsync(EntryRange range, CancellationToken cancellationToken = default)
        => HomeCalculator.Calculate(await loader.LoadAsync(cancellationToken), range);
}
