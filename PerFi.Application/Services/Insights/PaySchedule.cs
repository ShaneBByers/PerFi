using PerFi.Application.Services.Projection;
using PerFi.Domain.Entities;

namespace PerFi.Application.Services.Insights;

// Paydays, gross pay and plan amounts. The projection and the screens share these so they agree.
internal static class PaySchedule
{
    public static IReadOnlyList<DateOnly> PayDates(UserConfiguration configuration, DateOnly from, DateOnly through)
        => PayDateSequenceGenerator.GeneratePayDates(configuration.PayCycleType, configuration.ReferencePayDate, from, through);

    public static int CyclesPerYear(UserConfiguration configuration)
        => PayDateSequenceGenerator.AnnualPayCycleCount(configuration.PayCycleType);

    public static DateOnly NextPayDate(UserConfiguration configuration, DateOnly after)
        => PayDates(configuration, after.AddDays(1), after.AddDays(62))[0];

    // Each recorded regular paycheck stands for the payday nearest to it, within half a pay cycle.
    public static Dictionary<DateOnly, decimal> RecordedGross(
        IEnumerable<Paycheck> paychecks,
        IReadOnlyList<DateOnly> payDates,
        UserConfiguration configuration)
    {
        var reach = 365 / CyclesPerYear(configuration) / 2;
        var recorded = new Dictionary<DateOnly, decimal>();

        foreach (var paycheck in paychecks.Where(p => p.Type == PaycheckType.Regular))
        {
            var nearest = payDates
                .Where(date => Math.Abs(date.DayNumber - paycheck.PayDate.DayNumber) <= reach)
                .OrderBy(date => Math.Abs(date.DayNumber - paycheck.PayDate.DayNumber))
                .Select(date => (DateOnly?)date)
                .FirstOrDefault();

            if (nearest is { } payDate)
                recorded[payDate] = recorded.GetValueOrDefault(payDate) + paycheck.GrossAmount;
        }

        return recorded;
    }

    public static decimal SalaryAt(IReadOnlyList<SalaryProgression> salaries, UserConfiguration configuration, DateOnly date)
        => SalaryLookup.GetSalaryAt(salaries, configuration.ExpectedAnnualSalaryRaisePercentage, date);

    public static decimal Gross(IReadOnlyList<SalaryProgression> salaries, UserConfiguration configuration, IEnumerable<DateOnly> payDates)
        => payDates.Sum(date => SalaryAt(salaries, configuration, date)) / CyclesPerYear(configuration);

    public static bool IsFirstPayDateOfYear(UserConfiguration configuration, DateOnly payDate)
    {
        var dates = PayDates(configuration, new DateOnly(payDate.Year, 1, 1), payDate);
        return dates.Count > 0 && dates.Min() == payDate;
    }

    // rows belong to one account and contributor.
    public static decimal PlanAmount(
        IReadOnlyList<AccountContributionPlan> rows,
        IReadOnlyList<SalaryProgression> salaries,
        UserConfiguration configuration,
        DateOnly payDate)
    {
        var salary = SalaryAt(salaries, configuration, payDate);

        return ContributionPlanCalculator.CalculateContribution(
            AccountContributionPlanLookup.FindApplicable(rows, payDate),
            payDate,
            IsFirstPayDateOfYear(configuration, payDate),
            salary / CyclesPerYear(configuration),
            salary);
    }
}
