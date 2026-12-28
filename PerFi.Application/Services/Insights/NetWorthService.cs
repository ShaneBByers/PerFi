using PerFi.Application.Interfaces;
using PerFi.Domain.Entities.Insights;

namespace PerFi.Application.Services.Insights;

internal class NetWorthService(FinanceDataLoader loader) : INetWorthService
{
    public async Task<NetWorthSummary> GetSummaryAsync(EntryRange range, CancellationToken cancellationToken = default)
        => NetWorthCalculator.Summary(await loader.LoadAsync(cancellationToken), range);

    public async Task<InvestmentsSummary> GetInvestmentsAsync(EntryRange range, CancellationToken cancellationToken = default)
        => NetWorthCalculator.Investments(await loader.LoadAsync(cancellationToken), range);

    public async Task<HistorySummary> GetHistoryAsync(EntryRange range, CancellationToken cancellationToken = default)
        => NetWorthCalculator.History(await loader.LoadAsync(cancellationToken), range);
}
