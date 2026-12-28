using PerFi.Application.Services.Retirement;
using PerFi.Domain.Entities;
using Xunit;

namespace PerFi.Tests.Application.Unit.Retirement;

// 2026 single filer: deduction 16,100; 10% to 12,400; 12% to 50,400; gains 0% to 49,450.
public class FederalTaxTests
{
    [Theory]
    [InlineData(16_100, 0, 0)]
    [InlineData(28_500, 0, 1_240)]
    [InlineData(66_500, 0, 5_800)]
    [InlineData(0, 65_550, 0)]
    [InlineData(0, 75_550, 1_500)]
    public void Tax_UsesBracketsAboveTheDeduction(int ordinary, int gains, int expected)
        => Assert.Equal(expected, FederalTax.Tax(ordinary, gains));

    [Theory]
    [InlineData(10_000, 0)]
    [InlineData(20_000, 2_500)]
    [InlineData(40_000, 17_000)]
    public void SocialSecurity_IsTaxedByProvisionalIncome(int otherIncome, int taxable)
        => Assert.Equal(taxable, FederalTax.TaxableSocialSecurity(otherIncome, 20_000));

    [Fact]
    public void BeforeTax_GrossesUpSoTheSpendingIsLeft()
    {
        var gross = RetirementEngine.BeforeTax(30_000, new PotAmounts(1_000, 0, 0));

        // In the 12% bracket: gross - (0.12 * gross - 2,180) = 30,000.
        Assert.Equal(31_613.64m, Math.Round(gross, 2));
        Assert.Equal(30_000, RetirementEngine.BeforeTax(30_000, new PotAmounts(0, 1_000, 0)));
    }
}

public class RetirementEngineTests
{
    // Born 1 January 1970, so on 1 January 2026 a whole year starts at age 56.
    private static EnginePlan Plan(int stopAge = 58, decimal spending = 0, params AllocationStep[] steps) => new(
        new DateOnly(2026, 1, 1),
        new DateOnly(1970, 1, 1),
        RetirementAge: 58,
        PlanToAge: 60,
        stopAge,
        StockReturnPercentage: 10,
        BondReturnPercentage: 0,
        steps,
        SocialSecurityAnnualAmount: 0,
        SocialSecurityStartAge: 62,
        WithdrawalRatePercentage: 4,
        new PotAmounts(1_000, 0, 0),
        (_, _) => new PotAmounts(100, 0, 0),
        _ => spending);

    [Fact]
    public void Run_GrowsThenAddsUntilRetiring_ThenWithdrawsTheRate()
    {
        var result = RetirementEngine.Run(Plan());

        Assert.Equal([56, 57, 58, 59], result.Years.Select(y => y.Age));
        Assert.Equal([1_200m, 1_420m, 1_505.2m, 1_598.92m], result.Years.Select(y => Math.Round(y.Balance, 2)));
        Assert.Equal(1_420, result.AtRetirement.Total);
        Assert.Equal(56.8m, result.Years[2].Withdrawn);
    }

    [Fact]
    public void Run_StopsContributingAtTheStopAge()
        => Assert.Equal(1_320, RetirementEngine.Run(Plan(stopAge: 57)).AtRetirement.Total);

    [Fact]
    public void Run_BlendsReturnsByTheAllocationStepInEffect()
    {
        var result = RetirementEngine.Run(Plan(steps: [new AllocationStep(50, 100), new AllocationStep(57, 50)]));

        Assert.Equal(1_360, result.AtRetirement.Total);
    }

    [Fact]
    public void Run_ReportsAShortfallWhenTheMoneyRunsOut()
    {
        var result = RetirementEngine.Run(Plan(spending: 1_000));

        Assert.Equal(0, result.Years[2].Short);
        // 1,420 grows to 1,562, leaving 562 after the first year; that grows to 618.20.
        Assert.Equal(381.8m, Math.Round(result.Years[3].Short, 2));
        Assert.Equal(0, result.Years[3].Balance);
    }
}
