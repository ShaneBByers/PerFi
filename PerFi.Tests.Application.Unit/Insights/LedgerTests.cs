using PerFi.Application.Services.Insights;
using PerFi.Domain.Entities;
using PerFi.Domain.Entities.Insights;
using Xunit;
using static PerFi.Tests.Application.Unit.Insights.Sample;

namespace PerFi.Tests.Application.Unit.Insights;

public class LedgerTests
{
    private const int Retirement = 1, Checking = 2, Loan = 3, Savings = 4, Brokerage = 5;

    private static Sample Basic() => new Sample()
        .Account(Retirement, AccountKind.Plan401k).Account(Checking, AccountKind.Checking).Account(Loan, AccountKind.Loan)
        .Account(Savings, AccountKind.Savings).Account(Brokerage, AccountKind.Brokerage)
        .Entry("2025-12-26", (Retirement, 1000), (Checking, 500), (Loan, -300), (Savings, 100))
        .Entry("2026-01-09", (Retirement, 1200), (Checking, 450), (Savings, 150))
        .Entry("2026-01-23", (Retirement, 1250), (Checking, 450), (Loan, -200), (Savings, 150), (Brokerage, 900))
        .Contribution("2025-12-26", Retirement, 999)
        .Contribution("2026-01-09", Retirement, 100)
        .Contribution("2026-01-09", Retirement, 30, ContributionContributorType.Employer)
        .Contribution("2026-01-09", Retirement, 20, ContributionContributorType.Other)
        .Contribution("2026-01-09", Savings, 50)
        .Contribution("2026-01-23", Brokerage, 200);

    [Fact]
    public void Balance_MissingFromAnEntry_CarriesTheLastRecordedOne()
    {
        var ledger = new Ledger(Basic().Build());

        Assert.Equal(-300, ledger.Balance(1, Loan));
        Assert.False(ledger.IsRecorded(1, Loan));
        Assert.Equal(0, ledger.Balance(1, Brokerage));
    }

    [Fact]
    public void Changes_SplitsContributionsFromMarket_AndAddsUpToTheNetChange()
    {
        var ledger = new Ledger(Basic().Build());

        var change = ledger.Changes(0, ledger.Last);

        // 100 into the 401k and 200 into the brokerage account.
        Assert.Equal(300, change.You);
        Assert.Equal(30, change.Employer);
        Assert.Equal(20, change.Other);
        // 401k moved 250, of which 150 was contributed. The savings contribution is not an investment.
        Assert.Equal(100, change.Market);
        Assert.Equal(50, change.Savings);
        Assert.Equal(100, change.Debt);
        Assert.Equal(-50, change.Checking);
        Assert.Equal(ledger.Total(ledger.Last) - ledger.Total(0), change.Net);
    }

    [Fact]
    public void Changes_AccountAddedLater_IsNewRatherThanMarket()
    {
        var ledger = new Ledger(Basic().Build());

        var step = ledger.Step(2);

        Assert.Equal(700, step.NewAccounts);
        Assert.Equal(200, step.You);
        Assert.Equal(50, step.Market);
    }

    [Theory]
    [InlineData("1", 1)]
    [InlineData("2", 0)]
    [InlineData("50", 0)]
    [InlineData("ytd", 0)]
    [InlineData("all", 0)]
    public void Baseline_PicksTheEntryToCompareAgainst(string range, int expected)
    {
        var ledger = new Ledger(Basic().Build());

        Assert.True(EntryRange.TryParse(range, out var parsed));
        Assert.Equal(expected, ledger.Baseline(parsed));
    }

    [Fact]
    public void Baseline_YearToDate_WithNoEarlierYear_UsesTheFirstEntry()
    {
        var ledger = new Ledger(new Sample().Account(1, AccountKind.Plan401k).Entry("2026-01-09", (1, 1)).Entry("2026-01-23", (1, 2)).Build());

        Assert.True(EntryRange.TryParse("ytd", out var range));
        Assert.Equal(0, ledger.Baseline(range));
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-1")]
    [InlineData("month")]
    public void EntryRange_Invalid_IsRejected(string text) => Assert.False(EntryRange.TryParse(text, out _));

    [Theory]
    [InlineData(AccountKind.Plan401k, AccountGroup.Retirement, true)]
    [InlineData(AccountKind.Loan, AccountGroup.Debt, false)]
    [InlineData(AccountKind.Savings, AccountGroup.Savings, false)]
    [InlineData(AccountKind.Other, AccountGroup.Other, false)]
    public void Kind_DeterminesTheGroupAndWhetherItIsInvested(AccountKind kind, AccountGroup group, bool invested)
    {
        Assert.Equal(group, AccountKindMap.GroupOf(kind));
        Assert.Equal(invested, AccountKindMap.IsInvested(kind));
    }

    [Fact]
    public void Dates_AreOrderedEvenWhenEntriesAreNot()
    {
        var ledger = new Ledger(new Sample().Account(1, AccountKind.Plan401k).Entry("2026-02-06", (1, 2)).Entry("2026-01-09", (1, 1)).Build());

        Assert.Equal(Day("2026-01-09"), ledger.Dates[0]);
    }
}
