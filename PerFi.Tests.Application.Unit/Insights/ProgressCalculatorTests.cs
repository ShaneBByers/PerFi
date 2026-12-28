using PerFi.Application.Services.Insights;
using PerFi.Domain.Entities;
using PerFi.Domain.Entities.Insights;
using Xunit;
using static PerFi.Tests.Application.Unit.Insights.Sample;

namespace PerFi.Tests.Application.Unit.Insights;

public class ProgressCalculatorTests
{
    private const int Retirement = 1, Loan = 2, Mortgage = 3, OldLoan = 4;

    private static FinanceData Data() => new Sample { Today = Day("2026-06-01") }
        .Account(Retirement, AccountKind.Plan401k, "Work 401k").Account(Loan, AccountKind.Loan, "Car Loan 2")
        .Account(Mortgage, AccountKind.Mortgage).Account(OldLoan, AccountKind.Loan)
        .Salary("2025-01-01", 130_000)
        .Plan(Retirement, "2026-01-01", perPayCycle: 100)
        .Plan(Retirement, "2027-01-01", perPayCycle: 200)
        .Entry("2025-12-26", (Retirement, 100_000), (Loan, -1000), (Mortgage, -200_000), (OldLoan, -50))
        .Entry("2026-01-09", (Retirement, 101_000), (Loan, -900), (Mortgage, -199_000), (OldLoan, 0))
        .Entry("2026-05-15", (Retirement, 110_000), (Loan, -800), (Mortgage, -198_000), (OldLoan, 0))
        .Contribution("2026-01-09", Retirement, 100)
        .Build();

    [Fact]
    public void Debt_EstimatesLoansButNeverTheMortgage()
    {
        var debt = ProgressCalculator.Debt(Data());

        Assert.Equal(198_800, debt.TotalOwed);
        Assert.Equal(2_250, debt.PaidSinceTracking);
        var car = debt.Loans.Single(l => l.AccountId == Loan);
        Assert.Equal(200, car.Paid);
        Assert.Equal(20, car.PercentPaid);
        Assert.NotNull(car.Estimate);
        Assert.Null(debt.Loans.Single(l => l.AccountId == Mortgage).Estimate);
        Assert.Equal(Day("2026-01-09"), debt.Loans.Single(l => l.AccountId == OldLoan).PaidOff);
    }

    [Fact]
    public void Debt_PaceForANewLoanStartsAtItsFirstEntry()
    {
        var data = new Sample { Today = Day("2026-03-01") }.Account(Retirement, AccountKind.Plan401k).Account(Loan, AccountKind.Loan)
            .Entry("2026-01-09", (Retirement, 1))
            .Entry("2026-01-23", (Retirement, 1))
            .Entry("2026-02-06", (Retirement, 1), (Loan, -10_000))
            .Entry("2026-02-20", (Retirement, 1), (Loan, -9000))
            .Build();

        var loan = Assert.Single(ProgressCalculator.Debt(data).Loans);

        Assert.NotNull(loan.Estimate);
    }

    [Fact]
    public void Upcoming_ListsPlanChangesAndAges_NoMortgagePayoff()
    {
        var upcoming = ProgressCalculator.Upcoming(Data());
        var all = upcoming.NextYear.Concat(upcoming.Later).ToList();

        Assert.Contains(upcoming.NextYear, i => i.Type == UpcomingType.Plan && i.Date == Day("2027-01-01"));
        Assert.Equal(Day("2051-01-01"), all.Single(i => i.AgeEvent == AgeEvent.RuleOf55).Date);
        Assert.Equal(Day("2055-11-14"), all.Single(i => i.AgeEvent == AgeEvent.EarlyWithdrawal).Date);
        Assert.Equal(["Car Loan 2"], all.Where(i => i.Type == UpcomingType.Debt).Select(i => i.AccountName));
    }

    [Fact]
    public void Years_StartAtTheLastEntryOfTheYearBefore()
    {
        var data = Data();
        var years = ProgressCalculator.Years(data);

        Assert.Equal([2025, 2026], years.Years.Select(y => y.Year));
        var current = years.Years[1];
        var ledger = new Ledger(data);
        Assert.Equal(ledger.Total(0), current.Start);
        Assert.Equal(ledger.Changes(0, 2), current.Change);
        Assert.Null(current.Spending);
    }

    [Fact]
    public void Years_AgreesWithHomeYearToDate()
    {
        var data = Data();
        Assert.True(EntryRange.TryParse("ytd", out var ytd));

        Assert.Equal(HomeCalculator.Calculate(data, ytd).Change, ProgressCalculator.Years(data).Years[^1].Change);
    }

    [Fact]
    public void Milestones_ReportBirthdaysAndNewYearsFromTheEntryOnOrBefore()
    {
        var summary = ProgressCalculator.Milestones(Data(), GoalMeasure.RetirementAccounts);

        var newYear = Assert.Single(summary.NewYears);
        Assert.Equal((2026, Day("2025-12-26"), 100_000m), (newYear.Number, newYear.EntryDate, newYear.Value));
        var birthday = Assert.Single(summary.Birthdays);
        Assert.Equal((30, Day("2026-01-09"), 101_000m), (birthday.Number, birthday.EntryDate, birthday.Value));
        Assert.NotNull(summary.Records);
    }

    [Fact]
    public void NoData_IsEmpty()
    {
        var data = new Sample().Build();

        Assert.Empty(ProgressCalculator.Milestones(data, GoalMeasure.NetWorth).Levels);
        Assert.Empty(ProgressCalculator.Years(data).Years);
        var debt = ProgressCalculator.Debt(data);
        Assert.Empty(debt.Loans);
        Assert.Null(debt.TotalOwed);
    }
}
