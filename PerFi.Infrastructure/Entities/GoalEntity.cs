using PerFi.Domain.Entities;

namespace PerFi.Infrastructure.Entities;

public class GoalEntity
{
    public int Id { get; set; }
    public required string UserId { get; set; }
    public required string Name { get; set; }
    public GoalMeasure Measure { get; set; }
    public decimal TargetAmount { get; set; }
    public DateOnly? TargetDate { get; set; }
    public int? AccountId { get; set; }
    public AccountEntity? Account { get; set; }
}
