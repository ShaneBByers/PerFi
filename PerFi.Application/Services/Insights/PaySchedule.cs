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
