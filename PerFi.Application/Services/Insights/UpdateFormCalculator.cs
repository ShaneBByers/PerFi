using PerFi.Domain.Entities;
using PerFi.Domain.Entities.Insights;

namespace PerFi.Application.Services.Insights;

internal static class UpdateFormCalculator
{
    private sealed record Source(int AccountId, ContributionContributorType Contributor, decimal Amount);

    public static DateOnly DefaultDate(FinanceData data, Ledger ledger)
    {
        if (ledger.Count == 0)
            return data.Today;

        return data.Configuration is null ? data.Today : PaySchedule.NextPayDate(data.Configuration, ledger.Dates[ledger.Last]);
    }

    public static UpdateForm Calculate(FinanceData data, DateOnly? requestedDate, DraftSource source)
    {
        var ledger = new Ledger(data);
        var date = requestedDate ?? DefaultDate(data, ledger);
        var previous = ledger.EntryOnOrBefore(date.AddDays(-1));
        DateOnly? previousDate = previous >= 0 ? ledger.Dates[previous] : null;
        var existing = ledger.EntryOnOrBefore(date);
        int? existingId = existing >= 0 && ledger.Dates[existing] == date ? ledger.EntryIds[existing] : null;

        var accounts = ledger.Accounts.ToDictionary(account => account.Id);
        var order = ledger.Accounts.Select((account, index) => (account.Id, index)).ToDictionary(item => item.Id, item => item.index);

        // Contributions after this are already part of the update being entered.
        var after = previousDate ?? date.AddDays(-1);
        var recorded = data.Contributions
            .Where(c => c.Date > after && c.Date <= date && accounts.ContainsKey(c.AccountId))
            .OrderBy(c => c.Date)
            .ToList();

        IReadOnlyList<DateOnly> payDates = data.Configuration is not null && previousDate is not null
            ? PaySchedule.PayDates(data.Configuration, previousDate.Value.AddDays(1), date)
            : [date];

        // A bonus is never copied, and its contributions don't stand in for a payday.
        var bonusIds = data.Paychecks.Where(p => p.Type == PaycheckType.Bonus).Select(p => p.Id).ToHashSet();
        bool FromBonus(Contribution c) => c.PaycheckId is { } id && bonusIds.Contains(id);

        var plans = data.Plans
            .Where(plan => accounts.ContainsKey(plan.AccountId))
            .GroupBy(plan => (plan.AccountId, plan.ContributorType))
            .ToDictionary(group => group.Key, group => (IReadOnlyList<AccountContributionPlan>)[.. group]);

        decimal? PlanAmount((int, ContributionContributorType) key, DateOnly payDate)
            => data.Configuration is not null && plans.TryGetValue(key, out var rows)
                ? Math.Round(PaySchedule.PlanAmount(rows, data.Salaries, data.Configuration, payDate), 2)
                : null;

        var fromPaycheck = FromPaycheckRule(data);
        var drafts = new List<(Source Item, DateOnly Date)>();

        if (source == DraftSource.Plan)
        {
            foreach (var payDate in payDates)
            {
                foreach (var key in plans.Keys)
                {
                    if (PlanAmount(key, payDate) is > 0 and var amount)
                        drafts.Add((new Source(key.AccountId, key.ContributorType, amount), payDate));
                }
            }
        }
        else
        {
            var last = LastContributions(data, ledger, previous, after, FromBonus).Where(item => accounts.ContainsKey(item.AccountId)).ToList();
            foreach (var payDate in payDates)
                drafts.AddRange(last.Select(item => (item, payDate)));
        }

        var draft = drafts
            .Where(item => !accounts[item.Item.AccountId].IsClosedOn(item.Date))
            .GroupBy(item => (item.Item.AccountId, item.Item.Contributor))
            .SelectMany(group =>
            {
                // Whatever is already recorded covers the earliest paydays.
                var done = recorded.Count(c => c.AccountId == group.Key.AccountId && c.Contributor == group.Key.Contributor && !FromBonus(c));
                return group.OrderBy(item => item.Date).Skip(done);
            })
            .OrderBy(item => item.Date)
            .ThenBy(item => order[item.Item.AccountId])
            .ThenBy(item => item.Item.Contributor)
            .Select(item =>
            {
                var account = accounts[item.Item.AccountId];
                var plan = PlanAmount((account.Id, item.Item.Contributor), item.Date);
                return new DraftContribution(account.Id, account.Name, account.Kind, item.Item.Contributor, item.Date, item.Item.Amount,
                    plan is not null && Math.Abs(plan.Value - item.Item.Amount) >= 1 ? plan : null,
                    fromPaycheck(account, item.Item.Contributor));
            })
            .ToList();

        return new UpdateForm(
            date,
            previousDate,
            existingId,
            Institutions(data, ledger, date, previous, existingId is null ? -1 : existing),
            draft,
            [.. recorded.Select(c => new ContributionEntry(c.Id, c.Date, c.Amount, c.Contributor, c.AccountId,
                accounts[c.AccountId].Name, accounts[c.AccountId].Kind))],
            DraftPaychecks(data, payDates),
            [.. data.Paychecks
                .Where(p => p.PayDate > after && p.PayDate <= date)
                .Select(p => new RecordedPaycheck(p.Id, p.PayDate, p.Type, p.GrossAmount))]);
    }

