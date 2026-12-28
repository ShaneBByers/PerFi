using PerFi.Domain.Entities.Insights;

namespace PerFi.Application.Interfaces;

public interface INetWorthService
{
    Task<NetWorthSummary> GetSummaryAsync(EntryRange range, CancellationToken cancellationToken = default);
    Task<InvestmentsSummary> GetInvestmentsAsync(EntryRange range, CancellationToken cancellationToken = default);
    Task<HistorySummary> GetHistoryAsync(EntryRange range, CancellationToken cancellationToken = default);
}
