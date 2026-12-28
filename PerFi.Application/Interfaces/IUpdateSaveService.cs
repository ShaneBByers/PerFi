using PerFi.Application.Commands;
using PerFi.Domain.Results;

namespace PerFi.Application.Interfaces;

public interface IUpdateSaveService
{
    // The value is true when this save had already been applied.
    Task<Result<bool>> SaveAsync(SaveUpdateCommand command, CancellationToken cancellationToken = default);
}
