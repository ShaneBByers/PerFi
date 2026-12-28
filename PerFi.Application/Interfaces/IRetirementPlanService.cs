using PerFi.Domain.Entities;
using PerFi.Domain.Results;

namespace PerFi.Application.Interfaces;

public sealed record RetirementSettings(RetirementAssumptions Assumptions, IReadOnlyList<AllocationStep> Allocation);

public interface IRetirementPlanService
{
    Task<RetirementSettings> GetSettingsAsync(CancellationToken cancellationToken = default);
    Task<Result> SaveAssumptionsAsync(RetirementAssumptions assumptions, CancellationToken cancellationToken = default);
    Task<Result> SaveAllocationAsync(IReadOnlyList<AllocationStep> steps, CancellationToken cancellationToken = default);
}
