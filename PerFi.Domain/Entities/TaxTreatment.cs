namespace PerFi.Domain.Entities;

// How money in an account is taxed. Unset means not applicable or not chosen yet.
// Stored in the database: never renumber.
public enum TaxTreatment
{
    PreTax = 1,
    Roth = 2,
    HSA = 3,
    Taxable = 4
}
