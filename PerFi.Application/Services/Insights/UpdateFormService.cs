using PerFi.Application.Interfaces;
using PerFi.Domain.Entities.Insights;

namespace PerFi.Application.Services.Insights;

internal class UpdateFormService(FinanceDataLoader loader) : IUpdateFormService
{
    public async Task<UpdateForm> GetFormAsync(DateOnly? date, DraftSource source, CancellationToken cancellationToken = default)
        => UpdateFormCalculator.Calculate(await loader.LoadAsync(cancellationToken), date, source);
}
