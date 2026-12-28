using PerFi.Domain.Entities;
using PerFi.Domain.Entities.Insights;

namespace PerFi.Application.Services.Insights;

internal static class SavingsCalculator
{
    private static readonly AccountKind[] InvestedKinds = [AccountKind.Plan401k, AccountKind.IRA, AccountKind.HSA, AccountKind.Brokerage];

    private sealed record Item(DateOnly Date, decimal Amount, ContributionContributorType Contributor, LedgerAccount Account);

    private sealed record Year(
        List<Item> Recorded,
        List<Item> Expected,
        List<DateOnly> PayDates,
        DateOnly Cutoff,
        DateOnly TrackingStart,
        int Entries,
        ContributionTotals SoFar,
        ContributionTotals Full,
        bool InProgress);

    public static IReadOnlyList<int> Years(FinanceData data)
        => [.. data.Snapshots.Select(s => s.Date.Year)
            .Concat(data.Contributions.Select(c => c.Date.Year))
            .Concat(data.Paychecks.Select(p => p.PayDate.Year))
            .Append(data.Today.Year)
            .Distinct()
            .OrderDescending()];

    private static int DefaultYear(FinanceData data)
    {
        var dates = data.Snapshots.Select(s => s.Date)
            .Concat(data.Contributions.Select(c => c.Date))
            .Concat(data.Paychecks.Select(p => p.PayDate))
            .ToList();
        return dates.Count == 0 ? data.Today.Year : dates.Max().Year;
    }

    // Invested and full-year figures for one year. Savings and "Other" account contributions are not savings here.
    public static (ContributionTotals SoFar, ContributionTotals Full) Totals(FinanceData data, int year)
    {
        var built = Build(data, new Ledger(data), year);
        return (built.SoFar, built.Full);
    }

    public static ContributionsYear Contributions(FinanceData data, int? requestedYear)
    {
        var ledger = new Ledger(data);
        var year = requestedYear ?? DefaultYear(data);
        var years = Years(data);
        var current = Build(data, ledger, year);

        var limits = InvestedKinds
            .Where(kind => kind != AccountKind.Brokerage && ledger.Accounts.Any(a => a.Kind == kind))
            .Select(kind =>
            {
                var limit = ContributionLimits.For(kind, year);
                decimal Counted(IEnumerable<Item> items) => items
                    .Where(i => i.Account.Kind == kind && ContributionLimits.Counts(kind, i.Contributor))
                    .Sum(i => i.Amount);

                return new LimitStatus(kind, Counted(current.Recorded), limit,
                    limit is null ? null : limit - Counted(current.Recorded.Concat(current.Expected)));
            })
            .ToList();

        var months = Enumerable.Range(1, 12)
            .Select(month => new MonthContributions(month,
                [.. InvestedKinds.Select(kind => new KindAmount(kind, Sum(current.Recorded.Where(i => i.Date.Month == month && i.Account.Kind == kind))))]))
            .ToList();

        var byYear = years
            .Where(y => y == year || data.Contributions.Any(c => c.Date.Year == y))
            .Order()
            .Select(y =>
            {
                var totals = y == year ? current.Full : Build(data, ledger, y).Full;
                return new YearContributions(y, totals.You, totals.Employer, totals.YourRate);
            })
            .ToList();

        var kinds = InvestedKinds
            .Where(kind => ledger.Accounts.Any(a => a.Kind == kind))
            .Select(kind => new KindContributions(
                kind,
                Sum(current.Recorded.Where(i => i.Account.Kind == kind), ContributionContributorType.Self),
                Sum(current.Recorded.Where(i => i.Account.Kind == kind), ContributionContributorType.Employer),
                Sum(current.Recorded.Concat(current.Expected).Where(i => i.Account.Kind == kind))))
            .ToList();

        var accounts = ledger.Accounts.Select((account, index) => (account, index)).ToDictionary(x => x.account.Id);
        var entries = data.Contributions
            .Where(c => c.Date.Year == year && accounts.ContainsKey(c.AccountId))
            .OrderByDescending(c => c.Date)
            .ThenBy(c => accounts[c.AccountId].index)
            .ThenBy(c => c.Contributor)
            .Select(c => new ContributionEntry(c.Id, c.Date, c.Amount, c.Contributor, c.AccountId,
                accounts[c.AccountId].account.Name, accounts[c.AccountId].account.Kind))
            .ToList();

        return new ContributionsYear(
            year,
            years,
            current.InProgress,
            current.Entries,
            current.SoFar,
            current.Full,
            Pace(data, ledger, year, current),
            limits,
            months,
            byYear,
            kinds,
            entries,
            ledger.Total(ledger.Last, a => a.Kind == AccountKind.Savings),
            entries.Where(e => e.Kind == AccountKind.Savings).Sum(e => e.Amount),
            data.Configuration?.YourSavingsRateGoalPercentage,
            data.Configuration?.TotalSavingsRateGoalPercentage);
    }

