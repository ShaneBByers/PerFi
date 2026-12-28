namespace PerFi.Domain.Entities;

// The numbers are stored in the database and sent to the UI: never renumber them.
public enum AccountKind
{
    Other = 0,
    Plan401k = 1,
    IRA = 2,
    HSA = 3,
    Brokerage = 4,
    Savings = 5,
    Checking = 6,
    Asset = 7,
    Mortgage = 8,
    Loan = 9,
    CreditCard = 10
}

// How screens group accounts. Derived from the kind; declaration order is display order.
public enum AccountGroup
{
    Retirement,
    HSA,
    Brokerage,
    Assets,
    Debt,
    Checking,
    Savings,
    Other
}
