using PerFi.Application.Services.Insights;
using PerFi.Domain.Entities;

namespace PerFi.Application.Services.Retirement;

// A rough cost basis, so it is known how much can be reached early without tax or penalty.
internal static class BasisCalculator
{
    // For Roth or taxable money: an assumed share of each balance when first entered, plus your own
    // contributions since. Accounts are totalled so money moved between them keeps its basis,
    // and the total is never more than what is there now.
    public static decimal Estimate(FinanceData data, Ledger ledger, TaxTreatment treatment)
    {
        if (ledger.Count == 0)
            return 0;

        var share = data.Assumptions.AssumedBasisPercentage / 100;
        var from = ledger.Dates[0];
        decimal basis = 0, balance = 0;

        foreach (var account in ledger.Accounts.Where(a => a.IsInvested && a.TaxTreatment == treatment))
        {
            decimal Own(DateOnly through) => ledger.ContributionsBetween(account.Id, from, through)
                .Where(c => c.Contributor == ContributionContributorType.Self)
                .Sum(c => c.Amount);

            var first = ledger.FirstEntry(account.Id);
            if (first >= 0)
                basis += share * Math.Max(0, ledger.Balance(first, account.Id) - Own(ledger.Dates[first]));

            basis += Own(ledger.Dates[ledger.Last]);
            balance += Math.Max(0, ledger.Balance(ledger.Last, account.Id));
        }

        return Math.Clamp(basis, 0, balance);
    }
}
