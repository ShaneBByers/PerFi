using PerFi.Domain.Entities;

namespace PerFi.Application.Commands;

// Null contributions leave a saved paycheck's contributions as they are. Otherwise they are the
// full list: ones with an ID are updated (or moved onto the paycheck), and linked ones left out are
// deleted unless their ID is in UnlinkedContributionIds.
public sealed record SavePaycheckCommand(
    DateOnly PayDate,
    PaycheckType Type,
    decimal GrossAmount,
    IReadOnlyList<PaycheckDeduction> Deductions,
    IReadOnlyList<PaycheckContributionCommand>? Contributions = null,
    IReadOnlyList<int>? UnlinkedContributionIds = null);

// A null date means the pay date.
public sealed record PaycheckContributionCommand(
    int AccountId,
    ContributionContributorType Contributor,
    decimal Amount,
    DateOnly? Date = null,
    int? Id = null);