    private static Year Build(FinanceData data, Ledger ledger, int year)
    {
        var accounts = ledger.Accounts.ToDictionary(a => a.Id);
        var yearStart = new DateOnly(year, 1, 1);
        var yearEnd = new DateOnly(year, 12, 31);

        var dates = data.Snapshots.Select(s => s.Date)
            .Concat(data.Contributions.Select(c => c.Date))
            .Concat(data.Paychecks.Select(p => p.PayDate))
            .ToList();
        var trackingStart = dates.Count == 0 ? data.Today : dates.Min();

        // Recorded through the latest entry, contribution or paycheck of the year.
        var cutoff = dates.Where(d => d.Year == year).DefaultIfEmpty(yearStart.AddDays(-1)).Max();
        var lastEntry = data.Snapshots.Select(s => s.Date).Where(d => d.Year == year).DefaultIfEmpty(yearStart.AddDays(-1)).Max();

        var recorded = data.Contributions
            .Where(c => c.Date.Year == year && accounts.ContainsKey(c.AccountId))
            .Select(c => new Item(c.Date, c.Amount, c.Contributor, accounts[c.AccountId]))
            .ToList();

        var configuration = data.Configuration;
        List<DateOnly> payDates = configuration is null ? [] : [.. PaySchedule.PayDates(configuration, yearStart, yearEnd)];
        var tracked = payDates.Where(d => d >= trackingStart).ToList();
        // Past years are only what was recorded. Paydays after the last entry are still to come,
        // even when something else has been recorded since.
        var remaining = year >= data.Today.Year ? tracked.Where(d => d > lastEntry).ToList() : [];

        var expected = new List<Item>();
        if (configuration is not null)
        {
            var plans = data.Plans
                .Where(p => accounts.ContainsKey(p.AccountId))
                .GroupBy(p => (p.AccountId, p.ContributorType))
                .Select(g => (g.Key, Rows: (IReadOnlyList<AccountContributionPlan>)[.. g]))
                .ToList();

            foreach (var (key, rows) in plans)
            {
                // Whatever is already recorded covers the earliest paydays.
                var done = recorded.Count(r => r.Date > lastEntry && r.Account.Id == key.AccountId && r.Contributor == key.ContributorType);

                expected.AddRange(remaining
                    .Where(date => !accounts[key.AccountId].IsClosedOn(date))
                    .Select(date => new Item(date, Math.Round(PaySchedule.PlanAmount(rows, data.Salaries, configuration, date), 2), key.ContributorType, accounts[key.AccountId]))
                    .Where(item => item.Amount > 0)
                    .Skip(done));
            }
        }

        // Recorded paychecks replace the salary estimate for their payday, and bonuses add to it.
        var recordedGross = configuration is null ? [] : PaySchedule.RecordedGross(data.Paychecks, payDates, configuration);
        var bonuses = data.Paychecks.Where(p => p.Type == PaycheckType.Bonus && p.PayDate.Year == year).ToList();

        decimal? Gross(IReadOnlyList<DateOnly> payDatesToSum, DateOnly through)
        {
            if (configuration is null || (data.Salaries.Count == 0
                && (recordedGross.Count == 0 || payDatesToSum.Any(d => !recordedGross.ContainsKey(d)))))
                return null;

            var estimated = payDatesToSum.Where(d => !recordedGross.ContainsKey(d)).ToList();

            return (estimated.Count == 0 ? 0 : PaySchedule.Gross(data.Salaries, configuration, estimated))
                + payDatesToSum.Sum(d => recordedGross.GetValueOrDefault(d))
                + bonuses.Where(b => b.PayDate <= through).Sum(b => b.GrossAmount);
        }

        var soFarGross = Gross([.. tracked.Where(d => d <= cutoff)], cutoff);
        var fullGross = remaining.Count > 0 ? Gross([.. tracked.Where(d => d <= cutoff || d > lastEntry)], yearEnd) : soFarGross;

        return new Year(
            recorded,
            expected,
            payDates,
            cutoff,
            trackingStart,
            ledger.Dates.Count(d => d.Year == year),
            Summarize(recorded, soFarGross),
            Summarize([.. recorded, .. expected], fullGross),
            remaining.Count > 0);
    }

