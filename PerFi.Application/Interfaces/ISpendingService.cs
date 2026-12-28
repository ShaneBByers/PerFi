using PerFi.Domain.Entities.Insights;

namespace PerFi.Application.Interfaces;

public interface ISpendingService
{
    Task<SpendingSummary> GetSummaryAsync(DateOnly? month, CancellationToken cancellationToken = default);
}
