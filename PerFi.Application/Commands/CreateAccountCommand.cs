using PerFi.Domain.Entities;

namespace PerFi.Application.Commands;

public record CreateAccountCommand(
    string AccountName,
    int InstitutionId,
    AccountKind Kind,
    TaxTreatment? TaxTreatment = null,
    DateOnly? ClosedDate = null,
    decimal? StockPercentage = null);