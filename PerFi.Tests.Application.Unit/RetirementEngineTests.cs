using PerFi.Application.Services.Insights;
using PerFi.Application.Services.Retirement;
using PerFi.Domain.Entities;
using PerFi.Tests.Application.Unit.Insights;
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
        => Assert.Equal(expected, FederalTax.Tax(ordinary, gains), 2);

    // Joint: deduction 32,200, 10% to 24,800. From 65 the deduction grows by 2,050 single or 1,650 joint.
    [Theory]
    [InlineData(57_000, FilingStatus.MarriedFilingJointly, false, 2_480)]
    [InlineData(18_150, FilingStatus.Single, true, 0)]
    [InlineData(34_850, FilingStatus.MarriedFilingJointly, true, 100)]
    public void Tax_FollowsFilingStatusAndAge(int ordinary, FilingStatus status, bool senior, int expected)
        => Assert.Equal(expected, FederalTax.Tax(ordinary, 0, 0, status, senior), 2);

    [Theory]
    [InlineData(10_000, 0)]
    [InlineData(20_000, 2_500)]
    [InlineData(40_000, 17_000)]
    public void SocialSecurity_IsTaxedByProvisionalIncome(int otherIncome, int taxable)
        => Assert.Equal(taxable, FederalTax.TaxableSocialSecurity(otherIncome, 20_000), 2);
}

public class RetirementEngineTests
{
    // Born 1 January 1970, so on 1 January 2026 a whole year starts at age 56.
    private static EnginePlan Plan(int stopAge = 58, double spending = 0, params AllocationStep[] steps) => new(
        new DateOnly(2026, 1, 1),
        new DateOnly(1970, 1, 1),
        RetirementAge: 58,
        PlanToAge: 60,
        stopAge,
        steps,
        RetirementAssumptions.Default with { StockReturnPercentage = 10, BondReturnPercentage = 0 },
        new Pots { Current401k = 1_000 },
        (_, _) => new Additions(100, 0, 0, 0, 0, 0),
        _ => spending);

    [Fact]
    public void Run_GrowsThenAddsUntilRetiring_ThenWithdrawsTheRate()
    {
        var result = RetirementEngine.Run(Plan());

        Assert.Equal([56, 57, 58, 59], result.Years.Select(y => y.Age));
        Assert.Equal([1_200, 1_420, 1_505.2, 1_598.92], result.Years.Select(y => Math.Round(y.Balance, 2)));
        Assert.Equal(1_420, result.AtRetirement.Total, 2);
        Assert.Equal(56.8, result.Years[2].Withdrawn, 2);
    }

    [Fact]
    public void Run_StopsContributingAtTheStopAge()
        => Assert.Equal(1_320, RetirementEngine.Run(Plan(stopAge: 57)).AtRetirement.Total, 2);

    [Fact]
    public void Run_BlendsReturnsByTheAllocationStepInEffect()
    {
        var result = RetirementEngine.Run(Plan(steps: [new AllocationStep(50, 100), new AllocationStep(57, 50)]));

        Assert.Equal(1_360, result.AtRetirement.Total, 2);
    }

    [Fact]
    public void Run_ReportsAShortfallWhenTheMoneyRunsOut()
    {
        var result = RetirementEngine.Run(Plan(spending: 1_000));

        Assert.Equal(0, result.Years[2].Short, 2);
        // 1,420 grows to 1,562, leaving 562 after the first year; that grows to 618.20.
        Assert.Equal(381.8, result.Years[3].Short, 2);
        Assert.Equal(0, result.Years[3].Balance, 2);
    }
}

public class WithdrawalTests
{
    private static readonly RetirementAssumptions Rules = RetirementAssumptions.Default;

    private static EnginePlan Plan(int retireAge, RetirementAssumptions? rules = null, int birthYear = 1970) => new(
        new DateOnly(2026, 1, 1), new DateOnly(birthYear, 1, 1), retireAge, 90, retireAge, [],
        rules ?? Rules, new Pots(), (_, _) => default, _ => 0);

    private static Flows Take(Pots pots, int age, double spending, int retireAge = 55, RetirementAssumptions? rules = null)
        => Withdrawals.Take(Plan(retireAge, rules), pots, age, spending, 0, 1, convert: true);

    [Fact]
    public void EarlyPreTaxMoney_PaysTheTenPercentPenalty()
    {
        var flows = Take(new Pots { PreTax = 100_000 }, age: 50, spending: 30_000, retireAge: 50);

        // gross - (0.12 gross - 2,180) - 0.1 gross = 30,000
        Assert.Equal(35_666.67, flows.PreTax, 1);
        Assert.Equal(3_566.67, flows.Penalty, 1);
    }

    [Fact]
    public void RuleOf55_OpensTheCurrent401kWithoutPenalty()
    {
        var flows = Take(new Pots { Current401k = 100_000 }, age: 55, spending: 30_000);

        Assert.Equal(31_613.64, flows.PreTax, 2);
        Assert.Equal(0, flows.Penalty);
    }

