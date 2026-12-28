namespace PerFi.Domain.Entities;

public enum PaycheckType
{
    Regular,
    Bonus
}

public enum DeductionType
{
    FederalTax,
    StateTax,
    SocialSecurity,
    Medicare,
    Other
}

public sealed record PaycheckDeduction(DeductionType Type, decimal Amount);

// Gross pay and what was taken out of it. Payroll contributions are linked contributions, not deductions.
public sealed record Paycheck(
    int Id,
    DateOnly PayDate,
    PaycheckType Type,
    decimal GrossAmount,
    IReadOnlyList<PaycheckDeduction> Deductions);
