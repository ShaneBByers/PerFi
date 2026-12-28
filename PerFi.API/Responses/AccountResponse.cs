using PerFi.Domain.Entities;

namespace PerFi.API.Responses;

public sealed record AccountResponse(
    int Id,
    string Name,
    int DisplayOrder,
    InstitutionIdentityResponse Institution,
    AccountKind Kind,
    TaxTreatment? TaxTreatment,
    DateOnly? ClosedDate,
    decimal ExpectedAnnualGrowthPercentage);
