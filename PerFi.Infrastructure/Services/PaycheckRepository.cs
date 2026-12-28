using Microsoft.EntityFrameworkCore;
using PerFi.Domain.Entities;
using PerFi.Domain.Interfaces;
using PerFi.Domain.Results;
using PerFi.Infrastructure.Entities;

namespace PerFi.Infrastructure.Services;

internal class PaycheckRepository(PerFiDbContext dbContext, ICurrentUserService currentUserService) : IPaycheckRepository
{
    public async Task<IReadOnlyList<Paycheck>> GetPaychecksAsync(CancellationToken cancellationToken = default)
    {
        var entities = await dbContext.Paychecks
            .AsNoTracking()
            .Include(paycheck => paycheck.Deductions)
            .Where(paycheck => paycheck.UserId == currentUserService.UserId)
            .OrderBy(paycheck => paycheck.PayDate)
            .ThenBy(paycheck => paycheck.PaycheckTypeId)
            .ToListAsync(cancellationToken);

        return [.. entities.Select(entity => new Paycheck(
            entity.Id,
            entity.PayDate,
            entity.PaycheckTypeId,
            entity.GrossAmount,
            [.. entity.Deductions.OrderBy(d => d.DeductionTypeId).Select(d => new PaycheckDeduction(d.DeductionTypeId, d.Amount))]))];
    }

    public async Task<Result<int>> AddPaycheckAsync(
        Paycheck paycheck,
        IReadOnlyList<Contribution> contributions,
        CancellationToken cancellationToken = default)
    {
        if (await ExistsAsync(paycheck, cancellationToken))
            return Result<int>.Failure(Duplicate(paycheck));

        var entity = new PaycheckEntity { UserId = currentUserService.UserId };
        Apply(entity, paycheck);

        if (await LinkAsync(entity, contributions, cancellationToken) is { } error)
            return Result<int>.Failure(error);

        dbContext.Paychecks.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);

