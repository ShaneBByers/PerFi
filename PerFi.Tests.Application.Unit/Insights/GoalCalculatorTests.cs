using PerFi.Application.Services.Insights;
using PerFi.Domain.Entities;
using Xunit;
using static PerFi.Tests.Application.Unit.Insights.Sample;

namespace PerFi.Tests.Application.Unit.Insights;

public class GoalCalculatorTests
{
    private const int Retirement = 1, Brokerage = 2;

    // Retirement money grows 100 every two weeks.
    private static FinanceData Data(params Goal[] goals) => new Sample()
        .Account(Retirement, AccountKind.IRA).Account(Brokerage, AccountKind.Brokerage)
        .Entry("2026-01-09", (Retirement, 1000), (Brokerage, 500))
        .Entry("2026-01-23", (Retirement, 1100), (Brokerage, 500))
        .Build() with { Goals = goals };

    [Fact]
    public void Progress_EstimatesAtPaceAndComparesWithTheTargetDate()
    {
        var data = Data(
            new Goal("Soon", GoalMeasure.RetirementAccounts, 1300, Day("2026-02-20")),
            new Goal("Late", GoalMeasure.RetirementAccounts, 1300, Day("2026-02-19")),
            new Goal("Open", GoalMeasure.AllInvestments, 1500, null));

        var progress = GoalCalculator.Progress(data, new Ledger(data));

        Assert.Equal(Day("2026-02-20"), progress[0].Estimate);
        Assert.True(progress[0].OnTrack);
        Assert.False(progress[1].OnTrack);
        Assert.Equal(1600, progress[2].Current);
        Assert.True(progress[2].Reached);
        Assert.Null(progress[2].Estimate);
        Assert.Null(progress[2].OnTrack);
    }
}
