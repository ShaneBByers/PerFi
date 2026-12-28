using Microsoft.EntityFrameworkCore;
using PerFi.Domain.Entities;
using PerFi.Domain.Interfaces;
using PerFi.Infrastructure.Entities;

namespace PerFi.Infrastructure.Services;

internal class RetirementPlanRepository(PerFiDbContext dbContext, ICurrentUserService currentUserService)
    : IRetirementPlanRepository
{
    public async Task<RetirementAssumptions?> GetAssumptionsAsync(CancellationToken cancellationToken = default)
    {
        var entity = await dbContext.RetirementAssumptions
            .AsNoTracking()
            .SingleOrDefaultAsync(a => a.UserId == currentUserService.UserId, cancellationToken);

        return entity is null
            ? null
            : new RetirementAssumptions(entity.SocialSecurityAnnualAmount, entity.SocialSecurityStartAge, entity.PlanToAge,
                entity.WithdrawalRatePercentage, entity.StockReturnPercentage, entity.BondReturnPercentage);
    }

    public async Task SaveAssumptionsAsync(RetirementAssumptions assumptions, CancellationToken cancellationToken = default)
    {
        var entity = await dbContext.RetirementAssumptions
            .SingleOrDefaultAsync(a => a.UserId == currentUserService.UserId, cancellationToken);

        if (entity is null)
        {
            entity = new RetirementAssumptionsEntity { UserId = currentUserService.UserId };
            dbContext.RetirementAssumptions.Add(entity);
        }

        entity.SocialSecurityAnnualAmount = assumptions.SocialSecurityAnnualAmount;
        entity.SocialSecurityStartAge = assumptions.SocialSecurityStartAge;
        entity.PlanToAge = assumptions.PlanToAge;
        entity.WithdrawalRatePercentage = assumptions.WithdrawalRatePercentage;
        entity.StockReturnPercentage = assumptions.StockReturnPercentage;
        entity.BondReturnPercentage = assumptions.BondReturnPercentage;

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<AllocationStep>> GetAllocationAsync(CancellationToken cancellationToken = default)
        => await dbContext.AllocationSteps
            .AsNoTracking()
            .Where(s => s.UserId == currentUserService.UserId)
            .OrderBy(s => s.Age)
            .Select(s => new AllocationStep(s.Age, s.StockPercentage))
            .ToListAsync(cancellationToken);

    public async Task ReplaceAllocationAsync(IReadOnlyList<AllocationStep> steps, CancellationToken cancellationToken = default)
    {
        var existing = await dbContext.AllocationSteps
            .Where(s => s.UserId == currentUserService.UserId)
            .ToListAsync(cancellationToken);

        // Rows are matched by age so the unique index is never broken part way through a save.
        dbContext.AllocationSteps.RemoveRange(existing.Where(e => steps.All(s => s.Age != e.Age)));

        foreach (var step in steps)
        {
            var row = existing.FirstOrDefault(e => e.Age == step.Age);
            if (row is null)
                dbContext.AllocationSteps.Add(new AllocationStepEntity { UserId = currentUserService.UserId, Age = step.Age, StockPercentage = step.StockPercentage });
            else
                row.StockPercentage = step.StockPercentage;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