    private static ContributionTotals Summarize(List<Item> items, decimal? gross)
    {
        var you = Sum(items.Where(i => i.Account.IsInvested), ContributionContributorType.Self);
        var employer = Sum(items.Where(i => i.Account.IsInvested), ContributionContributorType.Employer);
        decimal? Rate(decimal amount) => gross is > 0 ? amount / gross * 100 : null;

        return new ContributionTotals(you, employer, you + employer, gross, Rate(you), Rate(employer), Rate(you + employer));
    }

    // Invested amounts from you and your employer.
    private static decimal Sum(IEnumerable<Item> items)
        => items.Where(i => i.Account.IsInvested && i.Contributor != ContributionContributorType.Other).Sum(i => i.Amount);

    private static decimal Sum(IEnumerable<Item> items, ContributionContributorType contributor)
        => items.Where(i => i.Account.IsInvested && i.Contributor == contributor).Sum(i => i.Amount);

    // Running total per payday: last year, this year so far, and the rest of this year from the plan.
    private static List<PacePoint> Pace(FinanceData data, Ledger ledger, int year, Year current)
    {
        if (current.PayDates.Count == 0)
            return [];

        static decimal?[] Running(IReadOnlyList<DateOnly> payDates, IEnumerable<Item> items, Func<DateOnly, bool> include)
        {
            var list = items.ToList();
            var values = new decimal?[payDates.Count];
            var total = 0m;
            var previous = DateOnly.MinValue;

            for (var i = 0; i < payDates.Count; i++)
            {
                // A contribution counts on the first payday on or after its date; the last payday takes the rest.
                var through = i == payDates.Count - 1 ? DateOnly.MaxValue : payDates[i];
                total += Sum(list.Where(item => item.Date > previous && item.Date <= through));
                previous = through;
                values[i] = include(payDates[i]) ? total : null;
            }

            return values;
        }

        var thisYear = Running(current.PayDates, current.Recorded, d => d >= current.TrackingStart && d <= current.Cutoff);

        var lastRecorded = current.PayDates.LastOrDefault(d => d <= current.Cutoff);
        var projected = current.InProgress
            ? Running(current.PayDates, current.Recorded.Concat(current.Expected),
                d => d >= current.TrackingStart && d >= (lastRecorded == default ? current.PayDates[0] : lastRecorded))
            : new decimal?[current.PayDates.Count];

        var lastYear = new decimal?[current.PayDates.Count];
        if (data.Configuration is not null && data.Contributions.Any(c => c.Date.Year == year - 1))
        {
            var previous = Build(data, ledger, year - 1);
            var values = Running(previous.PayDates, previous.Recorded, d => d >= previous.TrackingStart);
            for (var i = 0; i < lastYear.Length && values.Length > 0; i++)
                lastYear[i] = values[Math.Min(i, values.Length - 1)];
        }

        return [.. current.PayDates.Select((date, i) => new PacePoint(date, lastYear[i], thisYear[i], projected[i]))];
    }

