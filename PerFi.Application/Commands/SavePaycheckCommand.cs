using PerFi.Domain.Entities;

namespace PerFi.Application.Commands;

// Null contributions leave a saved paycheck's contributions as they are.
public sealed record SavePaycheckCommand(
    DateOnly PayDate,
    PaycheckType Type,
    decimal GrossAmount,
    IReadOnlyList<PaycheckDeduction> Deductions,
    IReadOnlyList<PaycheckContributionCommand>? Contributions = null);

// A null date means the pay date.
public sealed record PaycheckContributionCommand(
    int AccountId,
    ContributionContributorType Contributor,
    decimal Amount,
    DateOnly? Date = null);
