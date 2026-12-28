using PerFi.Domain.Entities.Insights;

namespace PerFi.Application.Interfaces;

public interface IProgressService
{
    Task<MilestoneSummary> GetMilestonesAsync(MilestoneSeries series, CancellationToken cancellationToken = default);
    Task<UpcomingSummary> GetUpcomingAsync(CancellationToken cancellationToken = default);
    Task<YearsSummary> GetYearsAsync(CancellationToken cancellationToken = default);
    Task<DebtSummary> GetDebtAsync(CancellationToken cancellationToken = default);
}
