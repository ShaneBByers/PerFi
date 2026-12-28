using PerFi.Blazor.Contracts;

namespace PerFi.Blazor.Services;

public interface IAccountsApiClient
{
    Task<IReadOnlyList<AccountResponse>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<AccountResponse?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<ApiResult> CreateAsync(CreateAccountRequest request, CancellationToken cancellationToken = default);
    Task<ApiResult> UpdateAsync(int id, UpdateAccountRequest request, CancellationToken cancellationToken = default);
    Task<ApiResult> DeleteAsync(int id, CancellationToken cancellationToken = default);
    Task<ApiResult> ReorderAsync(IReadOnlyList<int> orderedAccountIds, CancellationToken cancellationToken = default);
}
