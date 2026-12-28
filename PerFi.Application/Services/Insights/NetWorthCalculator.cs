using PerFi.Domain.Entities;
using PerFi.Domain.Entities.Insights;

namespace PerFi.Application.Services.Insights;

internal static class NetWorthCalculator
{
    private const int TrendEntries = 6;
    private const int LatestMilestones = 4;

    public static decimal? Percent(decimal now, decimal then) => then == 0 ? null : (now - then) / Math.Abs(then) * 100;

    public static NetWorthSummary Summary(FinanceData data, EntryRange range)
    {
        var ledger = new Ledger(data);
        var baseline = ledger.Baseline(range);
        var shown = ledger.Count == 0 ? [] : Enumerable.Range(ledger.ChartStart(range), ledger.Count - ledger.ChartStart(range)).ToList();

        var groups = OpenDuring(ledger, range)
            .GroupBy(account => account.Group)
            .OrderBy(group => group.Key)
            .Select(group =>
            {
                bool InGroup(LedgerAccount account) => account.Group == group.Key;
                var now = ledger.Total(ledger.Last, InGroup);
                var then = ledger.Total(Math.Min(baseline, ledger.Last), InGroup);

                return new GroupSeries(
                    group.Key,
                    [.. shown.Select(index => ledger.Total(index, InGroup))],
                    now,
                    then,
                    Percent(now, then),
                    Amounts(ledger, baseline, group));
            })
            .ToList();

        return new NetWorthSummary(
            LatestDate(ledger),
            BaselineDate(ledger, baseline),
            ledger.Total(ledger.Last),
            ledger.Changes(baseline, ledger.Last),
            [.. shown.Select(index => ledger.Dates[index])],
            groups,
            [.. Milestones.Levels(ledger, data.Configuration, GoalMeasure.NetWorth).TakeLast(LatestMilestones)]);
    }

    public static InvestmentsSummary Investments(FinanceData data, EntryRange range)
    {
        var ledger = new Ledger(data);
        var baseline = ledger.Baseline(range);
        var first = Math.Max(1, ledger.ChartStart(range) + 1);

        static bool Invested(LedgerAccount account) => account.IsInvested;

        var steps = Enumerable.Range(first, Math.Max(0, ledger.Count - first))
            .Select(index => new InvestmentStep(ledger.Dates[index], ledger.Step(index, Invested)))
            .ToList();

        var kinds = OpenDuring(ledger, range)
            .Where(Invested)
            .GroupBy(account => account.Kind)
            .OrderBy(group => group.Key)
            .Select(group => new InvestmentKindRow(
                group.Key,
                ledger.Total(ledger.Last, account => account.Kind == group.Key),
                ledger.Changes(baseline, ledger.Last, account => account.Kind == group.Key),
                Amounts(ledger, baseline, group)))
            .ToList();

        return new InvestmentsSummary(
            LatestDate(ledger),
            BaselineDate(ledger, baseline),
            ledger.Total(ledger.Last, Invested),
            ledger.Changes(baseline, ledger.Last, Invested),
            steps,
            kinds);
    }

    public static HistorySummary History(FinanceData data, EntryRange range)
    {
        var ledger = new Ledger(data);
        var baseline = ledger.Baseline(range);
        var indexes = Enumerable.Range(0, ledger.Count).ToList();

        HistoryRow Row(string name, AccountGroup? group, int? accountId, Func<LedgerAccount, bool> filter, IReadOnlyList<HistoryRow> accounts)
        {
            var values = indexes.Select(index => ledger.Total(index, filter)).ToList();
            var changes = values.Select((value, i) => i == 0 ? 0 : value - values[i - 1]).ToList();
            var members = ledger.Accounts.Where(filter).ToList();
            var recorded = indexes.Select(index => members.Any(account => ledger.IsRecorded(index, account.Id))).ToList();
            var now = values.Count == 0 ? 0 : values[^1];
            var then = values.Count == 0 ? 0 : values[baseline];

            return new HistoryRow(name, group, accountId, values, changes, recorded, now - then, Percent(now, then), accounts);
        }

        var groups = ledger.Accounts
            .GroupBy(account => account.Group)
            .OrderBy(group => group.Key)
            .Select(group => Row(
                group.Key.ToString(),
                group.Key,
                null,
                account => account.Group == group.Key,
                [.. group.Select(account => Row(account.Name, null, account.Id, other => other.Id == account.Id, []))]))
            .ToList();

        return new HistorySummary(
            BaselineDate(ledger, baseline),
            Math.Max(0, Math.Min(baseline, ledger.Last - TrendEntries)),
            [.. indexes.Select(index => new HistoryEntry(ledger.EntryIds[index], ledger.Dates[index]))],
            groups,
            Row("Net worth", null, null, _ => true, []));
    }

    private static DateOnly? LatestDate(Ledger ledger) => ledger.Count == 0 ? null : ledger.Dates[ledger.Last];

    private static DateOnly? BaselineDate(Ledger ledger, int baseline) => ledger.Count == 0 ? null : ledger.Dates[baseline];

    // Accounts closed before the charted range are zero throughout it, so they are not listed.
    private static IEnumerable<LedgerAccount> OpenDuring(Ledger ledger, EntryRange range)
        => ledger.Count == 0
            ? ledger.Accounts
            : ledger.Accounts.Where(account => !account.IsClosedOn(ledger.Dates[ledger.ChartStart(range)]));

    private static List<AccountAmount> Amounts(Ledger ledger, int baseline, IEnumerable<LedgerAccount> accounts)
        => [.. accounts.Select(account => new AccountAmount(
            account.Id,
            account.Name,
            ledger.Balance(ledger.Last, account.Id),
            ledger.Balance(ledger.Last, account.Id) - (ledger.Count == 0 ? 0 : ledger.Balance(baseline, account.Id))))];
}
