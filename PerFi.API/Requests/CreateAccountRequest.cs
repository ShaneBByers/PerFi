using PerFi.Domain.Entities;

namespace PerFi.API.Requests;

public record CreateAccountRequest(
    string AccountName,
    int InstitutionId,
    AccountKind Kind,
    TaxTreatment? TaxTreatment = null,
    DateOnly? ClosedDate = null,
    decimal? StockPercentage = null);