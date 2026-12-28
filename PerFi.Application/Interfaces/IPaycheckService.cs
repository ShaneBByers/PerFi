using PerFi.Application.Commands;
using PerFi.Domain.Entities;
using PerFi.Domain.Results;

namespace PerFi.Application.Interfaces;

public interface IPaycheckService
{
    Task<IReadOnlyList<Paycheck>> GetPaychecksAsync(CancellationToken cancellationToken = default);
    Task<Result<int>> CreateAsync(SavePaycheckCommand command, CancellationToken cancellationToken = default);
    Task<Result> UpdateAsync(int id, SavePaycheckCommand command, CancellationToken cancellationToken = default);
    Task<Result> DeleteAsync(int id, CancellationToken cancellationToken = default);
}
