using PerFi.Application.Services.Insights;
using PerFi.Domain.Entities;
using PerFi.Domain.Entities.Insights;
using Xunit;
using static PerFi.Tests.Application.Unit.Insights.Sample;

namespace PerFi.Tests.Application.Unit.Insights;

public class PaycheckTests
{
    private const int Trad = 1, Roth = 2, Ira = 3;

    private static Sample Accounts() => new Sample { Today = Day("2026-02-10") }
        .Account(Trad, AccountKind.Plan401k, tax: TaxTreatment.PreTax)
        .Account(Roth, AccountKind.Plan401k, tax: TaxTreatment.Roth)
        .Account(Ira, AccountKind.IRA)
        .Salary("2026-01-01", 130_000);

    [Fact]
    public void Breakdown_SplitsGrossAndCountsOtherContributionsFromTakeHome()
    {
        var data = Accounts()
            .Paycheck("2026-01-09", 5_000, tax: 900, payroll: [(Trad, 400), (Roth, 100), (Ira, 200)])
            .Build();

        var total = PaycheckCalculator.Year(data, 2026).Total;

        Assert.Equal(400, total.PreTax);
        Assert.Equal(100, total.Roth);
        Assert.Equal(3_600, total.TakeHome);
        Assert.Equal(200, total.Invested);
        Assert.Equal(18, PaycheckCalculator.Year(data, 2026).TaxRate);
    }

    [Fact]
    public void SavingsRate_UsesRecordedGrossAndBonusOverTheSalaryEstimate()
    {
        // Salary pays 5,000 a payday. The first payday is recorded at 6,000 and a bonus adds 9,000.
        var data = Accounts()
            .Entry("2026-01-23", (Trad, 1_000))
            .Paycheck("2026-01-09", 6_000, payroll: [(Trad, 500)])
            .Paycheck("2026-01-20", 9_000, PaycheckType.Bonus)
            .Build();

        var soFar = SavingsCalculator.Totals(data, 2026).SoFar;

        Assert.Equal(20_000, soFar.Gross);
        Assert.Equal(2.5m, soFar.YourRate);
    }

    [Fact]
    public void UpdateForm_CopiesTheLastRegularPaycheckAndNeverTheBonus()
    {
        var data = Accounts()
            .Entry("2026-01-09", (Trad, 1_000))
            .Paycheck("2026-01-09", 5_000, tax: 900, payroll: [(Trad, 400)])
            .Contribution("2026-01-09", Ira, 200)
            .Paycheck("2026-01-09", 9_000, PaycheckType.Bonus, payroll: [(Roth, 2_000)])
            .Build();

        var form = UpdateFormCalculator.Calculate(data, Day("2026-01-23"), DraftSource.LastEntry);

        var pay = Assert.Single(form.Paychecks);
        Assert.Equal(Day("2026-01-23"), pay.PayDate);
        Assert.Equal(5_000, pay.GrossAmount);
        Assert.Equal(900, Assert.Single(pay.Deductions).Amount);
        Assert.Equal([(Trad, true), (Ira, false)], form.Draft.OrderBy(d => d.AccountId).Select(d => (d.AccountId, d.FromPaycheck)));
    }

    [Fact]
    public void UpdateForm_SkipsAPaydayThatAlreadyHasAPaycheck()
    {
        var data = Accounts()
            .Entry("2026-01-09", (Trad, 1_000))
            .Paycheck("2026-01-22", 5_000)
            .Build();

        var form = UpdateFormCalculator.Calculate(data, Day("2026-01-23"), DraftSource.LastEntry);

        Assert.Empty(form.Paychecks);
        Assert.Equal(5_000, Assert.Single(form.RecordedPaychecks).GrossAmount);
    }
}
