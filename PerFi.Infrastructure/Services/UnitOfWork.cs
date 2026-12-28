using System.Data;
using Microsoft.EntityFrameworkCore;
using PerFi.Domain.Interfaces;
using PerFi.Domain.Results;

namespace PerFi.Infrastructure.Services;

internal class UnitOfWork(PerFiDbContext dbContext) : IUnitOfWork
{
    public Task<TResult> ExecuteAsync<TResult>(Func<CancellationToken, Task<TResult>> action, CancellationToken cancellationToken = default)
        where TResult : Result
        => dbContext.Database.CreateExecutionStrategy().ExecuteAsync(async token =>
        {
            dbContext.ChangeTracker.Clear();

            // Serializable so two copies of the same save cannot both pass the "already saved" check.
            await using var transaction = await dbContext.Database.BeginTransactionAsync(IsolationLevel.Serializable, token);
            var result = await action(token);

            if (result.IsSuccess)
                await transaction.CommitAsync(token);
            else
                await transaction.RollbackAsync(token);

            return result;
        }, cancellationToken);
}
