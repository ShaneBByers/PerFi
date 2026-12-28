using PerFi.Domain.Entities;
using PerFi.Domain.Entities.Insights;

namespace PerFi.Application.Services.Insights;

internal sealed record LedgerAccount(
    int Id, string Name, AccountKind Kind, string InstitutionName, DateOnly? ClosedDate = null, TaxTreatment? TaxTreatment = null)
{
    public AccountGroup Group => AccountKindMap.GroupOf(Kind);
    public bool IsInvested => AccountKindMap.IsInvested(Kind);
    public bool IsClosedOn(DateOnly date) => ClosedDate <= date;
}

// Entries in date order with a balance for every account: the last recorded one, or zero before the first.
internal sealed class Ledger
{
    private const int PaceEntries = 26;

    private readonly Dictionary<int, decimal[]> _balances = [];
    private readonly Dictionary<int, HashSet<int>> _recorded = [];
    private readonly Dictionary<int, int> _firstEntry = [];
    private readonly Dictionary<int, Contribution[]> _contributions;

    public Ledger(FinanceData data)
    {
        var snapshots = data.Snapshots.OrderBy(snapshot => snapshot.Date).ThenBy(snapshot => snapshot.Id).ToList();
        Dates = [.. snapshots.Select(snapshot => snapshot.Date)];
        EntryIds = [.. snapshots.Select(snapshot => snapshot.Id)];

        var institutions = data.Institutions.ToDictionary(institution => institution.Id);
        Accounts =
        [
            .. data.Accounts
                .Select(account => (Account: account, Institution: institutions.GetValueOrDefault(account.InstitutionId)))
                .OrderBy(item => AccountKindMap.GroupOf(item.Account.Kind))
                .ThenBy(item => item.Institution?.DisplayOrder ?? int.MaxValue)
                .ThenBy(item => item.Account.DisplayOrder)
                .ThenBy(item => item.Account.Name, StringComparer.OrdinalIgnoreCase)
                .Select(item => new LedgerAccount(item.Account.Id, item.Account.Name, item.Account.Kind, item.Institution?.Name ?? string.Empty,
                    item.Account.ClosedDate, item.Account.TaxTreatment))
        ];

        var byEntry = snapshots
            .Select(snapshot => snapshot.AccountBalances.ToDictionary(balance => balance.Account.Id, balance => balance.Balance))
            .ToList();

        foreach (var account in Accounts)
        {
            var balances = new decimal[snapshots.Count];
            var recorded = new HashSet<int>();
            var carried = 0m;

            for (var index = 0; index < snapshots.Count; index++)
            {
                if (byEntry[index].TryGetValue(account.Id, out var balance))
                {
                    carried = balance;
                    recorded.Add(index);
                    _firstEntry.TryAdd(account.Id, index);
                }

                if (account.IsClosedOn(snapshots[index].Date))
                    carried = 0m;

                balances[index] = carried;
            }

            _balances[account.Id] = balances;
            _recorded[account.Id] = recorded;
        }

        _contributions = data.Contributions
            .GroupBy(contribution => contribution.AccountId)
            .ToDictionary(group => group.Key, group => group.OrderBy(contribution => contribution.Date).ToArray());
    }

    public IReadOnlyList<LedgerAccount> Accounts { get; }
    public IReadOnlyList<DateOnly> Dates { get; }
    public IReadOnlyList<int> EntryIds { get; }
    public int Count => Dates.Count;
    public int Last => Dates.Count - 1;

    public decimal Balance(int index, int accountId)
        => index >= 0 && _balances.TryGetValue(accountId, out var balances) ? balances[index] : 0m;

    public bool IsRecorded(int index, int accountId)
        => _recorded.TryGetValue(accountId, out var recorded) && recorded.Contains(index);

    public bool IsTracked(int index, int accountId)
        => _firstEntry.TryGetValue(accountId, out var first) && first <= index;

    // The index of the first entry that recorded the account, or -1.
    public int FirstEntry(int accountId)
        => _firstEntry.TryGetValue(accountId, out var first) ? first : -1;

    public decimal Total(int index, Func<LedgerAccount, bool>? filter = null)
        => Accounts.Where(account => filter?.Invoke(account) ?? true).Sum(account => Balance(index, account.Id));

    // Index of the last entry on or before the date, or -1.
    public int EntryOnOrBefore(DateOnly date)
    {
        var index = Last;
        while (index >= 0 && Dates[index] > date)
            index--;

        return index;
    }

