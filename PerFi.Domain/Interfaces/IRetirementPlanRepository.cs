using PerFi.Domain.Entities;

namespace PerFi.Domain.Interfaces;

public interface IRetirementPlanRepository
{
    // Null until the user has saved assumptions.
    Task<RetirementAssumptions?> GetAssumptionsAsync(CancellationToken cancellationToken = default);
    Task SaveAssumptionsAsync(RetirementAssumptions assumptions, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AllocationStep>> GetAllocationAsync(CancellationToken cancellationToken = default);
    Task ReplaceAllocationAsync(IReadOnlyList<AllocationStep> steps, CancellationToken cancellationToken = default);
}
