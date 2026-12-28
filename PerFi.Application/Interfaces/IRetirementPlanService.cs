using PerFi.Domain.Entities;
using PerFi.Domain.Results;

namespace PerFi.Application.Interfaces;

// The stock and bond split in effect at an age, with its expected return after inflation.
public sealed record AllocationPoint(int Age, decimal StockPercentage, decimal ReturnPercentage);

public sealed record RetirementSettings(
    RetirementAssumptions Assumptions,
    IReadOnlyList<AllocationStep> Allocation,
    IReadOnlyList<AllocationPoint> Mix);

public interface IRetirementPlanService
{
    Task<RetirementSettings> GetSettingsAsync(CancellationToken cancellationToken = default);
    Task<Result> SaveAssumptionsAsync(RetirementAssumptions assumptions, CancellationToken cancellationToken = default);
    Task<Result> SaveAllocationAsync(IReadOnlyList<AllocationStep> steps, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<RetirementScenario>> GetScenariosAsync(CancellationToken cancellationToken = default);
    Task<Result<int>> SaveScenarioAsync(RetirementScenario scenario, CancellationToken cancellationToken = default);
    Task<Result> DeleteScenarioAsync(int id, CancellationToken cancellationToken = default);
}
