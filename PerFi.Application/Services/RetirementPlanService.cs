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

    public Task<IReadOnlyList<RetirementScenario>> GetScenariosAsync(CancellationToken cancellationToken = default)
        => repository.GetScenariosAsync(cancellationToken);

    public async Task<Result<int>> SaveScenarioAsync(RetirementScenario scenario, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(scenario.Name) || scenario.Name.Trim().Length > 200)
            return Result<int>.Failure("Name is required, up to 200 characters.");
        if (scenario.RetireAge is < 30 or > 90 || scenario.StopAge is < 0 or > 90)
            return Result<int>.Failure("Retire from 30 to 90 and stop investing by 90.");
        if (scenario.MonthlyAmount is < 0 || scenario.Spending is < 0)
            return Result<int>.Failure("Amounts cannot be negative.");
        if (scenario.StockReturn is < -10 or > 30 || scenario.BondReturn is < -10 or > 30)
            return Result<int>.Failure("Returns must be from -10% to 30%.");

        return await repository.SaveScenarioAsync(scenario with { Name = scenario.Name.Trim() }, cancellationToken);
    }

    public Task<Result> DeleteScenarioAsync(int id, CancellationToken cancellationToken = default)
        => repository.DeleteScenarioAsync(id, cancellationToken);

    public async Task<Result> SaveAssumptionsAsync(RetirementAssumptions assumptions, CancellationToken cancellationToken = default)
    {
        if (Check(assumptions) is { } error)
            return Result.Failure(error);

        await repository.SaveAssumptionsAsync(assumptions, cancellationToken);
        return Result.Success();
    }

    // Why the assumptions can't be used, or null when they can.
    internal static string? Check(RetirementAssumptions assumptions)
    {
        if (assumptions.SocialSecurityAnnualAmount < 0)
            return "Social Security amount cannot be negative.";
        if (assumptions.SocialSecurityStartAge is < 62 or > 70)
            return "Social Security can start from 62 to 70.";
        if (assumptions.PlanToAge is < 60 or > 120)
            return "Plan to an age from 60 to 120.";
        if (assumptions.WithdrawalRatePercentage is <= 0 or > 20)
            return "Withdrawal rate must be above 0 and at most 20%.";
        if (assumptions.StockReturnPercentage is < -10 or > 30 || assumptions.BondReturnPercentage is < -10 or > 30)
            return "Returns must be from -10% to 30%.";
        if (!Enum.IsDefined(assumptions.FilingStatus) || !Enum.IsDefined(assumptions.WithdrawalOrder)
            || !Enum.IsDefined(assumptions.RothConversionMode))
            return "Filing status, order or conversion is not valid.";
        if (assumptions.StateTaxPercentage is < 0 or > 20)
            return "State tax must be from 0% to 20%.";
        if (!FederalTax.BracketRates.Contains(assumptions.BracketToFillPercentage))
            return $"Bracket must be one of {string.Join(", ", FederalTax.BracketRates)}%.";
        if (assumptions.AssumedBasisPercentage is < 0 or > 100)
            return "Basis share must be from 0% to 100%.";
        if (assumptions.FullMatchPercentage is < 0 or > 100)
            return "Full match must be from 0% to 100%.";
        if (assumptions.YearlyMedicalAmount < 0)
            return "Medical amount cannot be negative.";
        if (assumptions.RothConversionAmount < 0
            || (assumptions.RothConversionMode == RothConversionMode.FixedAmount && assumptions.RothConversionAmount is null))
            return "Enter a conversion amount of 0 or more.";
        if (assumptions.StockVolatilityPercentage is < 0 or > 60 || assumptions.BondVolatilityPercentage is < 0 or > 60)
            return "Volatility must be from 0% to 60%.";

        return null;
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