    // Whether a contribution is part of a paycheck: as it was on the last one, or, for one
    // never recorded, when it goes to a 401k or HSA or comes from your employer.
    private static Func<LedgerAccount, ContributionContributorType, bool> FromPaycheckRule(FinanceData data)
    {
        var last = data.Paychecks.Where(p => p.Type == PaycheckType.Regular).MaxBy(p => p.PayDate);
        var linked = data.Contributions
            .Where(c => last is not null && c.PaycheckId == last.Id)
            .Select(c => (c.AccountId, c.Contributor))
            .ToHashSet();
        var recorded = data.Contributions.Select(c => (c.AccountId, c.Contributor)).ToHashSet();

        return (account, contributor) => linked.Contains((account.Id, contributor))
            || ((last is null || !recorded.Contains((account.Id, contributor)))
                && (contributor == ContributionContributorType.Employer || PaycheckCalculator.IsPayroll(account.Kind, contributor)));
    }

    // One paycheck per payday that has none recorded, copied from the last regular one before it.
    private static List<DraftPaycheck> DraftPaychecks(FinanceData data, IReadOnlyList<DateOnly> payDates)
    {
        if (data.Configuration is null)
            return [];

        var recorded = PaySchedule.RecordedGross(data.Paychecks, payDates, data.Configuration);

        return [.. payDates
            .Where(payDate => !recorded.ContainsKey(payDate))
            .Select(payDate =>
            {
                var last = data.Paychecks
                    .Where(p => p.Type == PaycheckType.Regular && p.PayDate < payDate)
                    .MaxBy(p => p.PayDate);
                return new DraftPaycheck(payDate, last?.GrossAmount, last?.Deductions ?? []);
            })];
    }

    // The latest amount per account and contributor in the previous entry's period,
    // or else everything on the latest earlier contribution date.
    private static IEnumerable<Source> LastContributions(
        FinanceData data, Ledger ledger, int previous, DateOnly through, Func<Contribution, bool> exclude)
    {
        var earlier = data.Contributions.Where(c => c.Date <= through && !exclude(c)).ToList();
        var period = previous > 0
            ? earlier.Where(c => c.Date > ledger.Dates[previous - 1]).ToList()
            : [];

        if (period.Count == 0 && earlier.Count > 0)
        {
            var latest = earlier.Max(c => c.Date);
            period = [.. earlier.Where(c => c.Date == latest)];
        }

        return period
            .GroupBy(c => (c.AccountId, c.Contributor))
            .Select(group => group.OrderBy(c => c.Date).ThenBy(c => c.Id).Last())
            .Select(c => new Source(c.AccountId, c.Contributor, c.Amount));
    }

    // "existing" is the entry already saved on the chosen date, or -1.
    private static List<UpdateInstitution> Institutions(FinanceData data, Ledger ledger, DateOnly date, int previous, int existing)
    {
        var accounts = ledger.Accounts.ToDictionary(account => account.Id);
        var institutions = data.Institutions.ToDictionary(institution => institution.Id);

        return
        [
            .. data.Accounts
                .Where(account => !accounts[account.Id].IsClosedOn(date))
                .GroupBy(account => account.InstitutionId)
                .Select(group => (Institution: institutions.GetValueOrDefault(group.Key), Accounts: group))
                .OrderBy(item => item.Institution?.DisplayOrder ?? int.MaxValue)
                .ThenBy(item => item.Institution?.Name)
                .Select(item => new UpdateInstitution(
                    item.Institution?.Name ?? "Other",
                    [
                        .. item.Accounts
                            .OrderBy(account => account.DisplayOrder)
                            .ThenBy(account => account.Name, StringComparer.OrdinalIgnoreCase)
                            .Select(account => accounts[account.Id])
                            .Select(account => new UpdateAccount(
                                account.Id,
                                account.Name,
                                account.Kind,
                                account.Group == AccountGroup.Debt,
                                account.IsInvested,
                                previous >= 0 && ledger.IsTracked(previous, account.Id) ? ledger.Balance(previous, account.Id) : null,
                                existing >= 0 && ledger.IsRecorded(existing, account.Id) ? ledger.Balance(existing, account.Id) : null))
                    ]))
        ];
    }
}
