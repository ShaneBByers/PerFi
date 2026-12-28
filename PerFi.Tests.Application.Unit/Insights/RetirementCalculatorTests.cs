using PerFi.Application.Services.Insights;
using PerFi.Application.Services.Projection;
using PerFi.Domain.Entities;
using PerFi.Domain.Entities.Insights;
using Xunit;
using static PerFi.Tests.Application.Unit.Insights.Sample;

namespace PerFi.Tests.Application.Unit.Insights;

public class RetirementCalculatorTests
{
    private const int Retirement = 1, Home = 2;

    private static FinanceData Data() => new Sample { Today = Day("2026-02-10") }
        .Account(Retirement, AccountKind.Plan401k).Account(Home, AccountKind.Asset)
        .Salary("2026-01-01", 130_000)
        .Plan(Retirement, "2026-01-01", perPayCycle: 100)
        .Entry("2026-01-09", (Retirement, 10_000), (Home, 300_000))
        .Entry("2026-02-06", (Retirement, 11_000), (Home, 300_000))
        .Build();

    private static RetirementOverview Calculate(FinanceData data)
    {
        var periods = NetWorthProjectionCalculator.Calculate(
            data.Accounts, data.Snapshots, data.Contributions, data.Plans, data.Configuration!, data.Salaries, data.Today);
        return RetirementCalculator.Overview(data, periods);
    }

    [Fact]
    public void Value_CountsInvestedAccountsUpToTheRetirementDate()
    {
        var data = Data();

        var overview = Calculate(data);

        Assert.Equal(55, overview.RetirementAge);
        var last = overview.Projection[^1];
        Assert.Equal(Day("2051-03-31"), last.Date);
        Assert.Equal(overview.Value, last.Value);
        // The home is left out: it alone would be 300,000.
        Assert.InRange(overview.Value, 11_000, 200_000);
        Assert.Equal(overview.Value * 0.04m, overview.FourPercent);
    }

    [Fact]
    public void Ages_RunFromHistoryIntoTheProjection_AndYearsStopBeforeRetiring()
    {
        var overview = Calculate(Data());

        Assert.Equal(29.66m, overview.History[0].Age);
        Assert.Equal(2026, overview.Years[0].Year);
        Assert.Equal(2050, overview.Years[^1].Year);
    }

    [Fact]
    public void WithoutConfiguration_SaysSo()
    {
        var overview = RetirementCalculator.Overview(new Sample { Configuration = null }.Build(), []);

        Assert.False(overview.HasConfiguration);
        Assert.Empty(overview.Projection);
    }
}
