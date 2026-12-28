using PerFi.Domain.Entities;
using PerFi.Domain.Entities.Insights;

namespace PerFi.Application.Services.Insights;

// Where a paycheck's money went, from its deductions and linked contributions.
internal static class PaycheckCalculator
{
    // Your own 401k and HSA contributions come out of gross pay; everything else comes out of take-home.
    public static bool IsPayroll(AccountKind kind, ContributionContributorType contributor)
        => contributor == ContributionContributorType.Self && kind is AccountKind.Plan401k or AccountKind.HSA;

    public static PaycheckYear Year(FinanceData data, int? requestedYear)
    {
        var ledger = new Ledger(data);
        var accounts = ledger.Accounts.ToDictionary(a => a.Id);
        var order = ledger.Accounts.Select((account, index) => (account.Id, index)).ToDictionary(x => x.Id, x => x.index);
        var year = requestedYear ?? (data.Paychecks.Count > 0 ? data.Paychecks.Max(p => p.PayDate).Year : data.Today.Year);
        var years = data.Paychecks.Select(p => p.PayDate.Year).Append(data.Today.Year).Append(year).Distinct().OrderDescending().ToList();

        var paychecks = data.Paychecks
            .Where(p => p.PayDate.Year == year)
            .OrderByDescending(p => p.PayDate)
            .ThenBy(p => p.Type)
            .Select(p =>
            {
                var contributions = data.Contributions
                    .Where(c => c.PaycheckId == p.Id && accounts.ContainsKey(c.AccountId))
                    .OrderBy(c => order[c.AccountId])
                    .ThenBy(c => c.Contributor)
                    .ToList();

                return new PaycheckSummary(
                    p.Id,
                    p.PayDate,
                    p.Type,
                    Breakdown(p, contributions, accounts),
                    p.Deductions,
                    [.. contributions.Select(c => new PaycheckContribution(
                        c.Id, c.AccountId, accounts[c.AccountId].Name, accounts[c.AccountId].Kind, c.Contributor, c.Amount,
                        PlanDifference(data, p, c),
                        accounts[c.AccountId].TaxTreatment == TaxTreatment.Roth, c.Date))],
                    Linkable(data, p, accounts));
            })
            .ToList();

        var total = paychecks.Aggregate(PaycheckBreakdown.Zero, (sum, p) => sum + p.Breakdown);

        return new PaycheckYear(year, years, paychecks, total, total.Gross > 0 ? total.Taxes / total.Gross * 100 : null);
    }

    // Days either side of the pay date in which a one-off contribution is offered.
    private const int LinkDays = 15;

    private static List<ContributionEntry> Linkable(
        FinanceData data, Paycheck paycheck, IReadOnlyDictionary<int, LedgerAccount> accounts)
        => [.. data.Contributions
            .Where(c => c.PaycheckId is null && accounts.ContainsKey(c.AccountId)
                && Math.Abs(c.Date.DayNumber - paycheck.PayDate.DayNumber) <= LinkDays)
            .OrderBy(c => c.Date)
            .ThenBy(c => c.Id)
            .Select(c => new ContributionEntry(c.Id, c.Date, c.Amount, c.Contributor, c.AccountId,
                accounts[c.AccountId].Name, accounts[c.AccountId].Kind))];

    private static PaycheckBreakdown Breakdown(
        Paycheck paycheck,
        IReadOnlyList<Contribution> contributions,
        IReadOnlyDictionary<int, LedgerAccount> accounts)
    {
        decimal Sum(Func<Contribution, LedgerAccount, bool> include)
            => contributions.Where(c => include(c, accounts[c.AccountId])).Sum(c => c.Amount);

        var roth = Sum((c, a) => IsPayroll(a.Kind, c.Contributor) && a.TaxTreatment == TaxTreatment.Roth);
        var preTax = Sum((c, a) => IsPayroll(a.Kind, c.Contributor) && a.TaxTreatment != TaxTreatment.Roth);
        var taxes = paycheck.Deductions.Where(d => d.Type != DeductionType.Other).Sum(d => d.Amount);
        var other = paycheck.Deductions.Where(d => d.Type == DeductionType.Other).Sum(d => d.Amount);

        bool FromTakeHome(Contribution c, LedgerAccount a)
            => c.Contributor == ContributionContributorType.Self && !IsPayroll(a.Kind, c.Contributor);

        return new PaycheckBreakdown(
            paycheck.GrossAmount,
            preTax,
            taxes,
            roth,
            other,
            paycheck.GrossAmount - preTax - taxes - roth - other,
            Sum((c, a) => FromTakeHome(c, a) && a.IsInvested),
            Sum((c, a) => FromTakeHome(c, a) && !a.IsInvested),
            Sum((c, _) => c.Contributor == ContributionContributorType.Employer));
    }

    // The plan amount when a payroll contribution on a regular paycheck differs from it.
    private static decimal? PlanDifference(FinanceData data, Paycheck paycheck, Contribution contribution)
    {
        if (data.Configuration is null || paycheck.Type != PaycheckType.Regular)
            return null;

        var rows = data.Plans
            .Where(p => p.AccountId == contribution.AccountId && p.ContributorType == contribution.Contributor)
            .ToList();
        if (rows.Count == 0)
            return null;

        var plan = Math.Round(PaySchedule.PlanAmount(rows, data.Salaries, data.Configuration, contribution.Date), 2);
        return Math.Abs(plan - contribution.Amount) >= 1 ? plan : null;
    }
}
