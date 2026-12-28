using PerFi.Domain.Entities;
using PerFi.Infrastructure.Entities;

namespace PerFi.Infrastructure.Services;

internal static class AccountMapping
{
    public static Account ToDomain(this AccountEntity entity)
        => new(entity.Id, entity.Name, entity.Kind, entity.InstitutionId)
        {
            DisplayOrder = entity.DisplayOrder,
            TaxTreatment = entity.TaxTreatment,
            ClosedDate = entity.ClosedDate,
            ExpectedAnnualGrowthPercentage = entity.ExpectedAnnualGrowthPercentage
        };
}