    public static PlanOverview Plan(FinanceData data)
    {
        var ledger = new Ledger(data);
        var order = ledger.Accounts.Select((account, index) => (account, index)).ToDictionary(x => x.account.Id);

        var lines = data.Plans
            .Where(p => order.ContainsKey(p.AccountId))
            .GroupBy(p => (p.AccountId, p.ContributorType))
            .OrderBy(g => order[g.Key.AccountId].index)
            .ThenBy(g => g.Key.ContributorType)
            .Select(g =>
            {
                var rows = g.OrderBy(p => p.EffectiveDate).ToList();
                var current = rows.LastOrDefault(p => p.EffectiveDate <= data.Today);
                var next = rows.FirstOrDefault(p => p.EffectiveDate > data.Today);
                var account = order[g.Key.AccountId].account;
                var closed = account.IsClosedOn(data.Today);
                var (perPaycheck, perYear) = current is null || closed ? (0, 0) : Amounts(data, current, data.Today);

                return new PlanLine(account.Id, account.Name, account.Kind, g.Key.ContributorType, current, closed ? null : next, perPaycheck, perYear, rows, closed);
            })
            .ToList();

        decimal PerYear(ContributionContributorType contributor, bool savings)
            => lines.Where(l => l.Contributor == contributor && (l.Kind == AccountKind.Savings) == savings).Sum(l => l.PerYear);

        var you = PerYear(ContributionContributorType.Self, savings: false);
        var employer = PerYear(ContributionContributorType.Employer, savings: false);

        return new PlanOverview(
            you,
            employer,
            you + employer,
            lines.Where(l => l.Kind == AccountKind.Savings).Sum(l => l.PerYear),
            lines,
            [.. ledger.Accounts.Where(a => !a.IsClosedOn(data.Today)).Select(a => new PlanAccount(a.Id, a.Name, a.Kind))]);
    }

    // What an unsaved row would contribute, and where it puts you against the limit.
    public static PlanPreview? Preview(FinanceData data, AccountContributionPlan row)
    {
        var ledger = new Ledger(data);
        var account = ledger.Accounts.FirstOrDefault(a => a.Id == row.AccountId);
        if (account is null)
            return null;

        var (perPaycheck, perYear) = Amounts(data, row, row.EffectiveDate);
        var limit = ContributionLimits.For(account.Kind, row.EffectiveDate.Year);
        var counted = limit is not null && ContributionLimits.Counts(account.Kind, row.ContributorType);

        var used = !counted ? 0 : perYear + Plan(data).Lines
            .Where(l => l.Kind == account.Kind && ContributionLimits.Counts(l.Kind, l.Contributor)
                && (l.AccountId != row.AccountId || l.Contributor != row.ContributorType))
            .Sum(l => l.Next is null ? l.PerYear : Amounts(data, l.Next, l.Next.EffectiveDate).PerYear);

        return new PlanPreview(perPaycheck, perYear, account.Kind, counted ? limit : null, used);
    }

    // Per paycheck and per year for a row in effect on the date, including its yearly increases.
    private static (decimal PerPaycheck, decimal PerYear) Amounts(FinanceData data, AccountContributionPlan row, DateOnly date)
    {
        if (data.Configuration is null)
            return (0, 0);

        var salary = PaySchedule.SalaryAt(data.Salaries, data.Configuration, date);
        var cycles = PaySchedule.CyclesPerYear(data.Configuration);
        var on = date < row.EffectiveDate ? row.EffectiveDate : date;
        var regular = Projection.ContributionPlanCalculator.CalculateContribution(row, on, false, salary / cycles, salary);
        var lump = Projection.ContributionPlanCalculator.CalculateContribution(row, on, true, salary / cycles, salary) - regular;

        return (Math.Round(regular != 0 ? regular : lump, 2), Math.Round(regular * cycles + lump, 2));
    }
}
