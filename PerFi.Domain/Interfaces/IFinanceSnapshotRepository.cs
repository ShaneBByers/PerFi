using PerFi.Domain.Entities;
using PerFi.Domain.Results;

namespace PerFi.Domain.Interfaces;

public interface IFinanceSnapshotRepository
{
    Task<IReadOnlyList<FinanceSnapshot>> GetAllSnapshotsAsync(CancellationToken cancellationToken = default);
    Task<FinanceSnapshot?> GetSnapshotByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<Result<int>> AddSnapshotAsync(FinanceSnapshot snapshot, CancellationToken cancellationToken = default);
    Task<Result> UpdateSnapshotAsync(FinanceSnapshot snapshot, CancellationToken cancellationToken = default);
    Task<Result> UpdateSnapshotCellsAsync(IReadOnlyList<SnapshotCellUpdate> updates, CancellationToken cancellationToken = default);
    Task<Result> DeleteSnapshotAsync(int snapshotId, CancellationToken cancellationToken = default);
    Task<bool> WasSavedAsync(Guid saveId, CancellationToken cancellationToken = default);
    Task<int?> GetSnapshotIdByDateAsync(DateOnly date, CancellationToken cancellationToken = default);
    Task<Result> SetSaveIdAsync(int snapshotId, Guid saveId, CancellationToken cancellationToken = default);
}
