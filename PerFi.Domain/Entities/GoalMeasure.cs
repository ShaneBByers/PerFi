namespace PerFi.Domain.Entities;

// What milestones and goals measure. Stored in the database: never renumber.
public enum GoalMeasure
{
    NetWorth = 0,
    AllInvestments = 1,
    RetirementAccounts = 2,
    // Goals only from here on.
    HSA = 3,
    Brokerage = 4,
    Savings = 5,
    AccountBalance = 6,
    DebtPayoff = 7
}
