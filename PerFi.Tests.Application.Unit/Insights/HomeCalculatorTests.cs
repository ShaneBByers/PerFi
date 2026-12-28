using PerFi.Application.Services.Insights;
using PerFi.Domain.Entities;
using PerFi.Domain.Entities.Insights;
using Xunit;

namespace PerFi.Tests.Application.Unit.Insights;

public class HomeCalculatorTests
{
    private const int Retirement = 1, Hysa = 2;

    private static FinanceData Data() => new Sample { Today = Sample.Day("2026-02-10") }
        .Account(Retirement, AccountKind.Plan401k).Account(Hysa, AccountKind.Savings)
        .Salary("2026-01-01", 130_000)
        .Plan(Retirement, "2026-01-01", perPayCycle: 500)
        .Entry("2026-01-23", (Retirement, 1000), (Hysa, 100))
        .Entry("2026-02-06", (Retirement, 2000), (Hysa, 200))
        .Contribution("2026-02-06", Retirement, 500)
        .Contribution("2026-02-06", Hysa, 100)
        .Spend("2026-01-05", "Groceries", -100)
        .Spend("2026-02-05", "Groceries", -150)
        .Build();

    [Fact]
    public void AgreesWithTheOtherScreens()
    {
        var data = Data();
        var home = HomeCalculator.Calculate(data, EntryRange.Default);

        var netWorth = NetWorthCalculator.Summary(data, EntryRange.Default);
        var savings = SavingsCalculator.Contributions(data, null);
        var spending = SpendingCalculator.Summary(data, null);

        Assert.Equal(netWorth.NetWorth, home.NetWorth);
        Assert.Equal(netWorth.Change, home.Change);
        Assert.Equal(savings.FullYear.Total, home.Invested.FullYear);
        Assert.Equal(savings.FullYear.YourRate, home.Invested.YourRate);
        Assert.Equal(spending.Total, home.Spending.Total);
        Assert.Equal(spending.Difference, home.Spending.Difference);
    }

    [Fact]
    public void Update_OffersInvestedContributionsOnly()
    {
        var home = HomeCalculator.Calculate(Data(), EntryRange.Default);

        Assert.Equal(Sample.Day("2026-02-20"), home.Update.Due);
        Assert.Equal(500, home.Update.ToCopy);
    }

    [Fact]
    public void NoData_IsEmptyRatherThanWrong()
    {
        var home = HomeCalculator.Calculate(new Sample { Configuration = null }.Build(), EntryRange.Default);

        Assert.Null(home.Update.LastEntry);
        Assert.Null(home.Update.Due);
        Assert.Null(home.Invested.YourRate);
        Assert.Null(home.Spending.Month);
    }
}
