using PerFi.Application.Services.Insights;
using PerFi.Domain.Entities;
using PerFi.Domain.Entities.Insights;
using Xunit;
using static PerFi.Tests.Application.Unit.Insights.Sample;

namespace PerFi.Tests.Application.Unit.Insights;

// Paydays are every other Friday from 2026-01-09.
public class UpdateFormCalculatorTests
{
    private const int Retirement = 1, Loan = 2, Hysa = 3;

    private static Sample Basic() => new Sample()
        .Account(Retirement, AccountKind.Plan401k).Account(Loan, AccountKind.Loan).Account(Hysa, AccountKind.Savings)
        .Salary("2026-01-01", 130000)
        .Plan(Retirement, "2026-01-01", perPayCycle: 100)
        .Plan(Hysa, "2026-01-01", perPayCycle: 50)
        .Entry("2026-01-09", (Retirement, 1000), (Loan, -500), (Hysa, 10))
        .Entry("2026-01-23", (Retirement, 1100), (Loan, -400), (Hysa, 60))
        .Contribution("2026-01-09", Retirement, 90)
        .Contribution("2026-01-23", Retirement, 90)
        .Contribution("2026-01-23", Hysa, 50);

    [Fact]
    public void FromLastEntry_CopiesThePreviousContributionsOntoTheNextPayday()
    {
        var form = UpdateFormCalculator.Calculate(Basic().Build(), null, DraftSource.LastEntry);

        Assert.Equal(Day("2026-02-06"), form.Date);
        Assert.Equal(Day("2026-01-23"), form.PreviousDate);
        Assert.Null(form.ExistingEntryId);
        Assert.Collection(form.Draft,
            row => { Assert.Equal(Retirement, row.AccountId); Assert.Equal(90, row.Amount); Assert.Equal(100, row.PlanAmount); },
            row => { Assert.Equal(Hysa, row.AccountId); Assert.Null(row.PlanAmount); });
        var accounts = form.Institutions.SelectMany(i => i.Accounts).ToList();
        Assert.Equal(-400, accounts.Single(a => a.AccountId == Loan).Previous);
        Assert.True(accounts.Single(a => a.AccountId == Loan).IsDebt);
    }

    [Fact]
    public void ClosedAccounts_CountAsZeroAndLeaveTheUpdate()
    {
        var sample = new Sample()
            .Account(Retirement, AccountKind.Plan401k).Account(Loan, AccountKind.Loan, closed: "2026-01-23")
            .Plan(Loan, "2026-01-01", perPayCycle: 25)
            .Entry("2026-01-09", (Retirement, 1000), (Loan, -500))
            .Entry("2026-01-23", (Retirement, 1100));
        var data = sample.Build();

        var ledger = new Ledger(data);
        var form = UpdateFormCalculator.Calculate(data, null, DraftSource.Plan);

        Assert.Equal(-500, ledger.Balance(0, Loan));
        Assert.Equal(0, ledger.Balance(1, Loan));
        Assert.DoesNotContain(form.Draft, row => row.AccountId == Loan);
        Assert.DoesNotContain(form.Institutions.SelectMany(i => i.Accounts), account => account.AccountId == Loan);
    }

    [Fact]
    public void FromPlan_UsesThePlanAmounts()
    {
        var form = UpdateFormCalculator.Calculate(Basic().Build(), null, DraftSource.Plan);

        Assert.Equal([100m, 50m], form.Draft.Select(row => row.Amount));
        Assert.All(form.Draft, row => Assert.Null(row.PlanAmount));
    }

    [Fact]
    public void MissedPaydays_GetOneRowEach()
    {
        var form = UpdateFormCalculator.Calculate(Basic().Build(), Day("2026-02-20"), DraftSource.LastEntry);

        Assert.Equal([Day("2026-02-06"), Day("2026-02-06"), Day("2026-02-20"), Day("2026-02-20")], form.Draft.Select(row => row.Date));
    }

    [Fact]
    public void AlreadyRecorded_IsNotOfferedAgain()
    {
        var sample = Basic().Contribution("2026-02-06", Retirement, 90);

        var form = UpdateFormCalculator.Calculate(sample.Build(), Day("2026-02-20"), DraftSource.LastEntry);

        var retirement = Assert.Single(form.Draft, row => row.AccountId == Retirement);
        Assert.Equal(Day("2026-02-20"), retirement.Date);
        Assert.Single(form.Recorded);
    }

    [Fact]
    public void DateWithAnEntry_IsReportedAndComparesWithTheOneBefore()
    {
        var form = UpdateFormCalculator.Calculate(Basic().Build(), Day("2026-01-23"), DraftSource.LastEntry);

        Assert.Equal(2, form.ExistingEntryId);
        Assert.Equal(Day("2026-01-09"), form.PreviousDate);
        Assert.Empty(form.Draft);
        var loan = form.Institutions.SelectMany(i => i.Accounts).Single(a => a.AccountId == Loan);
        Assert.Equal((-500m, -400m), (loan.Previous, loan.Saved));
    }

    [Fact]
    public void FirstEverEntry_HasNoPreviousBalances()
    {
        var sample = new Sample().Account(Retirement, AccountKind.Plan401k);

        var form = UpdateFormCalculator.Calculate(sample.Build(), null, DraftSource.LastEntry);

        Assert.Equal(sample.Today, form.Date);
        Assert.Null(form.PreviousDate);
        Assert.Null(Assert.Single(form.Institutions).Accounts[0].Previous);
        Assert.Empty(form.Draft);
    }

    [Fact]
    public void NoPaydayInThePeriod_OffersNothing()
    {
        var form = UpdateFormCalculator.Calculate(Basic().Build(), Day("2026-01-30"), DraftSource.LastEntry);

        Assert.Empty(form.Draft);
    }
}
