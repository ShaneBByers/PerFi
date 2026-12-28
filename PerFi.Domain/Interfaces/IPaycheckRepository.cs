using PerFi.Domain.Entities;
using PerFi.Domain.Results;

namespace PerFi.Domain.Interfaces;

public interface IPaycheckRepository
{
    Task<IReadOnlyList<Paycheck>> GetPaychecksAsync(CancellationToken cancellationToken = default);

    // The paycheck, its deductions and its contributions are saved together.
    Task<Result<int>> AddPaycheckAsync(Paycheck paycheck, IReadOnlyList<Contribution> contributions, CancellationToken cancellationToken = default);

    // Null contributions keep the linked ones; otherwise they are replaced.
    Task<Result> UpdatePaycheckAsync(Paycheck paycheck, IReadOnlyList<Contribution>? contributions, CancellationToken cancellationToken = default);

    // Linked contributions are kept as one-off contributions.
    Task<Result> DeletePaycheckAsync(int id, CancellationToken cancellationToken = default);
}
