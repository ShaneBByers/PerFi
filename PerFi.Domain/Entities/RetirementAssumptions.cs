namespace PerFi.Domain.Entities;

// The next three are stored in the database: never renumber.
public enum FilingStatus
{
    Single = 0,
    MarriedFilingJointly = 1
}

// Which accounts retirement spending comes from first.
public enum WithdrawalOrder
{
    FillBracket = 0,
    PreTaxFirst = 1,
    TaxableFirst = 2,
    Proportional = 3
}

public enum RothConversionMode
{
    None = 0,
    FillBracket = 1,
    FixedAmount = 2
}

// Returns are after inflation; rates and shares are whole percents. Defaults apply until the user saves their own.
public sealed record RetirementAssumptions(
    decimal SocialSecurityAnnualAmount,
    int SocialSecurityStartAge,
    int PlanToAge,
    decimal WithdrawalRatePercentage,
    decimal StockReturnPercentage,
    decimal BondReturnPercentage,
    FilingStatus FilingStatus = FilingStatus.Single,
    decimal StateTaxPercentage = 0m,
    decimal BracketToFillPercentage = 12m,
    decimal AssumedBasisPercentage = 60m,
    // Share of pay you put in to get the whole employer match.
    decimal? FullMatchPercentage = null,
    decimal YearlyMedicalAmount = 0m,
    WithdrawalOrder WithdrawalOrder = WithdrawalOrder.FillBracket,
    RothConversionMode RothConversionMode = RothConversionMode.None,
    decimal? RothConversionAmount = null,
    decimal StockVolatilityPercentage = 17m,
    decimal BondVolatilityPercentage = 6m)
{
    public static readonly RetirementAssumptions Default = new(0m, 62, 100, 4m, 5m, 2m);
}

// Share held in stocks from this age on; the rest is bonds.
public sealed record AllocationStep(int Age, decimal StockPercentage);
