using PerFi.Domain.Entities;
using PerFi.Domain.Results;

namespace PerFi.Domain.Interfaces;

public interface IPaycheckRepository
{
    Task<IReadOnlyList<Paycheck>> GetPaychecksAsync(CancellationToken cancellationToken = default);

    // The paycheck, its deductions and its contributions are saved together.
    Task<Result<int>> AddPaycheckAsync(Paycheck paycheck, IReadOnlyList<Contribution> contributions, CancellationToken cancellationToken = default);

    // Null contributions keep the linked ones. Otherwise they are the full list, matched by ID;
    // linked ones left out are deleted unless named in unlinkedIds, which keeps them as one-offs.
    Task<Result> UpdatePaycheckAsync(
        Paycheck paycheck,
        IReadOnlyList<Contribution>? contributions,
        IReadOnlyList<int>? unlinkedIds = null,
        CancellationToken cancellationToken = default);

    // Linked contributions are kept as one-off contributions.
    Task<Result> DeletePaycheckAsync(int id, CancellationToken cancellationToken = default);
}
