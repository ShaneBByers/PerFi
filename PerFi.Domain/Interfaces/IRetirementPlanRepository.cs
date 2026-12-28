using PerFi.Domain.Entities;
using PerFi.Domain.Results;

namespace PerFi.Domain.Interfaces;

public interface IRetirementPlanRepository
{
    // Null until the user has saved assumptions.
    Task<RetirementAssumptions?> GetAssumptionsAsync(CancellationToken cancellationToken = default);
    Task SaveAssumptionsAsync(RetirementAssumptions assumptions, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AllocationStep>> GetAllocationAsync(CancellationToken cancellationToken = default);
    Task ReplaceAllocationAsync(IReadOnlyList<AllocationStep> steps, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<RetirementScenario>> GetScenariosAsync(CancellationToken cancellationToken = default);
    // An ID of 0 adds a scenario.
    Task<Result<int>> SaveScenarioAsync(RetirementScenario scenario, CancellationToken cancellationToken = default);
    Task<Result> DeleteScenarioAsync(int id, CancellationToken cancellationToken = default);
}
