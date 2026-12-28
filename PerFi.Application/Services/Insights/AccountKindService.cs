using PerFi.Application.Interfaces;
using PerFi.Domain.Entities.Insights;
using PerFi.Domain.Interfaces;

namespace PerFi.Application.Services.Insights;

internal class AccountKindService(IAccountTypeRepository accountTypes) : IAccountKindService
{
    public async Task<IReadOnlyList<AccountTypeKind>> GetKindsAsync(CancellationToken cancellationToken = default)
        => [.. (await accountTypes.GetAllAccountTypesAsync(cancellationToken))
            .Select(type => new AccountTypeKind(type.Id, AccountKindMap.KindOf(type.Name)))];
}
