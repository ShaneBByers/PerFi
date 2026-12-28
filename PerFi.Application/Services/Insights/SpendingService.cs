using PerFi.Application.Interfaces;
using PerFi.Domain.Entities.Insights;

namespace PerFi.Application.Services.Insights;

internal class SpendingService(FinanceDataLoader loader) : ISpendingService
{
    public async Task<SpendingSummary> GetSummaryAsync(DateOnly? month, CancellationToken cancellationToken = default)
        => SpendingCalculator.Summary(await loader.LoadAsync(cancellationToken), month);
}
