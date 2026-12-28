using PerFi.Application.Services.Insights;
using PerFi.Application.Services.Retirement;
using PerFi.Domain.Entities;
using PerFi.Domain.Entities.Insights;
using Xunit;
using static PerFi.Tests.Application.Unit.Insights.Sample;

namespace PerFi.Tests.Application.Unit.Insights;

public class SimulationCalculatorTests
{
    private static FinanceData Data(decimal balance, decimal spending) => new Sample { Today = Day("2026-02-10") }
        .Account(1, AccountKind.Brokerage, tax: TaxTreatment.Taxable)
        .Entry("2026-02-06", (1, balance))
        .Spend("2025-03-01", "Rent", -spending)
        .Build();

    private static SimulationResult Run(FinanceData data, SimulationRequest request)
        => SimulationCalculator.Run(data, request, request.ApplyTo(data.Assumptions));

    [Fact]
    public void WithoutVolatility_EveryRunMatchesTheSteadyProjection()
    {
        var data = Data(1_000_000, 30_000);

        var result = Run(data, new SimulationRequest(100, StockVolatility: 0, BondVolatility: 0));
        var steady = RetirementCalculator.Overview(data);

        Assert.Equal(steady.Projection[^1].Value, result.Ending50, 0);
        Assert.Equal((result.Ending50, result.Ending50), (result.Ending10, result.Ending90));
        Assert.Equal(100, result.SuccessRate);
    }

    [Theory]
    [InlineData(20_000_000, 40_000, 100)]
    [InlineData(1_000, 40_000, 0)]
    public void SuccessRate_IsTheShareOfRunsThatNeverRunShort(int balance, int spending, int success)
    {
        var result = Run(Data(balance, spending), new SimulationRequest(100));

        Assert.Equal(success, result.SuccessRate);
        Assert.Equal(4, result.Orders.Count);
    }

    [Fact]
    public void SameInputs_GiveTheSameAnswer_AndACrashLowersIt()
    {
        var data = Data(600_000, 30_000);
        var request = new SimulationRequest(200);

        var first = Run(data, request);
        var again = Run(data, request);
        var crash = Run(data, request with { CrashPercentage = 30 });

        Assert.Equal((first.SuccessRate, first.Ending10, first.Ending90), (again.SuccessRate, again.Ending10, again.Ending90));
        Assert.True(crash.Ending50 < first.Ending50);
        Assert.True(crash.SuccessRate <= first.SuccessRate);
        Assert.True(first.Ending10 < first.Ending50 && first.Ending50 < first.Ending90);
        Assert.Equal([10, 50, 90], first.Examples.Select(e => e.Percentile));
    }
}
