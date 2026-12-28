using PerFi.Domain.Entities;

namespace PerFi.Infrastructure.Entities;

public class RetirementAssumptionsEntity
{
    public int Id { get; set; }
    public required string UserId { get; set; }
    public decimal SocialSecurityAnnualAmount { get; set; }
    public int SocialSecurityStartAge { get; set; }
    public int PlanToAge { get; set; }
    public decimal WithdrawalRatePercentage { get; set; }
    public decimal StockReturnPercentage { get; set; }
    public decimal BondReturnPercentage { get; set; }
    public FilingStatus FilingStatusId { get; set; }
    public decimal StateTaxPercentage { get; set; }
    public decimal BracketToFillPercentage { get; set; }
    public decimal AssumedBasisPercentage { get; set; }
    public decimal? FullMatchPercentage { get; set; }
    public decimal YearlyMedicalAmount { get; set; }
    public WithdrawalOrder WithdrawalOrderId { get; set; }
    public RothConversionMode RothConversionModeId { get; set; }
    public decimal? RothConversionAmount { get; set; }
    public decimal StockVolatilityPercentage { get; set; }
    public decimal BondVolatilityPercentage { get; set; }
}

public class AllocationStepEntity
{
    public int Id { get; set; }
    public required string UserId { get; set; }
    public int Age { get; set; }
    public decimal StockPercentage { get; set; }
}

public class RetirementScenarioEntity
{
    public int Id { get; set; }
    public required string UserId { get; set; }
    public required string Name { get; set; }
    public int? RetireAge { get; set; }
    public int? StopAge { get; set; }
    public decimal? MonthlyAmount { get; set; }
    public decimal? Spending { get; set; }
    public decimal? StockReturnPercentage { get; set; }
    public decimal? BondReturnPercentage { get; set; }
}
