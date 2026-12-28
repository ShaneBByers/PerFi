using PerFi.Application.Commands;
using PerFi.Application.Interfaces;
using PerFi.Application.Services.Insights;
using PerFi.Domain.Entities;
using PerFi.Domain.Entities.Insights;
using PerFi.Domain.Interfaces;
using PerFi.Domain.Results;

namespace PerFi.Application.Services;

internal class GoalService(IGoalRepository goals, FinanceDataLoader loader, IAccountRepository accounts) : IGoalService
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
        if (await AccountErrorAsync(command, cancellationToken) is { } error)
            return Result<int>.Failure(error);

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
        if (await AccountErrorAsync(command, cancellationToken) is { } error)
            return Result.Failure(error);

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

    private async Task<string?> AccountErrorAsync(SaveGoalCommand command, CancellationToken cancellationToken)
    {
        if (!Goal.IsAboutOneAccount(command.Measure) || command.AccountId is not { } id)
            return null;

        var account = await accounts.GetAccountByIdAsync(id, cancellationToken);
        if (account is null)
            return $"Account with ID '{id}' not found.";

        if (Goal.Fits(command.Measure, account.Kind))
            return null;

        return command.Measure == GoalMeasure.DebtPayoff ? "Choose a debt account." : "Use a debt payoff goal for a debt.";
    }

    private static Goal ToGoal(SaveGoalCommand command)
        => new(command.Name, command.Measure, command.TargetAmount, command.TargetDate, command.AccountId);
}
