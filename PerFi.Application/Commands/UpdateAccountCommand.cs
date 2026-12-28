using PerFi.Domain.Entities;

namespace PerFi.Application.Commands;

public record UpdateAccountCommand(
    int AccountId,
    string AccountName,
    int InstitutionId,
    AccountKind Kind,
    TaxTreatment? TaxTreatment = null,
    DateOnly? ClosedDate = null,
    decimal? StockPercentage = null);