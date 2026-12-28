using PerFi.Domain.Entities;

namespace PerFi.Infrastructure.Entities;

public class AccountEntity
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public int DisplayOrder { get; set; }
    public int InstitutionId { get; set; }
    public InstitutionEntity Institution { get; set; } = null!;
    public AccountKind Kind { get; set; }
    public TaxTreatment? TaxTreatment { get; set; }
    public DateOnly? ClosedDate { get; set; }
    public decimal ExpectedAnnualGrowthPercentage { get; set; }
    public ICollection<AccountBalanceEntity> AccountBalances { get; set; } = [];
    public ICollection<TransactionEntity> Transactions { get; set; } = [];
    public ICollection<ContributionEntity> Contributions { get; set; } = [];
    public ICollection<AccountContributionPlanEntity> ContributionPlans { get; set; } = [];
}
