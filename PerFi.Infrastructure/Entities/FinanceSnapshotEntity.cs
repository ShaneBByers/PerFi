namespace PerFi.Infrastructure.Entities;

public class FinanceSnapshotEntity
{
    public int Id { get; set; }
    public required DateOnly Date { get; set; }
    public required string UserId { get; set; }
    // Identifies the Update save that last wrote this entry, so sending it again does nothing.
    public Guid? LastSaveId { get; set; }
    public ICollection<AccountBalanceEntity> AccountBalances { get; set; } = [];
}
