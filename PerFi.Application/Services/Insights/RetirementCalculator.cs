using PerFi.Domain.Entities;
using PerFi.Domain.Entities.Insights;
using PerFi.Domain.Entities.Projections;

namespace PerFi.Application.Services.Insights;

// Reads the existing projection, counting invested account types only.
internal static class RetirementCalculator
{
    private const decimal WithdrawalRate = 0.04m;

    public static RetirementOverview Overview(FinanceData data, IReadOnlyList<ProjectionPeriod> periods)
    {
        if (data.Configuration is not { } configuration)
            return new RetirementOverview(false, 0, 0, 0, 0, null, [], [], []);

        var ledger = new Ledger(data);
        var retirement = configuration.BirthDate.AddYears(configuration.RetirementAge);
        var invested = ledger.Count == 0 ? 0 : ledger.Total(ledger.Last, a => a.IsInvested);

        static ProjectionAmounts Invested(ProjectionPeriod period)
        {
            var groups = period.Groups
                .Where(g => AccountKindMap.IsInvested(Enum.Parse<AccountKind>(g.GroupName)))
                .Select(g => g.AmountsInTodaysDollars)
                .ToList();

            return new ProjectionAmounts(
                groups.Sum(g => g.StartingAmount),
                groups.Sum(g => g.ContributedAmount),
                groups.Sum(g => g.GrowthAmount),
                groups.Sum(g => g.FinalAmount));
        }

        var upToRetirement = periods
            .Where(p => p.PeriodType == ProjectionPeriodType.Quarterly && p.IsProjected && p.PeriodEnd <= retirement)
            .OrderBy(p => p.PeriodEnd)
            .ToList();

        var value = upToRetirement.Count > 0 ? Invested(upToRetirement[^1]).FinalAmount : invested;
        var salary = SalaryInTodaysDollars(data, configuration, retirement);
        var fourPercent = value * WithdrawalRate;

        List<AgePoint> history = [.. Enumerable.Range(0, ledger.Count)
            .Select(i => new AgePoint(FractionalAge(configuration, ledger.Dates[i]), ledger.Dates[i], ledger.Total(i, a => a.IsInvested)))];

        List<AgePoint> projection =
        [
            new AgePoint(FractionalAge(configuration, data.Today), data.Today, invested),
            .. upToRetirement.Select(p => new AgePoint(FractionalAge(configuration, p.PeriodEnd), p.PeriodEnd, Invested(p).FinalAmount))
        ];

        var years = periods
            .Where(p => p.PeriodType == ProjectionPeriodType.Annual && p.PeriodEnd.Year >= data.Today.Year && p.PeriodEnd.Year < retirement.Year)
            .OrderBy(p => p.PeriodEnd)
            .Select(p =>
            {
                var amounts = Invested(p);
                return new RetirementYear(p.UserAgeAtEnd, p.CalendarYear, amounts.ContributedAmount, amounts.GrowthAmount, amounts.FinalAmount);
            })
            .ToList();

        return new RetirementOverview(
            true,
            configuration.RetirementAge,
            value,
            fourPercent,
            salary,
            salary > 0 ? fourPercent / salary * 100 : null,
            history,
            projection,
            years);
    }

    private static decimal SalaryInTodaysDollars(FinanceData data, UserConfiguration configuration, DateOnly date)
    {
        var salary = PaySchedule.SalaryAt(data.Salaries, configuration, date);
        var years = Math.Max(0, date.DayNumber - data.Today.DayNumber) / 365.0;
        var inflation = Math.Pow(1 + (double)configuration.ExpectedAnnualInflationPercentage / 100, years);

        return salary / (decimal)inflation;
    }

    private static decimal FractionalAge(UserConfiguration configuration, DateOnly date)
        => Math.Round((date.DayNumber - configuration.BirthDate.DayNumber) / 365.25m, 2);
}
