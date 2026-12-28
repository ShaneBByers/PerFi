using PerFi.Application.Services.Insights;
using PerFi.Domain.Entities;
using Xunit;
using static PerFi.Tests.Application.Unit.Insights.Sample;

namespace PerFi.Tests.Application.Unit.Insights;

// Paydays are every other Friday from 2026-01-09; 130,000 a year is 5,000 a paycheck.
public class SavingsCalculatorTests
{
    private const int Retirement = 1, Savings = 2, Hsa = 3;

    private static Sample Basic() => new Sample { Today = Day("2026-02-10") }
        .Account(Retirement, AccountKind.Plan401k).Account(Savings, AccountKind.Savings).Account(Hsa, AccountKind.HSA)
        .Salary("2026-01-01", 130_000)
        .Entry("2026-01-23", (Retirement, 1000))
        .Entry("2026-02-06", (Retirement, 2000))
        .Contribution("2026-01-23", Retirement, 500)
        .Contribution("2026-02-06", Retirement, 500)
        .Contribution("2026-02-06", Retirement, 250, ContributionContributorType.Employer)
        .Contribution("2026-02-06", Retirement, 99, ContributionContributorType.Other)
        .Contribution("2026-02-06", Savings, 1000)
        .Plan(Retirement, "2026-01-01", percent: 10)
        .Plan(Retirement, "2026-01-01", percent: 5, contributor: ContributionContributorType.Employer)
        .Plan(Savings, "2026-01-01", perPayCycle: 100);

    [Fact]
    public void Gross_StartsAtTrackingAndExcludesSavingsAndOther()
    {
        var year = SavingsCalculator.Contributions(Basic().Build(), 2026);

        // Tracking began 2026-01-23, so the 2026-01-09 paycheck is not counted.
        Assert.Equal(10_000, year.SoFar.Gross);
        Assert.Equal(1000, year.SoFar.You);
        Assert.Equal(250, year.SoFar.Employer);
        Assert.Equal(10m, year.SoFar.YourRate);
        Assert.Equal(12.5m, year.SoFar.TotalRate);
        Assert.Equal(1000, year.SavingsAdded);
    }

    [Fact]
    public void FullYear_AddsThePlanForLaterPaydays()
    {
        var year = SavingsCalculator.Contributions(Basic().Build(), 2026);

        // 23 paydays remain after 2026-02-06.
        Assert.True(year.InProgress);
        Assert.Equal(1000 + 23 * 500, year.FullYear.You);
        Assert.Equal(250 + 23 * 250, year.FullYear.Employer);
        Assert.Equal(25 * 5000, year.FullYear.Gross);
    }

    [Fact]
    public void FullYear_KeepsPaydaysSinceTheLastEntry_WithoutCountingThemTwice()
    {
        var sample = Basic();
        sample.Today = Day("2026-02-22");

        // Recorded for the 2026-02-20 payday before its entry, plus a one-off the day after.
        var year = SavingsCalculator.Contributions(
            sample.Contribution("2026-02-20", Retirement, 500).Contribution("2026-02-21", Hsa, 100).Build(), 2026);

        Assert.Equal(1000 + 23 * 500 + 100, year.FullYear.You);
        Assert.Equal(250 + 23 * 250, year.FullYear.Employer);
        Assert.Equal(25 * 5000, year.FullYear.Gross);
    }

    [Fact]
    public void Limits_ReportWhatIsLeftAtThisPace()
    {
        var limit = SavingsCalculator.Contributions(Basic().Build(), 2026).Limits.Single(l => l.Kind == AccountKind.Plan401k);

        Assert.Equal(1000, limit.Used);
        Assert.Equal(24_500, limit.Limit);
        Assert.Equal(24_500 - 12_500, limit.Remaining);
    }

    [Theory]
    [InlineData(AccountKind.Plan401k, 2027, null)]
    [InlineData(AccountKind.IRA, 2027, null)]
    [InlineData(AccountKind.HSA, 2027, 4500)]
    [InlineData(AccountKind.HSA, 2028, null)]
    public void Limits_UnpublishedYearsHaveNone(AccountKind kind, int year, int? expected)
        => Assert.Equal((decimal?)expected, ContributionLimits.For(kind, year));

    [Fact]
    public void PastYear_HasNoProjection()
    {
        var sample = Basic();
        sample.Today = Day("2027-03-01");

        var year = SavingsCalculator.Contributions(sample.Build(), 2026);

        Assert.False(year.InProgress);
        Assert.Equal(year.SoFar.You, year.FullYear.You);
        Assert.Equal([2027, 2026], year.Years);
    }

    [Fact]
    public void Pace_RunsFromRecordedIntoProjected()
    {
        var year = SavingsCalculator.Contributions(Basic().Build(), 2026);

        Assert.Equal(26, year.Pace.Count);
        Assert.Null(year.Pace[0].ThisYear);
        Assert.Equal(500, year.Pace[1].ThisYear);
        Assert.Equal(1250, year.Pace[2].ThisYear);
        Assert.Equal(1250, year.Pace[2].Projected);
        Assert.Equal(1250 + 750, year.Pace[3].Projected);
        Assert.Null(year.Pace[3].ThisYear);
    }

    [Fact]
    public void Plan_TotalsLeaveOutSavingsAndShowPercentAsDollars()
    {
        var plan = SavingsCalculator.Plan(Basic().Build());

        Assert.Equal(13_000, plan.YouPerYear);
        Assert.Equal(6_500, plan.EmployerPerYear);
        Assert.Equal(2_600, plan.SavingsPerYear);
        Assert.Equal(500, plan.Lines.First(l => l.Contributor == ContributionContributorType.Self && l.Kind == AccountKind.Plan401k).PerPaycheck);
    }

    [Fact]
    public void Preview_OnceAYearIsOneLump_AndCountsAgainstTheLimit()
    {
        var row = new AccountContributionPlan(Hsa, ContributionContributorType.Self, Day("2027-01-08"), 0, 0, 1200, 0, 0, 0, 0, 0);

        var preview = SavingsCalculator.Preview(Basic().Build(), row);

        Assert.NotNull(preview);
        Assert.Equal(1200, preview.PerPaycheck);
        Assert.Equal(1200, preview.PerYear);
        Assert.Equal(4500, preview.Limit);
        Assert.Equal(1200, preview.LimitUsed);
    }

    [Fact]
    public void Preview_AppliesYearlyIncreasesFromTheEffectiveDate()
    {
        var sample = Basic().Plan(Hsa, "2025-01-01", perPayCycle: 100, increase: 0);
        var row = new AccountContributionPlan(Hsa, ContributionContributorType.Self, Day("2027-01-08"), 100, 0, 0, 0, 0, 0, 0, 0);

        Assert.Equal(2600, SavingsCalculator.Preview(sample.Build(), row)!.PerYear);
    }
}
