using PerFi.Application.Commands;
using PerFi.Domain.Entities.Insights;
using PerFi.Domain.Results;

namespace PerFi.Application.Interfaces;

public interface ISavingsService
{
    Task<ContributionsYear> GetContributionsAsync(int? year, CancellationToken cancellationToken = default);
    Task<PaycheckYear> GetPaycheckAsync(int? year, CancellationToken cancellationToken = default);
    Task<PlanOverview> GetPlanAsync(CancellationToken cancellationToken = default);
    Task<Result<PlanPreview>> PreviewPlanAsync(CreateAccountContributionPlanCommand command, CancellationToken cancellationToken = default);
}
