using PerFi.Domain.Entities;

namespace PerFi.API.Responses;

internal static class AccountResponses
{
    public static AccountResponse From(Account account, string institutionName)
        => new(
            account.Id,
            account.Name,
            account.DisplayOrder,
            new InstitutionIdentityResponse(account.InstitutionId, institutionName),
            account.Kind,
            account.TaxTreatment,
            account.ClosedDate,
            account.ExpectedAnnualGrowthPercentage);
}
