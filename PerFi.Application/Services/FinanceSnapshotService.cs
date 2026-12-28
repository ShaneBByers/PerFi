using PerFi.Application.Commands;
using PerFi.Application.Interfaces;
using PerFi.Domain.Entities;
using PerFi.Domain.Interfaces;
using PerFi.Domain.Results;

namespace PerFi.Application.Services;

internal class FinanceSnapshotService(
    IFinanceSnapshotRepository financeSnapshotRepository,
    IAccountRepository accountRepository)
    : IFinanceSnapshotService
{
    public async Task<IReadOnlyList<FinanceSnapshot>> GetAllSnapshotsAsync(CancellationToken cancellationToken = default)
        => await financeSnapshotRepository.GetAllSnapshotsAsync(cancellationToken);

    public async Task<FinanceSnapshot?> GetSnapshotByIdAsync(int id, CancellationToken cancellationToken = default)
        => await financeSnapshotRepository.GetSnapshotByIdAsync(id, cancellationToken);

    public async Task<Result<FinanceSnapshot>> CreateSnapshotAsync(CreateFinanceSnapshotCommand command, CancellationToken cancellationToken = default)
    {
        if (command is null)
            return Result<FinanceSnapshot>.Failure("Create snapshot command cannot be null.");

        var accountBalancesResult = await BuildAccountBalancesAsync(command.SnapshotDate, command.AccountIdToBalanceMap, cancellationToken);
        if (!accountBalancesResult.IsSuccess)
            return Result<FinanceSnapshot>.Failure(accountBalancesResult.Error ?? "Unable to build account balances.");

        try
        {
            var snapshot = new FinanceSnapshot(command.SnapshotDate, accountBalancesResult.Value!);
            var result = await financeSnapshotRepository.AddSnapshotAsync(snapshot, cancellationToken);

            if (!result.IsSuccess)
                return Result<FinanceSnapshot>.Failure(result.Error);

            snapshot.Id = result.Value;
            return Result<FinanceSnapshot>.Success(snapshot);
        }
        catch (ArgumentException ex)
        {
            return Result<FinanceSnapshot>.Failure(ex.Message);
        }
    }

    public async Task<Result> UpdateSnapshotAsync(UpdateFinanceSnapshotCommand command, CancellationToken cancellationToken = default)
    {
        var existing = await financeSnapshotRepository.GetSnapshotByIdAsync(command.SnapshotId, cancellationToken);
        if (existing is null)
            return Result.Failure($"Snapshot with ID '{command.SnapshotId}' not found.");

        var accountBalancesResult = await BuildAccountBalancesAsync(command.SnapshotDate, command.AccountIdToBalanceMap, cancellationToken);
        if (!accountBalancesResult.IsSuccess)
            return Result.Failure(accountBalancesResult.Error ?? "Unable to build account balances.");

        try
        {
            var snapshot = new FinanceSnapshot(command.SnapshotId, command.SnapshotDate, accountBalancesResult.Value!);
            return await financeSnapshotRepository.UpdateSnapshotAsync(snapshot, cancellationToken);
        }
        catch (ArgumentException ex)
        {
            return Result.Failure(ex.Message);
        }
    }

    public async Task<Result> UpdateSnapshotCellsAsync(BulkUpdateFinanceSnapshotCellsCommand command, CancellationToken cancellationToken = default)
    {
        if (command is null)
            return Result.Failure("Bulk update command cannot be null.");

        if (command.Updates.Count == 0)
            return Result.Failure("At least one cell update is required.");

        if (command.Updates.Any(update => update.SnapshotId <= 0))
            return Result.Failure("All snapshot IDs must be greater than zero.");

        if (command.Updates.Any(update => update.AccountId <= 0))
            return Result.Failure("All account IDs must be greater than zero.");

        var normalizedUpdates = command.Updates
            .GroupBy(update => (update.SnapshotId, update.AccountId))
            .Select(group => group.Last())
            .Select(update => new SnapshotCellUpdate(
                update.SnapshotId,
                update.AccountId,
                update.Balance))
            .ToList();

        if (await ClosedAccountErrorAsync(normalizedUpdates, cancellationToken) is { } error)
            return Result.Failure(error);

        return await financeSnapshotRepository.UpdateSnapshotCellsAsync(normalizedUpdates, cancellationToken);
    }

    private async Task<string?> ClosedAccountErrorAsync(IReadOnlyList<SnapshotCellUpdate> updates, CancellationToken cancellationToken)
    {
        foreach (var group in updates.Where(update => update.Balance != 0).GroupBy(update => update.AccountId))
        {
            var account = await accountRepository.GetAccountByIdAsync(group.Key, cancellationToken);
            if (account?.ClosedDate is not { } closed)
                continue;

            foreach (var update in group)
            {
                var snapshot = await financeSnapshotRepository.GetSnapshotByIdAsync(update.SnapshotId, cancellationToken);
                if (snapshot is not null && closed <= snapshot.Date)
                    return $"Account '{account.Name}' was closed on {closed:yyyy-MM-dd}.";
            }
        }

        return null;
    }

    public async Task<Result> DeleteSnapshotAsync(int snapshotId, CancellationToken cancellationToken = default)
        => await financeSnapshotRepository.DeleteSnapshotAsync(snapshotId, cancellationToken);

    private async Task<Result<IReadOnlyList<AccountBalance>>> BuildAccountBalancesAsync(
        DateOnly date,
        IReadOnlyDictionary<int, decimal>? accountIdToBalanceMap,
        CancellationToken cancellationToken)
    {
        if (accountIdToBalanceMap is null || accountIdToBalanceMap.Count == 0)
            return Result<IReadOnlyList<AccountBalance>>.Failure("A snapshot must contain at least one account balance.");

        var accountBalances = new List<AccountBalance>();

        foreach (var (accountId, balance) in accountIdToBalanceMap)
        {
            var account = await accountRepository.GetAccountByIdAsync(accountId, cancellationToken);
            if (account is null)
                return Result<IReadOnlyList<AccountBalance>>.Failure($"Account with ID '{accountId}' does not exist.");

            if (balance != 0 && account.ClosedDate <= date)
                return Result<IReadOnlyList<AccountBalance>>.Failure($"Account '{account.Name}' was closed on {account.ClosedDate:yyyy-MM-dd}.");

            try
            {
                accountBalances.Add(new AccountBalance(account, balance));
            }
            catch (ArgumentException ex)
            {
                return Result<IReadOnlyList<AccountBalance>>.Failure(ex.Message);
            }
        }

        return Result<IReadOnlyList<AccountBalance>>.Success(accountBalances);
    }
}