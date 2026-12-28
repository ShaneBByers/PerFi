using PerFi.Domain.Entities;

namespace PerFi.Application.Commands;

public record CreateAccountCommand(
    string AccountName,
    int InstitutionId,
    AccountKind Kind,
    decimal ExpectedAnnualGrowthPercentage,
    TaxTreatment? TaxTreatment = null,
    DateOnly? ClosedDate = null);