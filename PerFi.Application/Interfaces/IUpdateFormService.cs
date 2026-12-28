using PerFi.Domain.Entities.Insights;

namespace PerFi.Application.Interfaces;

public interface IUpdateFormService
{
    Task<UpdateForm> GetFormAsync(DateOnly? date, DraftSource source, CancellationToken cancellationToken = default);
}