    [Fact]
    public void BeforeFiftyNineAndAHalf_PenaltyFreeMoneyGoesFirst()
    {
        var pots = new Pots { Taxable = 10_000, TaxableBasis = 10_000, Roth = 20_000, RothContributions = 10_000, PreTax = 100_000 };

        var flows = Take(pots, age: 57, spending: 20_000, retireAge: 50);

        Assert.Equal((10_000, 10_000, 0, 0), (flows.Taxable, flows.Roth, flows.PreTax, flows.Penalty));
        Assert.Equal(10_000, pots.Roth);
    }

    // In the 22% bracket before-tax first: 0.78 gross + 8,830 = 80,000.
    [Theory]
    [InlineData(WithdrawalOrder.TaxableFirst, 0, 80_000)]
    [InlineData(WithdrawalOrder.PreTaxFirst, 91_243.59, 0)]
    [InlineData(WithdrawalOrder.FillBracket, 66_500, 19_300)]
    public void Order_DecidesWhichMoneyIsUsed(WithdrawalOrder order, double preTax, double taxable)
    {
        var pots = new Pots { PreTax = 200_000, Taxable = 200_000, TaxableBasis = 200_000 };

        var flows = Take(pots, age: 62, spending: 80_000, rules: Rules with { WithdrawalOrder = order });

        Assert.Equal(preTax, flows.PreTax, 1);
        Assert.Equal(taxable, flows.Taxable, 1);
    }

    [Fact]
    public void ProportionalOrder_TakesBySize()
    {
        var pots = new Pots { PreTax = 100_000, Taxable = 300_000, TaxableBasis = 300_000 };

        var flows = Take(pots, age: 62, spending: 20_000, rules: Rules with { WithdrawalOrder = WithdrawalOrder.Proportional });

        Assert.Equal(flows.PreTax * 3, flows.Taxable, 2);
        Assert.Equal(20_000, flows.Withdrawn - flows.Tax, 2);
    }

    [Fact]
    public void Conversion_FillsTheBracketAndCanBeReachedAfterFiveYears()
    {
        var rules = Rules with { WithdrawalOrder = WithdrawalOrder.TaxableFirst, RothConversionMode = RothConversionMode.FillBracket };
        var pots = new Pots { PreTax = 500_000, Taxable = 200_000, TaxableBasis = 200_000 };

        var flows = Take(pots, age: 56, spending: 20_000, rules: rules);

        Assert.Equal(66_500, flows.Converted, 2);
        Assert.Equal(25_800, flows.Taxable, 2);
        Assert.Equal((56, 66_500), (pots.Conversions.Single().Age, Math.Round(pots.Conversions.Single().Amount)));
    }

    [Fact]
    public void Conversion_LeavesTheRuleOf55MoneyInThe401kBefore59()
    {
        var rules = Rules with { RothConversionMode = RothConversionMode.FillBracket };
        var pots = new Pots { Current401k = 250_000 };

        var flows = Take(pots, age: 56, spending: 30_000, rules: rules);

        Assert.Equal(0, flows.Converted);
        Assert.Empty(pots.Conversions);
    }

    [Theory]
    [InlineData(55, 555.56)]
    [InlineData(50, 0)]
    public void ConvertedMoney_IsPenalizedForFiveYears(int convertedAt, double penalty)
    {
        var pots = new Pots { Roth = 10_000 };
        pots.Conversions.Add((convertedAt, 10_000));

        var flows = Take(pots, age: 57, spending: 5_000, retireAge: 50);

        Assert.Equal(penalty, flows.Penalty, 2);
    }

    [Fact]
    public void RequiredDistribution_ComesOutAndTheExtraIsInvestedAgain()
    {
        var pots = new Pots { PreTax = 265_000 };

        var flows = Withdrawals.Take(Plan(65, birthYear: 1950), pots, 73, 1_000, 0, 1, convert: false);

        Assert.Equal(10_000, flows.PreTax, 2);
        Assert.Equal(9_000, flows.Surplus, 2);
        Assert.Equal((9_000, 9_000), (pots.Taxable, pots.TaxableBasis));
    }

    [Fact]
    public void Hsa_PaysMedicalCostsFirstWithoutTax()
    {
        var pots = new Pots { Hsa = 10_000, Taxable = 10_000, TaxableBasis = 5_000 };

        var flows = Take(pots, age: 62, spending: 8_000, rules: Rules with { YearlyMedicalAmount = 3_000 });

        Assert.Equal((3_000, 5_000, 0), (flows.Hsa, flows.Taxable, flows.Tax));
        Assert.Equal(2_500, pots.TaxableBasis, 2);
    }
}

public class BasisCalculatorTests
{
    [Theory]
    [InlineData(20_000, 7_000)]
    [InlineData(5_000, 5_000)]
    public void Estimate_IsAShareOfTheFirstBalancePlusYourContributions(int latest, int expected)
    {
        var data = new Sample()
            .Account(1, AccountKind.IRA, tax: TaxTreatment.Roth)
            .Entry("2026-01-09", (1, 10_000))
            .Entry("2026-01-23", (1, latest))
            .Contribution("2026-01-23", 1, 1_000)
            .Contribution("2026-01-23", 1, 500, ContributionContributorType.Employer)
            .Build();

        Assert.Equal(expected, BasisCalculator.Estimate(data, new Ledger(data), TaxTreatment.Roth));
    }
}
