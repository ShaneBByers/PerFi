using PerFi.Application.Services.Insights;
using PerFi.Domain.Entities.Insights;

namespace PerFi.Application.Services.Retirement;

internal static class AllocationCalculator
{
    // Flag a rebalance when the actual stock share is more than this many points from the plan.
    private const decimal Band = 5m;

    public static AllocationStatus Status(FinanceData data, Ledger ledger)
    {
        decimal? plan = data.Configuration is { } configuration && data.AllocationSteps.Count > 0
            ? RetirementEngine.StockShare(data.AllocationSteps, RetirementEngine.AgeOn(configuration.BirthDate, data.Today)) * 100
            : null;
        var shares = data.Accounts.ToDictionary(a => a.Id, a => a.StockPercentage);

        List<AllocationAccount> accounts =
        [
            .. ledger.Accounts
                .Where(a => a.IsInvested && !a.IsClosedOn(data.Today) && ledger.Balance(ledger.Last, a.Id) > 0)
                .Select(a => new AllocationAccount(
                    a.Id, a.Name, ledger.Balance(ledger.Last, a.Id), shares[a.Id], shares[a.Id] - plan))
        ];

        var total = accounts.Sum(a => a.Balance);
        var known = accounts.Where(a => a.Stocks is not null).ToList();
        var covered = known.Sum(a => a.Balance);
        decimal? stocks = covered > 0 ? known.Sum(a => a.Balance * a.Stocks!.Value) / covered : null;
        var difference = stocks - plan;

        return new AllocationStatus(
            stocks,
            plan,
            difference,
            total > 0 ? covered / total * 100 : 0,
            difference is { } off && Math.Abs(off) > Band,
            accounts);
    }
}
