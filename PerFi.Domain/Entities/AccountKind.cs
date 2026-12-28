namespace PerFi.Domain.Entities;

public enum AccountKind
{
    Plan401k,
    Ira,
    Hsa,
    Brokerage,
    Hysa,
    Cash,
    Property,
    Mortgage,
    Loan,
    CreditCard,
    Other
}

// Declaration order is display order.
public enum AccountGroup
{
    Retirement,
    Health,
    Investing,
    Property,
    Debt,
    Cash,
    Hysa,
    Other
}
