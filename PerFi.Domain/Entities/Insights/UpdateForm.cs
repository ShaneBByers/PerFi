namespace PerFi.Domain.Entities.Insights;

// Where a new update's contributions are filled in from.
public enum DraftSource
{
    LastEntry,
    Plan
}

public sealed record UpdateForm(
    DateOnly Date,
    DateOnly? PreviousDate,
    int? ExistingEntryId,
    IReadOnlyList<UpdateInstitution> Institutions,
    IReadOnlyList<DraftContribution> Draft,
    IReadOnlyList<ContributionEntry> Recorded,
    IReadOnlyList<DraftPaycheck> Paychecks,
    IReadOnlyList<RecordedPaycheck> RecordedPaychecks);

// A paycheck to enter for a payday, copied from the last regular one.
public sealed record DraftPaycheck(DateOnly PayDate, decimal? GrossAmount, IReadOnlyList<PaycheckDeduction> Deductions);

public sealed record RecordedPaycheck(int Id, DateOnly PayDate, PaycheckType Type, decimal GrossAmount);

public sealed record UpdateInstitution(string Name, IReadOnlyList<UpdateAccount> Accounts);

public sealed record UpdateAccount(int AccountId, string Name, AccountKind Kind, bool IsDebt, bool IsInvested, decimal? Previous, decimal? Saved);

public sealed record DraftContribution(
    int AccountId,
    string AccountName,
    AccountKind Kind,
    ContributionContributorType Contributor,
    DateOnly Date,
    decimal Amount,
    decimal? PlanAmount,
    bool FromPaycheck);
