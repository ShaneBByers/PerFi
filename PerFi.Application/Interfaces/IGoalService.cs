using PerFi.Domain.Entities;
using PerFi.Domain.Entities.Insights;
using PerFi.Domain.Results;

namespace PerFi.Application.Interfaces;

public interface IGoalService
{
    Task<IReadOnlyList<Goal>> GetGoalsAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<GoalProgress>> GetProgressAsync(CancellationToken cancellationToken = default);
    Task<Result<int>> CreateAsync(Commands.SaveGoalCommand command, CancellationToken cancellationToken = default);
    Task<Result> UpdateAsync(int id, Commands.SaveGoalCommand command, CancellationToken cancellationToken = default);
    Task<Result> DeleteAsync(int id, CancellationToken cancellationToken = default);
}