    public int Baseline(EntryRange range)
    {
        if (Count == 0)
            return 0;

        if (range.IsAll)
            return 0;

        if (range.IsYearToDate)
            return Math.Max(0, EntryOnOrBefore(new DateOnly(Dates[Last].Year, 1, 1).AddDays(-1)));

        return Math.Max(0, Last - range.Entries);
    }

    // Charts keep some history on screen even when comparing against the previous entry only.
    public int ChartStart(EntryRange range) => Math.Max(0, Math.Min(Baseline(range), Last - 13));

    public IEnumerable<Contribution> ContributionsBetween(int accountId, DateOnly after, DateOnly through)
        => _contributions.TryGetValue(accountId, out var contributions)
            ? contributions.Where(contribution => contribution.Date > after && contribution.Date <= through)
            : [];

    public ChangeBreakdown Step(int index, Func<LedgerAccount, bool>? filter = null)
    {
        decimal you = 0, employer = 0, other = 0, market = 0, added = 0;
        decimal assets = 0, debt = 0, checking = 0, savings = 0, otherAccounts = 0;

        foreach (var account in Accounts)
        {
            if (index <= 0 || !(filter?.Invoke(account) ?? true))
                continue;

            var delta = Balance(index, account.Id) - Balance(index - 1, account.Id);

            if (account.IsInvested)
            {
                if (!IsTracked(index, account.Id))
                    continue;

                var isNew = !IsTracked(index - 1, account.Id);
                // A new account brings all of its contributions since the first entry with it.
                var contributions = ContributionsBetween(account.Id, Dates[isNew ? 0 : index - 1], Dates[index]);
                var contributed = 0m;

                foreach (var contribution in contributions)
                {
                    contributed += contribution.Amount;
                    switch (contribution.Contributor)
                    {
                        case ContributionContributorType.Self:
                            you += contribution.Amount;
                            break;
                        case ContributionContributorType.Employer:
                            employer += contribution.Amount;
                            break;
                        default:
                            other += contribution.Amount;
                            break;
                    }
                }

                if (isNew)
                    added += delta - contributed;
                else
                    market += delta - contributed;

                continue;
            }

            switch (account.Group)
            {
                case AccountGroup.Assets:
                    assets += delta;
                    break;
                case AccountGroup.Debt:
                    debt += delta;
                    break;
                case AccountGroup.Checking:
                    checking += delta;
                    break;
                case AccountGroup.Savings:
                    savings += delta;
                    break;
                default:
                    otherAccounts += delta;
                    break;
            }
        }

        var net = you + employer + other + market + added + assets + debt + checking + savings + otherAccounts;
        return new ChangeBreakdown(you, employer, other, market, added, assets, debt, checking, savings, otherAccounts, net);
    }

    public ChangeBreakdown Changes(int from, int to, Func<LedgerAccount, bool>? filter = null)
    {
        var total = new ChangeBreakdown(0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0);

        for (var index = Math.Max(1, from + 1); index <= to; index++)
        {
            var step = Step(index, filter);
            total = new ChangeBreakdown(
                total.You + step.You,
                total.Employer + step.Employer,
                total.Other + step.Other,
                total.Market + step.Market,
                total.NewAccounts + step.NewAccounts,
                total.Assets + step.Assets,
                total.Debt + step.Debt,
                total.Checking + step.Checking,
                total.Savings + step.Savings,
                total.OtherAccounts + step.OtherAccounts,
                total.Net + step.Net);
        }

        return total;
    }

    // Average change per entry over the recent entries, used for every estimate.
    public decimal Pace(Func<int, decimal> value, int from = 0)
    {
        var entries = Math.Min(PaceEntries, Last - from);
        return entries > 0 ? (value(Last) - value(Last - entries)) / entries : 0m;
    }

    // The date reached after moving "needed" at the recent pace, or null when it is not moving that way.
    public DateOnly? DateToReach(decimal needed, decimal pace)
    {
        var entries = Math.Min(PaceEntries, Last);
        if (pace <= 0 || entries <= 0)
            return null;

        var gap = (Dates[Last].DayNumber - Dates[Last - entries].DayNumber) / (double)entries;
        var days = Math.Ceiling((double)(needed / pace)) * gap;

        return days < 365 * 80 ? Dates[Last].AddDays((int)Math.Round(days)) : null;
    }

    public decimal? MonthlyPace(decimal pace)
    {
        var entries = Math.Min(PaceEntries, Last);
        if (entries <= 0)
            return null;

        var gap = (Dates[Last].DayNumber - Dates[Last - entries].DayNumber) / (decimal)entries;
        return gap > 0 ? pace * 30.44m / gap : null;
    }
}