        return Result<int>.Success(entity.Id);
    }

    public async Task<Result> UpdatePaycheckAsync(
        Paycheck paycheck,
        IReadOnlyList<Contribution>? contributions,
        IReadOnlyList<int>? unlinkedIds = null,
        CancellationToken cancellationToken = default)
    {
        var entity = await dbContext.Paychecks
            .Include(p => p.Deductions)
            .Include(p => p.Contributions)
            .FirstOrDefaultAsync(p => p.Id == paycheck.Id && p.UserId == currentUserService.UserId, cancellationToken);

        if (entity is null)
            return Result.Failure($"Paycheck with ID '{paycheck.Id}' not found.");

        if (await ExistsAsync(paycheck, cancellationToken))
            return Result.Failure(Duplicate(paycheck));

        // Contributions dated on the old pay date move with it; ones kept on another day stay there.
        if (contributions is null)
        {
            foreach (var contribution in entity.Contributions.Where(c => c.Date == entity.PayDate))
                contribution.Date = paycheck.PayDate;
        }
        else if (await SyncAsync(entity, contributions, unlinkedIds ?? [], cancellationToken) is { } error)
        {
            return Result.Failure(error);
        }

        // Deductions are matched by type so the unique index is never broken mid-save.
        entity.Deductions.RemoveAll(existing => paycheck.Deductions.All(d => d.Type != existing.DeductionTypeId));
        entity.PayDate = paycheck.PayDate;
        entity.PaycheckTypeId = paycheck.Type;
        entity.GrossAmount = paycheck.GrossAmount;

        foreach (var deduction in paycheck.Deductions)
        {
            var existing = entity.Deductions.FirstOrDefault(d => d.DeductionTypeId == deduction.Type);
            if (existing is null)
                entity.Deductions.Add(new PaycheckDeductionEntity { DeductionTypeId = deduction.Type, Amount = deduction.Amount });
            else
                existing.Amount = deduction.Amount;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<Result> DeletePaycheckAsync(int id, CancellationToken cancellationToken = default)
    {
        var entity = await dbContext.Paychecks
            .Include(p => p.Contributions)
            .FirstOrDefaultAsync(p => p.Id == id && p.UserId == currentUserService.UserId, cancellationToken);

        if (entity is null)
            return Result.Failure($"Paycheck with ID '{id}' not found.");

        dbContext.Paychecks.Remove(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    private Task<bool> ExistsAsync(Paycheck paycheck, CancellationToken cancellationToken)
        => dbContext.Paychecks.AnyAsync(p => p.UserId == currentUserService.UserId && p.Id != paycheck.Id
            && p.PayDate == paycheck.PayDate && p.PaycheckTypeId == paycheck.Type, cancellationToken);

    private static string Duplicate(Paycheck paycheck)
        => $"A {paycheck.Type.ToString().ToLowerInvariant()} paycheck for {paycheck.PayDate:yyyy-MM-dd} already exists.";

    private static void Apply(PaycheckEntity entity, Paycheck paycheck)
    {
        entity.PayDate = paycheck.PayDate;
        entity.PaycheckTypeId = paycheck.Type;
        entity.GrossAmount = paycheck.GrossAmount;
        entity.Deductions = [.. paycheck.Deductions.Select(d => new PaycheckDeductionEntity { DeductionTypeId = d.Type, Amount = d.Amount })];
    }

    // Adds the contributions to the paycheck, or returns why one of them can't be.
    private async Task<string?> LinkAsync(PaycheckEntity entity, IReadOnlyList<Contribution> contributions, CancellationToken cancellationToken)
    {
        if (await AccountErrorAsync(contributions, cancellationToken) is { } error)
            return error;

        entity.Contributions.AddRange(contributions.Select(c => new ContributionEntity
        {
            Date = c.Date,
            Amount = c.Amount,
            Contributor = c.Contributor,
            AccountId = c.AccountId
        }));

        return null;
    }

    // Makes the linked contributions match the list, matched by ID.
    private async Task<string?> SyncAsync(
        PaycheckEntity entity,
        IReadOnlyList<Contribution> contributions,
        IReadOnlyList<int> unlinkedIds,
        CancellationToken cancellationToken)
    {
        if (await AccountErrorAsync(contributions, cancellationToken) is { } error)
            return error;

        var ids = contributions.Where(c => c.Id > 0).Select(c => c.Id).ToList();
        if (ids.Distinct().Count() != ids.Count)
            return "Each contribution can appear only once.";

        // Only your own contributions that are free or already on this paycheck can be named.
        var named = await dbContext.Contributions
            .Where(c => ids.Contains(c.Id) && c.Account.Institution.UserId == currentUserService.UserId
                && (c.PaycheckId == null || c.PaycheckId == entity.Id))
            .ToListAsync(cancellationToken);
        if (named.Count != ids.Count)
            return "A contribution was not found or is part of another paycheck.";

        foreach (var existing in entity.Contributions.Where(c => !ids.Contains(c.Id)).ToList())
        {
            entity.Contributions.Remove(existing);
            if (unlinkedIds.Contains(existing.Id))
                existing.PaycheckId = null;
            else
                dbContext.Contributions.Remove(existing);
        }

        foreach (var contribution in contributions)
        {
            var target = contribution.Id > 0 ? named.First(c => c.Id == contribution.Id) : new ContributionEntity();
            target.Date = contribution.Date;
            target.Amount = contribution.Amount;
            target.Contributor = contribution.Contributor;
            target.AccountId = contribution.AccountId;
            if (!entity.Contributions.Contains(target))
                entity.Contributions.Add(target);
        }

        return null;
    }

    private async Task<string?> AccountErrorAsync(IReadOnlyList<Contribution> contributions, CancellationToken cancellationToken)
    {
        var accountIds = contributions.Select(c => c.AccountId).Distinct().ToList();
        var owned = await dbContext.Accounts
            .Where(a => accountIds.Contains(a.Id) && a.Institution.UserId == currentUserService.UserId)
            .Select(a => a.Id)
            .ToListAsync(cancellationToken);

        return accountIds.Except(owned).FirstOrDefault() is var missing and > 0
            ? $"Account with ID '{missing}' not found."
            : null;
    }
}
