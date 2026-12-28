using PerFi.Application.Services.Insights;
using PerFi.Application.Services.Retirement;
using PerFi.Domain.Entities;
using Xunit;
using static PerFi.Tests.Application.Unit.Insights.Sample;

namespace PerFi.Tests.Application.Unit.Insights;

public class RetirementCalculatorTests
{
    private const int Retirement = 1, Home = 2, Brokerage = 3;

    private static Sample Basic() => new Sample { Today = Day("2026-02-10") }
        .Account(Retirement, AccountKind.Plan401k, tax: TaxTreatment.PreTax).Account(Home, AccountKind.Asset)
        .Account(Brokerage, AccountKind.Brokerage, "Untaxed brokerage")
        .Salary("2026-01-01", 130_000)
        .Plan(Retirement, "2026-01-01", perPayCycle: 100)
        .Entry("2026-01-09", (Retirement, 10_000), (Home, 300_000), (Brokerage, 0))
        .Entry("2026-02-06", (Retirement, 11_000), (Home, 300_000), (Brokerage, 0))
        .Spend("2025-03-01", "Rent", -12_000);

    [Fact]
    public void Overview_CountsInvestedAccountsFromTodayToThePlanToAge()
    {
        var overview = RetirementCalculator.Overview(Basic().Build());

        Assert.Equal(55, overview.RetirementAge);
        Assert.Equal(29.66m, overview.History[0].Age);
        Assert.Equal(11_000, overview.Projection[0].Value);
        Assert.Equal(100m, overview.Projection[^1].Age);
        Assert.Equal(overview.Value * 0.04m, overview.Income);
        // The home is left out: it alone would be 300,000.
        Assert.InRange(overview.Value, 11_000, 250_000);
        Assert.Equal(["Untaxed brokerage"], overview.UntaxedAccounts);
        Assert.Equal(12_000, overview.Inputs.Spending);
    }

    [Fact]
    public void WhatIf_StoppingNowRemovesContributions()
    {
        var data = Basic().Build();

        var planned = RetirementCalculator.Overview(data);
        var stopped = RetirementCalculator.Overview(data, new WhatIf(StopAge: 29, StockReturn: 0));

        Assert.All(stopped.Years, year => Assert.Equal(0, year.Added));
        Assert.Equal(11_000, stopped.Value);
        Assert.True(planned.Value > stopped.Value);
        Assert.Equal(55 - 29 + 1, planned.StopInvesting!.Points.Count);
        Assert.Equal(planned.Value, planned.StopInvesting.Points[^1].Value);
    }

    [Fact]
    public void Budget_DefaultsToTheLastYearAndAppliesEditsAndExtraCostsByAge()
    {
        var data = Basic().Spend("2026-01-15", "Travel", -500).Build() with
        {
            CategoryBudgets = [new CategoryBudget(1, 0, null, null)],
            ExtraExpenses = [new ExtraExpense(1, "Health", 9_000, null, 65), new ExtraExpense(2, "Late", 100, 60, null)]
        };

        var budget = RetirementCalculator.Budget(data);
        var spending = BudgetCalculator.SpendingByAge(data);

        Assert.Equal(12_500, budget.Today);
        Assert.Equal(500 + 9_000, budget.Retired);
        Assert.Equal(500 + 100, spending(65));
        Assert.True(budget.Groups.SelectMany(g => g.Lines).Single(l => l.Name == "Rent").IsCustom);
        Assert.Equal(budget.Income!.AfterTax - budget.Retired, budget.Income.Surplus);
    }

    [Fact]
    public void Budget_CountsSocialSecurityThatHasStartedByRetirement()
    {
        var data = Basic().Build();
        data = data with
        {
            Configuration = new UserConfiguration(new DateOnly(1996, 5, 14), PayCycleType.BiWeekly, new DateOnly(2026, 1, 9), 3m, 3m, 65),
            Assumptions = data.Assumptions with { SocialSecurityAnnualAmount = 30_000 }
        };

        var income = RetirementCalculator.Budget(data).Income!;

        Assert.Equal(30_000, income.SocialSecurity);
        Assert.Equal(income.BeforeTax + 30_000 - income.Tax - income.Penalty, income.AfterTax);
    }

    [Fact]
    public void WithoutConfiguration_SaysSo()
    {
        var overview = RetirementCalculator.Overview(new Sample { Configuration = null }.Build());

        Assert.False(overview.HasConfiguration);
        Assert.Empty(overview.Projection);
    }
}
