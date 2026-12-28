using PerFi.Domain.Entities;
using PerFi.Domain.Entities.Insights;

namespace PerFi.Application.Services.Insights;

internal static class ProgressCalculator
{
    private const int DebtChartStride = 4;

    public static MilestoneSummary Milestones(FinanceData data, GoalMeasure series)
    {
        var ledger = new Ledger(data);
        var levels = Insights.Milestones.Levels(ledger, data.Configuration, series);
        if (ledger.Count == 0)
            return new MilestoneSummary(series, levels, [], [], null);

        var first = ledger.Dates[0];
        var years = Enumerable.Range(first.Year, Math.Max(0, data.Today.Year - first.Year) + 1).ToList();

        var birthdays = data.Configuration is null
            ? []
            : Dated(ledger, series, years
                .Select(year => (Date: Birthday(data.Configuration.BirthDate, year), Number: year - data.Configuration.BirthDate.Year))
                .Where(item => item.Date >= first && item.Date <= data.Today));

        var newYears = Dated(ledger, series, years
            .Select(year => (Date: new DateOnly(year, 1, 1), Number: year))
            .Where(item => item.Date >= first && item.Date <= data.Today));

        return new MilestoneSummary(series, levels, birthdays, newYears, Records(ledger));
    }

    private static DateOnly Birthday(DateOnly birthDate, int year)
        => birthDate.AddYears(year - birthDate.Year);

    private static List<DatedRow> Dated(Ledger ledger, GoalMeasure series, IEnumerable<(DateOnly Date, int Number)> dates)
    {
        var rows = new List<DatedRow>();

        foreach (var (date, number) in dates)
        {
            var index = ledger.EntryOnOrBefore(date);
            if (index < 0)
                continue;

            var value = Insights.Milestones.Value(ledger, series, index);
            rows.Add(new DatedRow(number, ledger.Dates[index], value, rows.Count == 0 ? null : value - rows[^1].Value));
        }

        return rows;
    }

    private static MilestoneRecords Records(Ledger ledger)
    {
        var steps = Enumerable.Range(1, Math.Max(0, ledger.Last))
            .Select(index => (Date: ledger.Dates[index], Change: ledger.Step(index)))
            .ToList();
        var lifetime = ledger.Changes(0, ledger.Last);

        return new MilestoneRecords(
            steps.Count == 0 ? null : steps.Select(s => new DatedValue(s.Date, s.Change.Net)).MaxBy(s => s.Value),
            steps.Count == 0 ? null : steps.Select(s => new DatedValue(s.Date, s.Change.Market)).MaxBy(s => s.Value),
            steps.Count == 0 ? null : steps.Select(s => new DatedValue(s.Date, s.Change.Market)).MinBy(s => s.Value),
            lifetime.You,
            lifetime.Market);
    }

    public static UpcomingSummary Upcoming(FinanceData data)
    {
        var ledger = new Ledger(data);
        var accounts = ledger.Accounts.ToDictionary(a => a.Id);
        var items = new List<UpcomingItem>();
        int? Age(DateOnly date) => Insights.Milestones.AgeAt(data.Configuration, date);

        foreach (var plan in data.Plans.Where(p => p.EffectiveDate > data.Today))
        {
            if (accounts.TryGetValue(plan.AccountId, out var account) && account.Kind != AccountKind.Savings && !account.IsClosedOn(plan.EffectiveDate))
            {
                items.Add(new UpcomingItem(plan.EffectiveDate, UpcomingType.Plan, Age(plan.EffectiveDate),
                    AccountName: account.Name, Contributor: plan.ContributorType, Plan: plan));
            }
        }

        foreach (var series in Insights.Milestones.Series)
        {
            if (Insights.Milestones.Levels(ledger, data.Configuration, series).FirstOrDefault(l => l.IsEstimate) is { } next)
                items.Add(new UpcomingItem(next.Date, UpcomingType.Level, next.Age, Series: series, Level: next.Level));
        }

        foreach (var goal in GoalCalculator.Progress(data, ledger))
        {
            // Savings stays in the background.
            var savings = goal.Measure == GoalMeasure.Savings
                || (goal.AccountId is { } id && accounts.TryGetValue(id, out var account) && account.Kind == AccountKind.Savings);
            if (goal.Estimate is { } reach && !savings)
                items.Add(new UpcomingItem(reach, UpcomingType.Goal, Age(reach), AccountName: goal.Name, Level: goal.TargetAmount));
        }

        foreach (var account in ledger.Accounts.Where(a => a.Kind == AccountKind.Loan))
        {
            if (PayoffEstimate(ledger, account.Id) is { } estimate)
                items.Add(new UpcomingItem(estimate, UpcomingType.Debt, Age(estimate), AccountName: account.Name));
        }

        if (data.Configuration is { } configuration)
        {
            var birth = configuration.BirthDate;
            (DateOnly Date, AgeEvent Event)[] ages =
            [
                (new DateOnly(birth.Year + 55, 1, 1), AgeEvent.RuleOf55),
                (birth.AddYears(59).AddMonths(6), AgeEvent.EarlyWithdrawal),
                (birth.AddYears(62), AgeEvent.SocialSecurity),
                (birth.AddYears(65), AgeEvent.Medicare),
                (birth.AddYears(75), AgeEvent.RequiredDistributions)
            ];

            items.AddRange(ages
                .Where(item => item.Date > data.Today)
                .Select(item => new UpcomingItem(item.Date, UpcomingType.Age, Age(item.Date), AgeEvent: item.Event)));
        }

        var sorted = items.OrderBy(item => item.Date).ToList();
        var soon = data.Today.AddYears(1);

        return new UpcomingSummary(
            [.. sorted.Where(item => item.Date <= soon)],
            [.. sorted.Where(item => item.Date > soon)]);
    }

