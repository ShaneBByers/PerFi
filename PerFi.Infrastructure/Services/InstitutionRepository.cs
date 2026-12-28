using Microsoft.EntityFrameworkCore;
using PerFi.Domain.Entities;
using PerFi.Domain.Interfaces;
using PerFi.Domain.Results;
using PerFi.Infrastructure.Entities;

namespace PerFi.Infrastructure.Services;

internal class InstitutionRepository(
    PerFiDbContext dbContext,
    ICurrentUserService currentUserService)
    : IInstitutionRepository
{
    public async Task<IReadOnlyList<Institution>> GetAllInstitutionsAsync(CancellationToken cancellationToken = default)
    {
        var entities = await dbContext.Institutions
            .AsNoTracking()
            .Where(i => i.UserId == currentUserService.UserId)
            .Include(i => i.Accounts)
            .OrderBy(i => i.DisplayOrder)
            .ThenBy(i => i.Name)
            .ThenBy(i => i.Id)
            .ToListAsync(cancellationToken);

        return [.. entities.Select(ToDomain)];
    }

    public async Task<Institution?> GetInstitutionByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var entity = await dbContext.Institutions
            .AsNoTracking()
            .Include(i => i.Accounts)
            .FirstOrDefaultAsync(i => i.Id == id && i.UserId == currentUserService.UserId, cancellationToken);

        return entity is null ? null : ToDomain(entity);
    }

    public async Task<Result<int>> AddInstitutionAsync(Institution institution, CancellationToken cancellationToken = default)
    {
        if (await dbContext.Institutions.AnyAsync(i => i.Name == institution.Name && i.UserId == currentUserService.UserId, cancellationToken))
            return Result<int>.Failure($"An institution with name '{institution.Name}' already exists.");

        var nextDisplayOrder = await dbContext.Institutions
            .Where(i => i.UserId == currentUserService.UserId)
            .Select(institutionEntity => (int?)institutionEntity.DisplayOrder)
            .MaxAsync(cancellationToken) ?? 0;

        var newInstitution = new InstitutionEntity
        {
            Name = institution.Name,
            DisplayOrder = nextDisplayOrder + 1,
            UserId = currentUserService.UserId,
            Accounts = [.. institution.Accounts.Select(a => new AccountEntity
            {
                Name = a.Name,
                DisplayOrder = a.DisplayOrder,
                Kind = a.Kind,
                TaxTreatment = a.TaxTreatment,
                ClosedDate = a.ClosedDate,
                StockPercentage = a.StockPercentage
            })]
        };

        dbContext.Institutions.Add(newInstitution);

        await dbContext.SaveChangesAsync(cancellationToken);

        return Result<int>.Success(newInstitution.Id);
    }

    public async Task<Result> UpdateInstitutionAsync(Institution institution, CancellationToken cancellationToken = default)
    {
        var institutionEntity = await dbContext.Institutions
            .FirstOrDefaultAsync(i => i.Id == institution.Id && i.UserId == currentUserService.UserId, cancellationToken);

        if (institutionEntity is null)
            return Result.Failure($"Institution with ID '{institution.Id}' not found.");

        var hasDuplicateName = await dbContext.Institutions
            .AnyAsync(i => i.Id != institution.Id && i.Name == institution.Name && i.UserId == currentUserService.UserId, cancellationToken);

        if (hasDuplicateName)
            return Result.Failure($"An institution with name '{institution.Name}' already exists.");

        institutionEntity.Name = institution.Name;
        await dbContext.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }

    public async Task<Result> DeleteInstitutionAsync(int institutionId, CancellationToken cancellationToken = default)
    {
        var institutionEntity = await dbContext.Institutions
            .FirstOrDefaultAsync(i => i.Id == institutionId && i.UserId == currentUserService.UserId, cancellationToken);

        if (institutionEntity is null)
            return Result.Failure($"Institution with ID '{institutionId}' not found.");

        var hasAccounts = await dbContext.Accounts
            .AnyAsync(a => a.InstitutionId == institutionId, cancellationToken);

        if (hasAccounts)
            return Result.Failure("Cannot delete institution because one or more accounts reference it.");

        dbContext.Institutions.Remove(institutionEntity);
        await dbContext.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }

    public async Task<Result> ReorderInstitutionsAsync(IReadOnlyList<int> orderedInstitutionIds, CancellationToken cancellationToken = default)
    {
        var normalizedIds = orderedInstitutionIds.Distinct().ToList();
        if (normalizedIds.Count != orderedInstitutionIds.Count)
            return Result.Failure("Institution reorder list contains duplicate IDs.");

        var institutionEntities = await dbContext.Institutions
            .Where(institution => normalizedIds.Contains(institution.Id) && institution.UserId == currentUserService.UserId)
            .ToListAsync(cancellationToken);

        if (institutionEntities.Count != normalizedIds.Count)
            return Result.Failure("One or more institutions in the reorder list do not exist.");

        var entitiesById = institutionEntities.ToDictionary(institution => institution.Id);

        for (var index = 0; index < normalizedIds.Count; index++)
        {
            entitiesById[normalizedIds[index]].DisplayOrder = index + 1;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    private static Institution ToDomain(InstitutionEntity entity)
        => new(entity.Id, entity.Name,
        [
            .. entity.Accounts
                .OrderBy(a => a.DisplayOrder)
                .ThenBy(a => a.Name)
                .ThenBy(a => a.Id)
                .Select(a => a.ToDomain())
        ])
        {
            DisplayOrder = entity.DisplayOrder
        };
}
