using PerFi.Domain.Entities.Insights;

namespace PerFi.Application.Interfaces;

public interface IHomeService
{
    Task<HomeOverview> GetOverviewAsync(EntryRange range, CancellationToken cancellationToken = default);
}
