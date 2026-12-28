using PerFi.Application.Commands;
using PerFi.Application.Interfaces;
using PerFi.Domain.Entities;
using PerFi.Domain.Interfaces;
using PerFi.Domain.Results;

namespace PerFi.Application.Services;

internal class AccountService(
    IAccountRepository accountRepository,
    IInstitutionRepository institutionRepository)
    : IAccountService
{
    public async Task<IReadOnlyList<Account>> GetAllAccountsAsync(CancellationToken cancellationToken = default)
        => await accountRepository.GetAllAccountsAsync(cancellationToken);

    public async Task<Account?> GetAccountByIdAsync(int id, CancellationToken cancellationToken = default)
        => await accountRepository.GetAccountByIdAsync(id, cancellationToken);

    public async Task<Result<Account>> CreateAccountAsync(CreateAccountCommand command, CancellationToken cancellationToken = default)
    {
        if (command is null)
            return Result<Account>.Failure("Create account command cannot be null.");

        if (StockError(command.StockPercentage) is { } error)
            return Result<Account>.Failure(error);

        var institution = await institutionRepository.GetInstitutionByIdAsync(command.InstitutionId, cancellationToken);
        if (institution is null)
            return Result<Account>.Failure($"Institution with ID '{command.InstitutionId}' not found.");

        try
        {
            var account = new Account(command.AccountName, command.Kind)
            {
                TaxTreatment = command.TaxTreatment,
                ClosedDate = command.ClosedDate,
                StockPercentage = command.StockPercentage
            };
            var result = await accountRepository.AddAccountAsync(account, command.InstitutionId, cancellationToken);

            if (!result.IsSuccess)
                return Result<Account>.Failure(result.Error);

            account.Id = result.Value;
            return Result<Account>.Success(account);
        }
        catch (ArgumentException ex)
        {
            return Result<Account>.Failure(ex.Message);
        }
    }

    public async Task<Result> UpdateAccountAsync(UpdateAccountCommand command, CancellationToken cancellationToken = default)
    {
        if (StockError(command.StockPercentage) is { } error)
            return Result.Failure(error);

        var existing = await accountRepository.GetAccountByIdAsync(command.AccountId, cancellationToken);
        if (existing is null)
            return Result.Failure($"Account with ID '{command.AccountId}' not found.");

        var institution = await institutionRepository.GetInstitutionByIdAsync(command.InstitutionId, cancellationToken);
        if (institution is null)
            return Result.Failure($"Institution with ID '{command.InstitutionId}' not found.");

        // Closing must not hide money that is already recorded.
        if (command.ClosedDate is { } closed
            && await accountRepository.GetLastBalanceDateAsync(command.AccountId, cancellationToken) is { } lastBalance
            && lastBalance >= closed)
        {
            return Result.Failure($"The account has a balance on {lastBalance:yyyy-MM-dd}. Choose a later closed date.");
        }

        try
        {
            var account = new Account(command.AccountId, command.AccountName, command.Kind)
            {
                TaxTreatment = command.TaxTreatment,
                ClosedDate = command.ClosedDate,
                StockPercentage = command.StockPercentage
            };
            return await accountRepository.UpdateAccountAsync(account, command.InstitutionId, cancellationToken);
        }
        catch (ArgumentException ex)
        {
            return Result.Failure(ex.Message);
        }
    }

    private static string? StockError(decimal? share)
        => share is < 0 or > 100 ? "Stocks must be from 0% to 100%." : null;

    public async Task<Result> DeleteAccountAsync(int accountId, CancellationToken cancellationToken = default)
        => await accountRepository.DeleteAccountAsync(accountId, cancellationToken);

    public async Task<Result> ReorderAccountsAsync(ReorderAccountCommand command, CancellationToken cancellationToken = default)
    {
        if (command is null)
            return Result.Failure("Reorder accounts command cannot be null.");

        return await accountRepository.ReorderAccountsAsync(command.OrderedAccountIds, cancellationToken);
    }
}