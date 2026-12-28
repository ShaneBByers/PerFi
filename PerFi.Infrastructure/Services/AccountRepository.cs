using Microsoft.EntityFrameworkCore;
using PerFi.Domain.Entities;
using PerFi.Domain.Interfaces;
using PerFi.Domain.Results;
using PerFi.Infrastructure.Entities;

namespace PerFi.Infrastructure.Services;

internal class AccountRepository(
    PerFiDbContext dbContext,
    ICurrentUserService currentUserService)
    : IAccountRepository
{
    public async Task<IReadOnlyList<Account>> GetAllAccountsAsync(CancellationToken cancellationToken = default)
    {
        var entities = await dbContext.Accounts
            .AsNoTracking()
            .Where(a => a.Institution!.UserId == currentUserService.UserId)
            .OrderBy(a => a.InstitutionId)
            .ThenBy(a => a.DisplayOrder)
            .ThenBy(a => a.Name)
            .ThenBy(a => a.Id)
            .ToListAsync(cancellationToken);

        return [.. entities.Select(entity => entity.ToDomain())];
    }

    public async Task<Account?> GetAccountByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var accountEntity = await dbContext.Accounts
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.Id == id && a.Institution!.UserId == currentUserService.UserId, cancellationToken);

        return accountEntity?.ToDomain();
    }

    public async Task<Result<int>> AddAccountAsync(Account account, int institutionId, CancellationToken cancellationToken = default)
    {
        var institution = await dbContext.Institutions
            .FirstOrDefaultAsync(i => i.Id == institutionId && i.UserId == currentUserService.UserId, cancellationToken);

        if (institution == null)
            return Result<int>.Failure($"Institution with ID '{institutionId}' does not exist.");

        var nextDisplayOrder = await dbContext.Accounts
            .Where(accountEntity => accountEntity.InstitutionId == institution.Id)
            .Select(accountEntity => (int?)accountEntity.DisplayOrder)
            .MaxAsync(cancellationToken) ?? 0;

        var newAccount = new AccountEntity
        {
            Name = account.Name,
            DisplayOrder = nextDisplayOrder + 1,
            InstitutionId = institution.Id,
            Kind = account.Kind,
            TaxTreatment = account.TaxTreatment,
            ClosedDate = account.ClosedDate,
            StockPercentage = account.StockPercentage
        };

        // Add directly rather than via institution.Accounts, which isn't loaded when the institution query above doesn't Include it.
        dbContext.Accounts.Add(newAccount);

        await dbContext.SaveChangesAsync(cancellationToken);

        return Result<int>.Success(newAccount.Id);
    }

    public async Task<Result> UpdateAccountAsync(Account account, int institutionId, CancellationToken cancellationToken = default)
    {
        var accountEntity = await dbContext.Accounts
            .FirstOrDefaultAsync(a => a.Id == account.Id && a.Institution!.UserId == currentUserService.UserId, cancellationToken);

        if (accountEntity is null)
            return Result.Failure($"Account with ID '{account.Id}' not found.");

        var institution = await dbContext.Institutions
            .FirstOrDefaultAsync(i => i.Id == institutionId && i.UserId == currentUserService.UserId, cancellationToken);

        if (institution is null)
            return Result.Failure($"Institution with ID '{institutionId}' does not exist.");

        var measures = await dbContext.Goals
            .Where(g => g.AccountId == account.Id)
            .Select(g => g.Measure)
            .ToListAsync(cancellationToken);
        if (measures.Any(measure => !Goal.Fits(measure, account.Kind)))
            return Result.Failure("A goal uses this account. Delete the goal before changing the account type.");

        if (accountEntity.InstitutionId != institution.Id)
        {
            var nextDisplayOrder = await dbContext.Accounts
                .Where(a => a.InstitutionId == institution.Id)
                .Select(a => (int?)a.DisplayOrder)
                .MaxAsync(cancellationToken) ?? 0;

            accountEntity.DisplayOrder = nextDisplayOrder + 1;
        }

        accountEntity.Name = account.Name;
        accountEntity.Kind = account.Kind;
        accountEntity.TaxTreatment = account.TaxTreatment;
        accountEntity.ClosedDate = account.ClosedDate;
        accountEntity.StockPercentage = account.StockPercentage;
        accountEntity.InstitutionId = institution.Id;

        await dbContext.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }

    // The latest entry holding a non-zero balance for the account.
    public async Task<DateOnly?> GetLastBalanceDateAsync(int accountId, CancellationToken cancellationToken = default)
        => await dbContext.AccountBalances
            .Where(balance => balance.AccountId == accountId && balance.Balance != 0
                && balance.FinanceSnapshot.UserId == currentUserService.UserId)
            .MaxAsync(balance => (DateOnly?)balance.FinanceSnapshot.Date, cancellationToken);

    public async Task<Result> DeleteAccountAsync(int accountId, CancellationToken cancellationToken = default)
    {
        var accountEntity = await dbContext.Accounts
            .FirstOrDefaultAsync(a => a.Id == accountId && a.Institution!.UserId == currentUserService.UserId, cancellationToken);

        if (accountEntity is null)
            return Result.Failure($"Account with ID '{accountId}' not found.");

        var hasBalances = await dbContext.AccountBalances
            .AnyAsync(ab => ab.AccountId == accountId, cancellationToken);

        if (hasBalances)
            return Result.Failure("Cannot delete account because it is referenced by one or more snapshot balances.");

        dbContext.Accounts.Remove(accountEntity);
        await dbContext.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }

    public async Task<Result> ReorderAccountsAsync(IReadOnlyList<int> orderedAccountIds, CancellationToken cancellationToken = default)
    {
        var normalizedIds = orderedAccountIds.Distinct().ToList();
        if (normalizedIds.Count != orderedAccountIds.Count)
            return Result.Failure("Account reorder list contains duplicate IDs.");

        var accountEntities = await dbContext.Accounts
            .Where(account => normalizedIds.Contains(account.Id) && account.Institution!.UserId == currentUserService.UserId)
            .ToListAsync(cancellationToken);

        if (accountEntities.Count != normalizedIds.Count)
            return Result.Failure("One or more accounts in the reorder list do not exist.");

        if (accountEntities.Select(account => account.InstitutionId).Distinct().Count() > 1)
            return Result.Failure("Accounts in a reorder list must all belong to the same institution.");

        var entitiesById = accountEntities.ToDictionary(account => account.Id);

        for (var index = 0; index < normalizedIds.Count; index++)
        {
            entitiesById[normalizedIds[index]].DisplayOrder = index + 1;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}