using PerFi.Application.Services.Insights;
using Xunit;
using static PerFi.Tests.Application.Unit.Insights.Sample;

namespace PerFi.Tests.Application.Unit.Insights;

public class SpendingCalculatorTests
{
    private static FinanceData Data() => new Sample()
        .Spend("2026-09-05", "Groceries", -300)
        .Spend("2026-10-05", "Groceries", -600)
        .Spend("2026-10-09", "Travel", -90, "Lifestyle")
        .Spend("2026-11-05", "Groceries", -200)
        .Spend("2026-11-06", "Paycheck", 4000, "Income")
        .Spend("2026-11-07", "Groceries", -100)
        .Build();

    [Fact]
    public void Usual_AveragesOnlyMonthsSinceTheFirstOne_AndIncomeIsLeftOut()
    {
        var summary = SpendingCalculator.Summary(Data(), null);

        Assert.Equal(Day("2026-11-01"), summary.Month);
        Assert.Equal([Day("2026-11-01"), Day("2026-10-01"), Day("2026-09-01")], summary.Months);
        Assert.Equal(300, summary.Total);
        // September 300 and October 690.
        Assert.Equal(495, summary.Usual);
        Assert.Equal(-195, summary.Difference);
        Assert.DoesNotContain(summary.Groups, g => g.Name == "Income");
    }

    [Fact]
    public void QuietCategory_StaysWhileItHasAUsualAmount()
    {
        var summary = SpendingCalculator.Summary(Data(), null);

        var travel = summary.Groups.Single(g => g.Name == "Lifestyle").Categories.Single();
        Assert.Equal(0, travel.Summary.Amount);
        Assert.Equal(45, travel.Summary.Usual);
        Assert.Equal([0m, 90m, 0m], travel.Summary.Recent.Select(r => r.Value));
    }

    [Fact]
    public void FirstMonth_HasNoUsual()
    {
        var summary = SpendingCalculator.Summary(Data(), Day("2026-09-15"));

        Assert.Equal(300, summary.Total);
        Assert.Null(summary.Usual);
        Assert.Empty(SpendingCalculator.Movers(summary, 3));
    }

    [Fact]
    public void Movers_AreTheLargestDifferences()
    {
        var movers = SpendingCalculator.Movers(SpendingCalculator.Summary(Data(), null), 3);

        Assert.Equal(["Groceries", "Travel"], movers.Select(m => m.Name));
        Assert.Equal(-150, movers[0].Difference);
    }

    [Fact]
    public void NoSpending_IsEmpty()
    {
        var summary = SpendingCalculator.Summary(new Sample().Build(), null);

        Assert.Null(summary.Month);
        Assert.Empty(summary.Groups);
    }
}
