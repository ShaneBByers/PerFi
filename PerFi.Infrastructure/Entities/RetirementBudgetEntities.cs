namespace PerFi.Infrastructure.Entities;

public class RetirementCategoryBudgetEntity
{
    public int Id { get; set; }
    public int TransactionCategoryId { get; set; }
    public TransactionCategoryEntity TransactionCategory { get; set; } = null!;
    public decimal YearlyAmount { get; set; }
    public int? StartAge { get; set; }
    public int? EndAge { get; set; }
}

public class RetirementExtraExpenseEntity
{
    public int Id { get; set; }
    public required string UserId { get; set; }
    public required string Name { get; set; }
    public decimal YearlyAmount { get; set; }
    public int? StartAge { get; set; }
    public int? EndAge { get; set; }
}
