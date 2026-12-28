using PerFi.Application.Commands;
using PerFi.Application.Interfaces;
using PerFi.Domain.Interfaces;
using PerFi.Domain.Results;

namespace PerFi.Application.Services;

// Saves an entry with its paychecks and contributions, or none of them.
internal class UpdateSaveService(
    IUnitOfWork unitOfWork,
    IFinanceSnapshotRepository snapshotRepository,
    IFinanceSnapshotService snapshots,
    IPaycheckService paychecks,
    IContributionService contributions)
    : IUpdateSaveService
{
    public async Task<Result<bool>> SaveAsync(SaveUpdateCommand command, CancellationToken cancellationToken = default)
    {
        if (command.SaveId == Guid.Empty)
            return Result<bool>.Failure("Save ID is required.");
        if (command.Date == default)
            return Result<bool>.Failure("Date is required.");

        return await unitOfWork.ExecuteAsync(token => ApplyAsync(command, token), cancellationToken);
    }

    private async Task<Result<bool>> ApplyAsync(SaveUpdateCommand command, CancellationToken cancellationToken)
    {
        if (await snapshotRepository.WasSavedAsync(command.SaveId, cancellationToken))
            return Result<bool>.Success(true);

        var entry = await SaveEntryAsync(command, cancellationToken);
        if (entry.IsFailure)
            return Result<bool>.Failure(entry.Error);

        var marked = await snapshotRepository.SetSaveIdAsync(entry.Value, command.SaveId, cancellationToken);
        if (marked.IsFailure)
            return Result<bool>.Failure(marked.Error);

        foreach (var paycheck in command.Paychecks ?? [])
        {
            var result = await paychecks.CreateAsync(paycheck, cancellationToken);
            if (result.IsFailure)
                return Result<bool>.Failure(result.Error);
        }

        foreach (var contribution in command.Contributions ?? [])
        {
            var result = await contributions.CreateContributionAsync(contribution, cancellationToken);
            if (result.IsFailure)
                return Result<bool>.Failure(result.Error);
        }

        return Result<bool>.Success(false);
    }

    // Replaces the entry already on the date, if there is one.
    private async Task<Result<int>> SaveEntryAsync(SaveUpdateCommand command, CancellationToken cancellationToken)
    {
        if (await snapshotRepository.GetSnapshotIdByDateAsync(command.Date, cancellationToken) is { } id)
        {
            var updated = await snapshots.UpdateSnapshotAsync(
                new UpdateFinanceSnapshotCommand(id, command.Date, command.AccountIdToBalanceMap), cancellationToken);
            return updated.IsFailure ? Result<int>.Failure(updated.Error) : Result<int>.Success(id);
        }

        var created = await snapshots.CreateSnapshotAsync(
            new CreateFinanceSnapshotCommand(command.Date, command.AccountIdToBalanceMap), cancellationToken);
        return created.IsFailure ? Result<int>.Failure(created.Error) : Result<int>.Success(created.Value!.Id);
    }
}
