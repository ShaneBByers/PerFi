using Microsoft.EntityFrameworkCore;
using PerFi.Domain.Entities;
using PerFi.Domain.Interfaces;
using PerFi.Domain.Results;
using PerFi.Infrastructure.Entities;

namespace PerFi.Infrastructure.Services;

internal class FinanceSnapshotRepository(
    PerFiDbContext dbContext,
    ICurrentUserService currentUserService)
    : IFinanceSnapshotRepository
{
    public async Task<IReadOnlyList<FinanceSnapshot>> GetAllSnapshotsAsync(CancellationToken cancellationToken = default)
    {
        var entities = await dbContext.FinanceSnapshots
            .AsNoTrackingWithIdentityResolution()
            .Where(s => s.UserId == currentUserService.UserId)
            .OrderBy(s => s.Date)
            .Include(s => s.AccountBalances)
                .ThenInclude(ab => ab.Account)
            .ToListAsync(cancellationToken);

        return [.. entities.Select(ToDomain)];
    }

    public async Task<FinanceSnapshot?> GetSnapshotByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var snapshotEntity = await dbContext.FinanceSnapshots
            .AsNoTracking()
            .Include(s => s.AccountBalances)
                .ThenInclude(ab => ab.Account)
            .FirstOrDefaultAsync(s => s.Id == id && s.UserId == currentUserService.UserId, cancellationToken);

        return snapshotEntity is null ? null : ToDomain(snapshotEntity);
    }

    private static FinanceSnapshot ToDomain(FinanceSnapshotEntity snapshot)
        => new(
            snapshot.Id,
            snapshot.Date,
            [.. snapshot.AccountBalances.Select(ab => new AccountBalance(ab.Account.ToDomain(), ab.Balance))]);

    public async Task<Result<int>> AddSnapshotAsync(FinanceSnapshot snapshot, CancellationToken cancellationToken = default)
    {
        var existingAccounts = await dbContext.Accounts
            .Where(a => snapshot.AccountBalances.Select(ab => ab.Account.Id).Contains(a.Id) && a.Institution!.UserId == currentUserService.UserId)
            .ToListAsync(cancellationToken);

        if (existingAccounts.Count != snapshot.AccountBalances.Select(ab => ab.Account.Id).Distinct().Count())
            return Result<int>.Failure("One or more accounts in the snapshot do not exist.");

        var snapshotEntity = new FinanceSnapshotEntity
        {
            Date = snapshot.Date,
            UserId = currentUserService.UserId,
            AccountBalances = [.. snapshot.AccountBalances.Select(ab => new AccountBalanceEntity
            {
                AccountId = ab.Account.Id,
                Account = existingAccounts.First(a => a.Id == ab.Account.Id),
                Balance = ab.Balance
            })]
        };

        dbContext.FinanceSnapshots.Add(snapshotEntity);
        await dbContext.SaveChangesAsync(cancellationToken);

        return Result<int>.Success(snapshotEntity.Id);
    }

    public async Task<Result> UpdateSnapshotAsync(FinanceSnapshot snapshot, CancellationToken cancellationToken = default)
    {
        var snapshotEntity = await dbContext.FinanceSnapshots
            .Include(s => s.AccountBalances)
            .FirstOrDefaultAsync(s => s.Id == snapshot.Id && s.UserId == currentUserService.UserId, cancellationToken);

        if (snapshotEntity is null)
            return Result.Failure($"Snapshot with ID '{snapshot.Id}' not found.");

        var accountIds = snapshot.AccountBalances.Select(ab => ab.Account.Id).Distinct().ToList();
        var existingAccounts = await dbContext.Accounts
            .Where(a => accountIds.Contains(a.Id) && a.Institution!.UserId == currentUserService.UserId)
            .ToListAsync(cancellationToken);

        if (existingAccounts.Count != accountIds.Count)
            return Result.Failure("One or more accounts in the snapshot do not exist.");

        dbContext.AccountBalances.RemoveRange(snapshotEntity.AccountBalances);

        snapshotEntity.Date = snapshot.Date;
        snapshotEntity.AccountBalances = [.. snapshot.AccountBalances.Select(ab => new AccountBalanceEntity
        {
            AccountId = ab.Account.Id,
            Account = existingAccounts.First(a => a.Id == ab.Account.Id),
            FinanceSnapshotId = snapshotEntity.Id,
            Balance = ab.Balance
        })];

        await dbContext.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }

    public async Task<Result> UpdateSnapshotCellsAsync(IReadOnlyList<SnapshotCellUpdate> updates, CancellationToken cancellationToken = default)
    {
        if (updates.Count == 0)
            return Result.Failure("At least one cell update is required.");

        try
        {
            // With connection retries on, a transaction has to run inside the execution strategy.
            return await dbContext.Database.CreateExecutionStrategy().ExecuteAsync(async token =>
            {
                dbContext.ChangeTracker.Clear();
                await using var transaction = await dbContext.Database.BeginTransactionAsync(token);

                var result = await ApplyCellsAsync(updates, token);
                if (result.IsSuccess)
                    await transaction.CommitAsync(token);

                return result;
            }, cancellationToken);
        }
        catch (Exception ex)
        {
            return Result.Failure($"Bulk snapshot update failed and was rolled back. {ex.Message}");
        }
    }

    private async Task<Result> ApplyCellsAsync(IReadOnlyList<SnapshotCellUpdate> updates, CancellationToken cancellationToken)
    {
        var snapshotIds = updates
            .Select(update => update.SnapshotId)
            .Distinct()
            .ToList();

        var accountIds = updates
            .Select(update => update.AccountId)
            .Distinct()
            .ToList();

        var snapshotEntities = await dbContext.FinanceSnapshots
            .Include(snapshot => snapshot.AccountBalances)
            .Where(snapshot => snapshotIds.Contains(snapshot.Id) && snapshot.UserId == currentUserService.UserId)
            .ToListAsync(cancellationToken);

        if (snapshotEntities.Count != snapshotIds.Count)
        {
            var foundSnapshotIds = snapshotEntities.Select(snapshot => snapshot.Id).ToHashSet();
            var missingSnapshotId = snapshotIds.First(id => !foundSnapshotIds.Contains(id));
            return Result.Failure($"Snapshot with ID '{missingSnapshotId}' not found.");
        }

        var existingAccounts = await dbContext.Accounts
            .Where(account => accountIds.Contains(account.Id) && account.Institution!.UserId == currentUserService.UserId)
            .ToDictionaryAsync(account => account.Id, cancellationToken);

        if (existingAccounts.Count != accountIds.Count)
        {
            var missingAccountId = accountIds.First(id => !existingAccounts.ContainsKey(id));
            return Result.Failure($"Account with ID '{missingAccountId}' does not exist.");
        }

        var snapshotsById = snapshotEntities.ToDictionary(snapshot => snapshot.Id);

        foreach (var update in updates)
        {
            var snapshot = snapshotsById[update.SnapshotId];
            var existingBalance = snapshot.AccountBalances.FirstOrDefault(balance => balance.AccountId == update.AccountId);

            if (existingBalance is not null)
            {
                existingBalance.Balance = update.Balance;
                continue;
            }

            snapshot.AccountBalances.Add(new AccountBalanceEntity
            {
                AccountId = update.AccountId,
                Account = existingAccounts[update.AccountId],
                FinanceSnapshotId = snapshot.Id,
                Balance = update.Balance
            });
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }

    public Task<bool> WasSavedAsync(Guid saveId, CancellationToken cancellationToken = default)
        => dbContext.FinanceSnapshots.AnyAsync(s => s.UserId == currentUserService.UserId && s.LastSaveId == saveId, cancellationToken);

    public async Task<int?> GetSnapshotIdByDateAsync(DateOnly date, CancellationToken cancellationToken = default)
        => await dbContext.FinanceSnapshots
            .Where(s => s.UserId == currentUserService.UserId && s.Date == date)
            .OrderByDescending(s => s.Id)
            .Select(s => (int?)s.Id)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<Result> SetSaveIdAsync(int snapshotId, Guid saveId, CancellationToken cancellationToken = default)
    {
        var entity = await dbContext.FinanceSnapshots
            .FirstOrDefaultAsync(s => s.Id == snapshotId && s.UserId == currentUserService.UserId, cancellationToken);

        if (entity is null)
            return Result.Failure($"Snapshot with ID '{snapshotId}' not found.");

        entity.LastSaveId = saveId;
        await dbContext.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<Result> DeleteSnapshotAsync(int snapshotId, CancellationToken cancellationToken = default)
    {
        var snapshotEntity = await dbContext.FinanceSnapshots
            .Include(s => s.AccountBalances)
            .FirstOrDefaultAsync(s => s.Id == snapshotId && s.UserId == currentUserService.UserId, cancellationToken);

        if (snapshotEntity is null)
            return Result.Failure($"Snapshot with ID '{snapshotId}' not found.");

        dbContext.AccountBalances.RemoveRange(snapshotEntity.AccountBalances);
        dbContext.FinanceSnapshots.Remove(snapshotEntity);
        await dbContext.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}