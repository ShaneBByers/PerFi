namespace PerFi.Domain.Entities.Insights;

// Retirement withdrawals in today's dollars. Assumptions are the saved ones with the choices being tried.
public sealed record WithdrawalPlan(
    RetirementAssumptions Assumptions,
    int RetireAge,
    PotBalances AtRetirement,
    IReadOnlyList<OrderResult> Orders,
    IReadOnlyList<WithdrawalYear> Years);

public sealed record PotBalances(decimal PreTax, decimal Roth, decimal Hsa, decimal Taxable, decimal Total);

// Tax and penalties are over all of retirement; Left is what remains at the plan-to age.
public sealed record OrderResult(WithdrawalOrder Order, decimal Tax, decimal Penalties, decimal Left, int YearsShort);

public sealed record WithdrawalYear(
    int Age, int Year, decimal PreTax, decimal Taxable, decimal Roth, decimal Hsa, decimal Converted,
    decimal Tax, decimal Penalty, decimal Short, decimal Balance);
