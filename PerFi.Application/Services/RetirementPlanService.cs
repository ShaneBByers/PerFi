using PerFi.Application.Interfaces;
using PerFi.Application.Services.Retirement;
using PerFi.Domain.Entities;
using PerFi.Domain.Interfaces;
using PerFi.Domain.Results;

namespace PerFi.Application.Services;

internal class RetirementPlanService(IRetirementPlanRepository repository) : IRetirementPlanService
{
    public async Task<RetirementSettings> GetSettingsAsync(CancellationToken cancellationToken = default)
    {
        var assumptions = await repository.GetAssumptionsAsync(cancellationToken) ?? RetirementAssumptions.Default;
        var steps = await repository.GetAllocationAsync(cancellationToken);

        return new RetirementSettings(assumptions, steps, [.. Enumerable.Range(0, 14).Select(i =>
        {
            var age = 30 + i * 5;
            return new AllocationPoint(
                age,
                RetirementEngine.StockShare(steps, age) * 100,
                RetirementEngine.ReturnAt(steps, assumptions.StockReturnPercentage, assumptions.BondReturnPercentage, age));
        })]);
    }

    public async Task<Result> SaveAssumptionsAsync(RetirementAssumptions assumptions, CancellationToken cancellationToken = default)
    {
        if (assumptions.SocialSecurityAnnualAmount < 0)
            return Result.Failure("Social Security amount cannot be negative.");
        if (assumptions.SocialSecurityStartAge is < 62 or > 70)
            return Result.Failure("Social Security can start from 62 to 70.");
        if (assumptions.PlanToAge is < 60 or > 120)
            return Result.Failure("Plan to an age from 60 to 120.");
        if (assumptions.WithdrawalRatePercentage is <= 0 or > 20)
            return Result.Failure("Withdrawal rate must be above 0 and at most 20%.");
        if (assumptions.StockReturnPercentage is < -10 or > 30 || assumptions.BondReturnPercentage is < -10 or > 30)
            return Result.Failure("Returns must be from -10% to 30%.");

        await repository.SaveAssumptionsAsync(assumptions, cancellationToken);
        return Result.Success();
    }

    public async Task<Result> SaveAllocationAsync(IReadOnlyList<AllocationStep> steps, CancellationToken cancellationToken = default)
    {
        if (steps.Any(s => s.Age is < 18 or > 120))
            return Result.Failure("Ages must be from 18 to 120.");
        if (steps.Any(s => s.StockPercentage is < 0 or > 100))
            return Result.Failure("Stocks must be from 0% to 100%.");
        if (steps.Select(s => s.Age).Distinct().Count() != steps.Count)
            return Result.Failure("Each age can appear only once.");

        await repository.ReplaceAllocationAsync(steps, cancellationToken);
        return Result.Success();
    }
}
