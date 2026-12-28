using PerFi.Application.Interfaces;
using PerFi.Domain.Entities;
using PerFi.Domain.Entities.Insights;

namespace PerFi.Application.Services.Insights;

internal class ProgressService(FinanceDataLoader loader) : IProgressService
{
    public async Task<MilestoneSummary> GetMilestonesAsync(GoalMeasure series, CancellationToken cancellationToken = default)
        => ProgressCalculator.Milestones(await loader.LoadAsync(cancellationToken), series);

    public async Task<UpcomingSummary> GetUpcomingAsync(CancellationToken cancellationToken = default)
        => ProgressCalculator.Upcoming(await loader.LoadAsync(cancellationToken));

    public async Task<YearsSummary> GetYearsAsync(CancellationToken cancellationToken = default)
        => ProgressCalculator.Years(await loader.LoadAsync(cancellationToken));

    public async Task<DebtSummary> GetDebtAsync(CancellationToken cancellationToken = default)
        => ProgressCalculator.Debt(await loader.LoadAsync(cancellationToken));
}
