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
}

public class AllocationStepEntity
{
    public int Id { get; set; }
    public required string UserId { get; set; }
    public int Age { get; set; }
    public decimal StockPercentage { get; set; }
}
