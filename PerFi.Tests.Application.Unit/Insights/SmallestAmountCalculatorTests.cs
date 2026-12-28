using PerFi.Application.Services.Insights;
using PerFi.Application.Services.Retirement;
using PerFi.Domain.Entities;
using Xunit;
using static PerFi.Tests.Application.Unit.Insights.Sample;

namespace PerFi.Tests.Application.Unit.Insights;

public class SmallestAmountCalculatorTests
{
    private const int Retirement = 1;

    // With no growth, the value at retirement is today's balance plus what goes in.
    private static FinanceData Data(decimal balance) => new Sample { Today = Day("2026-02-10") }
        .Account(Retirement, AccountKind.Plan401k, tax: TaxTreatment.PreTax)
        .Salary("2026-01-01", 100_000)
        .Plan(Retirement, "2026-01-01", perPayCycle: 500)
        .Entry("2026-02-06", (Retirement, balance))
        .Build() with
    {
        Assumptions = RetirementAssumptions.Default with
        {
            StockReturnPercentage = 0,
            FullMatchPercentage = 5,
            WithdrawalRatePercentage = 4
        }
    };

    [Fact]
    public void Find_ReturnsTheLeastThatReachesTheSalaryTargetAndNeverBelowTheMatch()
    {
        var data = Data(0);

        var smallest = SmallestAmountCalculator.Find(data, null)!;
        var model = new RetirementModel(data, data.Configuration!);
        var plan = model.Plan(data.Assumptions, 55, 55);
        double ValueWith(decimal yearly) => RetirementEngine.Run(plan with { Contributions = model.OwnAmount(29, (double)yearly) })
            .AtRetirement.Total;

        var amount = smallest.Salary!.YearlyAmount!.Value;
        var need = (double)smallest.Salary.Need;
        Assert.True(ValueWith(amount) >= need);
        Assert.True(ValueWith(amount - 200) < need);

        var rich = SmallestAmountCalculator.Find(Data(5_000_000), null)!;
        Assert.Equal(rich.MatchAmount, rich.Salary!.YearlyAmount);
        Assert.True(rich.MatchAmount > 0);
    }
}
