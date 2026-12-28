using PerFi.Domain.Entities;

namespace PerFi.API.Requests;

public record CreateAccountRequest(
    string AccountName,
    int InstitutionId,
    AccountKind Kind,
    decimal ExpectedAnnualGrowthPercentage);