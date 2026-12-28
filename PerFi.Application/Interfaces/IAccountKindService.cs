using PerFi.Domain.Entities.Insights;

namespace PerFi.Application.Interfaces;

public interface IAccountKindService
{
    Task<IReadOnlyList<AccountTypeKind>> GetKindsAsync(CancellationToken cancellationToken = default);
}