    public static YearsSummary Years(FinanceData data)
    {
        var ledger = new Ledger(data);
        if (ledger.Count == 0)
            return new YearsSummary(null, []);

        var rows = Enumerable.Range(0, ledger.Count)
            .GroupBy(index => ledger.Dates[index].Year)
            .OrderBy(group => group.Key)
            .Select(group =>
            {
                var year = group.Key;
                // A year starts at the last entry of the year before, or the first entry ever.
                var start = Math.Max(0, group.Min() - 1);
                var end = group.Max();
                var steps = group.Where(index => index > 0).Select(index => ledger.Step(index).Net).ToList();
                var totals = SavingsCalculator.Totals(data, year).Full;
                var spent = data.Transactions.Where(t => t.Date.Year == year && t.Amount < 0).ToList();

                return new YearRow(
                    year,
                    year == data.Today.Year,
                    ledger.Total(start),
                    ledger.Total(end),
                    ledger.Changes(start, end),
                    totals.YourRate,
                    totals.TotalRate,
                    spent.Count == 0 ? null : -spent.Sum(t => t.Amount),
                    steps.Count == 0 ? null : steps.Max(),
                    steps.Count == 0 ? null : steps.Min());
            })
            .ToList();

        return new YearsSummary(ledger.Dates[0], rows);
    }

    public static DebtSummary Debt(FinanceData data)
    {
        var ledger = new Ledger(data);
        if (ledger.Count == 0)
            return new DebtSummary(null, null, null, []);

        var loans = ledger.Accounts
            .Where(a => a.Kind is AccountKind.Mortgage or AccountKind.Loan)
            .Select(account =>
            {
                var owed = Enumerable.Range(0, ledger.Count).Select(i => -ledger.Balance(i, account.Id)).ToList();
                var now = owed[^1];
                var largest = Math.Max(0, owed.Max());
                var paid = largest - Math.Max(0, now);
                var lastOwing = owed.FindLastIndex(value => value > 0);
                DateOnly? paidOff = now <= 0 && lastOwing >= 0 ? ledger.Dates[lastOwing + 1] : null;
                // A straight line is wrong for a mortgage, so only other loans get an estimate.
                var estimate = account.Kind == AccountKind.Loan ? PayoffEstimate(ledger, account.Id) : null;
                var pace = LoanPace(ledger, account.Id);

                return new LoanSummary(
                    account.Id,
                    account.Name,
                    account.Kind,
                    now,
                    paid,
                    largest > 0 ? paid / largest * 100 : null,
                    largest,
                    paidOff,
                    estimate,
                    estimate is null ? null : ledger.MonthlyPace(pace),
                    [.. Enumerable.Range(0, ledger.Count)
                        .Where(i => i % DebtChartStride == 0 || i == ledger.Last)
                        .Select(i => new DatedValue(ledger.Dates[i], owed[i]))]);
            })
            .Where(loan => loan.LargestOwed > 0)
            .ToList();

        return new DebtSummary(
            -ledger.Total(ledger.Last, a => a.Group == AccountGroup.Debt),
            loans.Sum(l => l.Paid),
            ledger.Total(ledger.Last, a => a.Kind is AccountKind.Asset or AccountKind.Mortgage),
            loans);
    }

    // When a loan reaches zero at the recent pace. Null when nothing is owed or it is not shrinking.
    private static DateOnly? PayoffEstimate(Ledger ledger, int accountId)
    {
        var owed = -ledger.Balance(ledger.Last, accountId);
        return owed > 0 ? ledger.DateToReach(owed, LoanPace(ledger, accountId)) : null;
    }

    // Measured from the loan's first entry, so taking it out does not count as recent change.
    private static decimal LoanPace(Ledger ledger, int accountId)
    {
        var from = Enumerable.Range(0, ledger.Count).FirstOrDefault(i => ledger.IsTracked(i, accountId));
        return ledger.Pace(i => ledger.Balance(i, accountId), from);
    }
}
