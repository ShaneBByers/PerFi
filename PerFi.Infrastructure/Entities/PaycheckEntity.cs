using PerFi.Domain.Entities;

namespace PerFi.Infrastructure.Entities;

public class PaycheckEntity
{
    public int Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public ApplicationUser User { get; set; } = null!;
    public DateOnly PayDate { get; set; }
    public PaycheckType PaycheckTypeId { get; set; }
    public decimal GrossAmount { get; set; }
    public List<PaycheckDeductionEntity> Deductions { get; set; } = [];
    public List<ContributionEntity> Contributions { get; set; } = [];
}

public class PaycheckDeductionEntity
{
    public int Id { get; set; }
    public int PaycheckId { get; set; }
    public PaycheckEntity Paycheck { get; set; } = null!;
    public DeductionType DeductionTypeId { get; set; }
    public decimal Amount { get; set; }
}
