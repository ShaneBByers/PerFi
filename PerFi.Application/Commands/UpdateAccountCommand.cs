using PerFi.Domain.Entities;

namespace PerFi.Application.Commands;

public record UpdateAccountCommand(
    int AccountId,
    string AccountName,
    int InstitutionId,
    AccountKind Kind,
    decimal ExpectedAnnualGrowthPercentage);