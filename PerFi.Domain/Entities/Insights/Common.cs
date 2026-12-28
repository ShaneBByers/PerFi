namespace PerFi.Domain.Entities.Insights;

// The parts always add up to Net. The first five describe invested accounts only.
public sealed record ChangeBreakdown(
    decimal You,
    decimal Employer,
    decimal Other,
    decimal Market,
    decimal NewAccounts,
    decimal Assets,
    decimal Debt,
    decimal Checking,
    decimal Savings,
    decimal OtherAccounts,
    decimal Net);

public sealed record DatedValue(DateOnly Date, decimal Value);

public sealed record AccountAmount(int AccountId, string Name, decimal Balance, decimal Change);

public sealed record ContributionEntry(
    int Id,
    DateOnly Date,
    decimal Amount,
    ContributionContributorType Contributor,
    int AccountId,
    string AccountName,
    AccountKind Kind);
