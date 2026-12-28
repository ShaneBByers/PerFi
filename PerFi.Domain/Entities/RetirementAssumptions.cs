namespace PerFi.Domain.Entities;

// Returns are after inflation, in whole percents. Defaults apply until the user saves their own.
public sealed record RetirementAssumptions(
    decimal SocialSecurityAnnualAmount,
    int SocialSecurityStartAge,
    int PlanToAge,
    decimal WithdrawalRatePercentage,
    decimal StockReturnPercentage,
    decimal BondReturnPercentage)
{
    public static readonly RetirementAssumptions Default = new(0m, 62, 100, 4m, 5m, 2m);
}

// Share held in stocks from this age on; the rest is bonds.
public sealed record AllocationStep(int Age, decimal StockPercentage);
