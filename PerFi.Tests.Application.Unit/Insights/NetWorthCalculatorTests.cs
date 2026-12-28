using PerFi.Application.Services.Insights;
using PerFi.Domain.Entities;
using PerFi.Domain.Entities.Insights;
using Xunit;
using static PerFi.Tests.Application.Unit.Insights.Sample;

namespace PerFi.Tests.Application.Unit.Insights;

public class NetWorthCalculatorTests
{
    private const int Retirement = 1, Mortgage = 2, Ira = 3;

    private static FinanceData Data() => new Sample()
        .Account(Retirement, AccountKind.Plan401k, "Work 401k").Account(Mortgage, AccountKind.Mortgage).Account(Ira, AccountKind.IRA)
        .Entry("2026-01-09", (Retirement, 40_000), (Mortgage, -100_000), (Ira, 0))
        .Entry("2026-01-23", (Retirement, 60_000), (Ira, 500))
        .Entry("2026-02-06", (Retirement, 61_000), (Mortgage, -99_000))
        .Contribution("2026-01-23", Ira, 500)
        .Build();

    private static EntryRange Range(string text)
    {
        Assert.True(EntryRange.TryParse(text, out var range));
        return range;
    }

    [Fact]
    public void Summary_GroupsAccountsAndComparesAgainstTheBaseline()
    {
        var summary = NetWorthCalculator.Summary(Data(), Range("1"));

        Assert.Equal(-37_500, summary.NetWorth);
        Assert.Equal(Day("2026-01-23"), summary.BaselineDate);
        Assert.Equal([AccountGroup.Retirement, AccountGroup.Debt], summary.Groups.Select(g => g.Group));
        var retirement = summary.Groups[0];
        Assert.Equal(61_500, retirement.Now);
        Assert.Equal(60_500, retirement.Then);
        Assert.Equal(3, retirement.Values.Count);
    }

    [Fact]
    public void Investments_ListsEachKindWithItsOwnBreakdown()
    {
        var summary = NetWorthCalculator.Investments(Data(), Range("all"));

        Assert.Equal(61_500, summary.Invested);
        Assert.Equal([AccountKind.Plan401k, AccountKind.IRA], summary.Kinds.Select(k => k.Kind));
        Assert.Equal(500, summary.Kinds[1].Change.You);
        Assert.Equal(0, summary.Kinds[1].Change.Market);
        Assert.Equal(21_000, summary.Kinds[0].Change.Market);
        Assert.Equal(2, summary.Steps.Count);
    }

    [Fact]
    public void History_MarksCarriedBalancesAsNotRecorded()
    {
        var history = NetWorthCalculator.History(Data(), Range("all"));

        var mortgage = history.Groups.Single(g => g.Group == AccountGroup.Debt).Accounts.Single();
        Assert.Equal([-100_000m, -100_000m, -99_000m], mortgage.Values);
        Assert.Equal([true, false, true], mortgage.Recorded);
        Assert.Equal([0m, 0m, 1_000m], mortgage.Changes);
        Assert.Equal(1, mortgage.Percent);
        Assert.Equal([1, 2, 3], history.Entries.Select(e => e.Id));
    }

    [Fact]
    public void Milestones_ReportLevelsPassedAndEstimateTheNext()
    {
        var data = new Sample()
            .Account(Retirement, AccountKind.Plan401k)
            .Entry("2026-01-09", (Retirement, 20_000))
            .Entry("2026-01-23", (Retirement, 30_000))
            .Entry("2026-02-06", (Retirement, 40_000))
            .Build();

        var levels = Milestones.Levels(new Ledger(data), data.Configuration, GoalMeasure.AllInvestments);

        Assert.Collection(levels,
            first => { Assert.Equal(25_000, first.Level); Assert.Equal(Day("2026-01-23"), first.Date); Assert.Equal(29, first.Age); Assert.False(first.IsEstimate); },
            next => { Assert.Equal(50_000, next.Level); Assert.Equal(Day("2026-02-20"), next.Date); Assert.True(next.IsEstimate); });
    }

    [Fact]
    public void Milestones_WhenFalling_HaveNoEstimate()
    {
        var data = new Sample().Account(Retirement, AccountKind.Plan401k)
            .Entry("2026-01-09", (Retirement, 40_000))
            .Entry("2026-01-23", (Retirement, 30_000))
            .Build();

        Assert.Empty(Milestones.Levels(new Ledger(data), data.Configuration, GoalMeasure.AllInvestments));
    }

    [Fact]
    public void NoData_ProducesEmptySummaries()
    {
        var data = new Sample().Build();

        Assert.Null(NetWorthCalculator.Summary(data, Range("1")).LatestDate);
        Assert.Empty(NetWorthCalculator.Investments(data, Range("ytd")).Steps);
        Assert.Empty(NetWorthCalculator.History(data, Range("all")).Entries);
    }
}
