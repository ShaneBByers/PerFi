using PerFi.Domain.Entities.Insights;

namespace PerFi.Application.Interfaces;

public interface IRetirementService
{
    Task<RetirementOverview> GetOverviewAsync(CancellationToken cancellationToken = default);
}
