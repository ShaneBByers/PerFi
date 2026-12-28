using PerFi.Domain.Entities;

namespace PerFi.API.Requests;

public record UpdateAccountRequest(
    string AccountName,
    int InstitutionId,
    AccountKind Kind,
    TaxTreatment? TaxTreatment = null,
    DateOnly? ClosedDate = null,
    decimal? StockPercentage = null);