using PerFi.Domain.Entities;

namespace PerFi.API.Requests;

public record UpdateAccountRequest(
    string AccountName,
    int InstitutionId,
    AccountKind Kind,
    decimal ExpectedAnnualGrowthPercentage,
    TaxTreatment? TaxTreatment = null,
    DateOnly? ClosedDate = null);