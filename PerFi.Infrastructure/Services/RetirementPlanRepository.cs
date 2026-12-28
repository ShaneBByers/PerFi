using Microsoft.EntityFrameworkCore;
using PerFi.Domain.Entities;
using PerFi.Domain.Interfaces;
using PerFi.Domain.Results;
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
                entity.WithdrawalRatePercentage, entity.StockReturnPercentage, entity.BondReturnPercentage,
                entity.FilingStatusId, entity.StateTaxPercentage, entity.BracketToFillPercentage, entity.AssumedBasisPercentage,
                entity.FullMatchPercentage, entity.YearlyMedicalAmount, entity.WithdrawalOrderId, entity.RothConversionModeId,
                entity.RothConversionAmount, entity.StockVolatilityPercentage, entity.BondVolatilityPercentage);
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
        entity.FilingStatusId = assumptions.FilingStatus;
        entity.StateTaxPercentage = assumptions.StateTaxPercentage;
        entity.BracketToFillPercentage = assumptions.BracketToFillPercentage;
        entity.AssumedBasisPercentage = assumptions.AssumedBasisPercentage;
        entity.FullMatchPercentage = assumptions.FullMatchPercentage;
        entity.YearlyMedicalAmount = assumptions.YearlyMedicalAmount;
        entity.WithdrawalOrderId = assumptions.WithdrawalOrder;
        entity.RothConversionModeId = assumptions.RothConversionMode;
        entity.RothConversionAmount = assumptions.RothConversionAmount;
        entity.StockVolatilityPercentage = assumptions.StockVolatilityPercentage;
        entity.BondVolatilityPercentage = assumptions.BondVolatilityPercentage;        await dbContext.SaveChangesAsync(cancellationToken);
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

    public async Task<IReadOnlyList<RetirementScenario>> GetScenariosAsync(CancellationToken cancellationToken = default)
        => await dbContext.RetirementScenarios
            .AsNoTracking()
            .Where(s => s.UserId == currentUserService.UserId)
            .OrderBy(s => s.Name)
            .Select(s => new RetirementScenario(
                s.Id, s.Name, s.RetireAge, s.StopAge, s.MonthlyAmount, s.Spending,
                s.StockReturnPercentage, s.BondReturnPercentage))
            .ToListAsync(cancellationToken);

    public async Task<Result<int>> SaveScenarioAsync(RetirementScenario scenario, CancellationToken cancellationToken = default)
    {
        var userId = currentUserService.UserId;
        var entity = scenario.Id == 0
            ? new RetirementScenarioEntity { UserId = userId, Name = scenario.Name }
            : await dbContext.RetirementScenarios.SingleOrDefaultAsync(s => s.Id == scenario.Id && s.UserId == userId, cancellationToken);

        if (entity is null)
            return Result<int>.Failure($"Scenario with ID '{scenario.Id}' not found.");

        if (await dbContext.RetirementScenarios.AnyAsync(
            s => s.UserId == userId && s.Name == scenario.Name && s.Id != scenario.Id, cancellationToken))
            return Result<int>.Failure($"A scenario named '{scenario.Name}' already exists.");

        entity.Name = scenario.Name;
        entity.RetireAge = scenario.RetireAge;
        entity.StopAge = scenario.StopAge;
        entity.MonthlyAmount = scenario.MonthlyAmount;
        entity.Spending = scenario.Spending;
        entity.StockReturnPercentage = scenario.StockReturn;
        entity.BondReturnPercentage = scenario.BondReturn;
        if (scenario.Id == 0)
            dbContext.RetirementScenarios.Add(entity);

        await dbContext.SaveChangesAsync(cancellationToken);
        return Result<int>.Success(entity.Id);
    }

    public async Task<Result> DeleteScenarioAsync(int id, CancellationToken cancellationToken = default)
    {
        var entity = await dbContext.RetirementScenarios
            .SingleOrDefaultAsync(s => s.Id == id && s.UserId == currentUserService.UserId, cancellationToken);
        if (entity is null)
            return Result.Failure($"Scenario with ID '{id}' not found.");

        dbContext.RetirementScenarios.Remove(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
