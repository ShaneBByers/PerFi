using Microsoft.EntityFrameworkCore;
using PerFi.Domain.Entities;
using PerFi.Domain.Interfaces;
using PerFi.Domain.Results;
using PerFi.Infrastructure.Entities;

namespace PerFi.Infrastructure.Services;

internal class GoalRepository(PerFiDbContext dbContext, ICurrentUserService currentUserService) : IGoalRepository
{
    public async Task<IReadOnlyList<Goal>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var entities = await dbContext.Goals
            .AsNoTracking()
            .Where(goal => goal.UserId == currentUserService.UserId)
            .OrderBy(goal => goal.Id)
            .ToListAsync(cancellationToken);

        return [.. entities.Select(e => new Goal(e.Name, e.Measure, e.TargetAmount, e.TargetDate, e.AccountId) { Id = e.Id })];
    }

    public async Task<Result<int>> AddAsync(Goal goal, CancellationToken cancellationToken = default)
    {
        if (!await OwnsAccountAsync(goal.AccountId, cancellationToken))
            return Result<int>.Failure($"Account with ID '{goal.AccountId}' not found.");

        var entity = new GoalEntity
        {
            UserId = currentUserService.UserId,
            Name = goal.Name,
            Measure = goal.Measure,
            TargetAmount = goal.TargetAmount,
            TargetDate = goal.TargetDate,
            AccountId = goal.AccountId
        };

        dbContext.Goals.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);

        return Result<int>.Success(entity.Id);
    }

    public async Task<Result> UpdateAsync(Goal goal, CancellationToken cancellationToken = default)
    {
        var entity = await FindAsync(goal.Id, cancellationToken);
        if (entity is null)
            return Result.Failure($"Goal with ID '{goal.Id}' not found.");

        if (!await OwnsAccountAsync(goal.AccountId, cancellationToken))
            return Result.Failure($"Account with ID '{goal.AccountId}' not found.");

        entity.Name = goal.Name;
        entity.Measure = goal.Measure;
        entity.TargetAmount = goal.TargetAmount;
        entity.TargetDate = goal.TargetDate;
        entity.AccountId = goal.AccountId;
        await dbContext.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }

    public async Task<Result> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var entity = await FindAsync(id, cancellationToken);
        if (entity is null)
            return Result.Failure($"Goal with ID '{id}' not found.");

        dbContext.Goals.Remove(entity);
        await dbContext.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }

    private async Task<bool> OwnsAccountAsync(int? accountId, CancellationToken cancellationToken)
        => accountId is null || await dbContext.Accounts.AnyAsync(
            a => a.Id == accountId && a.Institution.UserId == currentUserService.UserId, cancellationToken);

    private Task<GoalEntity?> FindAsync(int id, CancellationToken cancellationToken)
        => dbContext.Goals.FirstOrDefaultAsync(goal => goal.Id == id && goal.UserId == currentUserService.UserId, cancellationToken);
}
