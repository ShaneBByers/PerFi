using PerFi.Domain.Entities;
using PerFi.Domain.Results;

namespace PerFi.Domain.Interfaces;

public interface IGoalRepository
{
    Task<IReadOnlyList<Goal>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<Result<int>> AddAsync(Goal goal, CancellationToken cancellationToken = default);
    Task<Result> UpdateAsync(Goal goal, CancellationToken cancellationToken = default);
    Task<Result> DeleteAsync(int id, CancellationToken cancellationToken = default);
}
