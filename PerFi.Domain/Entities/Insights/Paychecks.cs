namespace PerFi.Domain.Entities.Insights;

public sealed record PaycheckYear(
    int Year,
    IReadOnlyList<int> Years,
    IReadOnlyList<PaycheckSummary> Paychecks,
    PaycheckBreakdown Total,
    decimal? TaxRate);

public sealed record PaycheckSummary(
    int Id,
    DateOnly PayDate,
    PaycheckType Type,
    PaycheckBreakdown Breakdown,
    IReadOnlyList<PaycheckDeduction> Deductions,
    IReadOnlyList<PaycheckContribution> Contributions,
    // One-off contributions dated near the pay date that can be moved onto this paycheck.
    IReadOnlyList<ContributionEntry> Linkable);

// PlanAmount is set only when the recorded amount differs from the plan.
public sealed record PaycheckContribution(
    int Id,
    int AccountId,
    string AccountName,
    AccountKind Kind,
    ContributionContributorType Contributor,
    decimal Amount,
    decimal? PlanAmount,
    bool IsRoth,
    DateOnly Date);

// Gross = PreTax + Taxes + Roth + Other + TakeHome. Invested and Saved come out of take-home.
public sealed record PaycheckBreakdown(
    decimal Gross,
    decimal PreTax,
    decimal Taxes,
    decimal Roth,
    decimal Other,
    decimal TakeHome,
    decimal Invested,
    decimal Saved,
    decimal Employer)
{
    public static readonly PaycheckBreakdown Zero = new(0, 0, 0, 0, 0, 0, 0, 0, 0);

    public static PaycheckBreakdown operator +(PaycheckBreakdown a, PaycheckBreakdown b) => new(
        a.Gross + b.Gross,
        a.PreTax + b.PreTax,
        a.Taxes + b.Taxes,
        a.Roth + b.Roth,
        a.Other + b.Other,
        a.TakeHome + b.TakeHome,
        a.Invested + b.Invested,
        a.Saved + b.Saved,
        a.Employer + b.Employer);
}
