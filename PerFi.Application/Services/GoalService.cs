using PerFi.Application.Commands;
using PerFi.Application.Interfaces;
using PerFi.Application.Services.Insights;
using PerFi.Domain.Entities;
using PerFi.Domain.Entities.Insights;
using PerFi.Domain.Interfaces;
using PerFi.Domain.Results;

namespace PerFi.Application.Services;

internal class GoalService(IGoalRepository goals, FinanceDataLoader loader) : IGoalService
{
    public Task<IReadOnlyList<Goal>> GetGoalsAsync(CancellationToken cancellationToken = default)
        => goals.GetAllAsync(cancellationToken);

    public async Task<IReadOnlyList<GoalProgress>> GetProgressAsync(CancellationToken cancellationToken = default)
    {
        var data = await loader.LoadAsync(cancellationToken);
        return GoalCalculator.Progress(data, new Ledger(data));
    }

    public async Task<Result<int>> CreateAsync(SaveGoalCommand command, CancellationToken cancellationToken = default)
    {
        try
        {
            return await goals.AddAsync(ToGoal(command), cancellationToken);
        }
        catch (ArgumentException ex)
        {
            return Result<int>.Failure(ex.Message);
        }
    }

    public async Task<Result> UpdateAsync(int id, SaveGoalCommand command, CancellationToken cancellationToken = default)
    {
        try
        {
            var goal = ToGoal(command);
            goal.Id = id;
            return await goals.UpdateAsync(goal, cancellationToken);
        }
        catch (ArgumentException ex)
        {
            return Result.Failure(ex.Message);
        }
    }

    public Task<Result> DeleteAsync(int id, CancellationToken cancellationToken = default)
        => goals.DeleteAsync(id, cancellationToken);

    private static Goal ToGoal(SaveGoalCommand command)
        => new(command.Name, command.Measure, command.TargetAmount, command.TargetDate);
}
