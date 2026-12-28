using PerFi.Application.Services.Insights;
using PerFi.Application.Services.Retirement;
using PerFi.Domain.Entities;
using Xunit;

namespace PerFi.Tests.Application.Unit.Insights;

public class AllocationCalculatorTests
{
    [Theory]
    [InlineData(80, false)]
    [InlineData(81, true)]
    public void Status_WeighsKnownSharesByBalanceAndFlagsMoreThanFivePointsOff(int iraStocks, bool rebalance)
    {
        var data = new Sample()
            .Account(1, AccountKind.IRA, stocks: iraStocks)
            .Account(2, AccountKind.Brokerage, stocks: iraStocks)
            .Account(3, AccountKind.HSA)
            .Account(4, AccountKind.Checking)
            .Entry("2026-01-09", (1, 2000), (2, 1000), (3, 1000), (4, 500))
            .Build() with { AllocationSteps = [new AllocationStep(20, 75)] };

        var status = AllocationCalculator.Status(data, new Ledger(data));

        Assert.Equal(iraStocks, status.Stocks);
        Assert.Equal(75, status.Plan);
        Assert.Equal(75, status.Coverage);
        Assert.Equal(rebalance, status.Rebalance);
        Assert.Equal(3, status.Accounts.Count);
    }
}
