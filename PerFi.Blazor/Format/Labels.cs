using PerFi.Blazor.Contracts;

namespace PerFi.Blazor.Format;

public static class Labels
{
    public static string Group(AccountGroup group) => group switch
    {
        AccountGroup.Retirement => "Retirement accounts",
        AccountGroup.Other => "Other accounts",
        _ => group.ToString()
    };

    public static string GroupColor(AccountGroup group) => group switch
    {
        AccountGroup.Retirement => "var(--retirement)",
        AccountGroup.HSA => "var(--health)",
        AccountGroup.Brokerage => "var(--investing)",
        AccountGroup.Assets => "var(--property)",
        AccountGroup.Debt => "var(--debt)",
        AccountGroup.Checking => "var(--cash)",
        AccountGroup.Savings => "var(--savings)",
        _ => "var(--other)"
    };

    public static string Kind(AccountKind kind) => kind switch
    {
        AccountKind.Plan401k => "401k",
        AccountKind.CreditCard => "Credit card",
        _ => kind.ToString()
    };

    public static string KindColor(AccountKind kind) => kind switch
    {
        AccountKind.Plan401k => "var(--retirement)",
        AccountKind.IRA => "var(--investing)",
        AccountKind.HSA => "var(--health)",
        AccountKind.Brokerage => "var(--employer)",
        _ => "var(--other)"
    };

    public static string Tax(TaxTreatment? treatment) => treatment switch
    {
        TaxTreatment.PreTax => "Pre-tax",
        null => "—",
        _ => treatment.Value.ToString()
    };

    public static string Measure(GoalMeasure measure) => measure switch
    {
        GoalMeasure.AllInvestments => "All investments",
        GoalMeasure.RetirementAccounts => "Retirement accounts",
        GoalMeasure.HSA => "HSA",
        GoalMeasure.Brokerage => "Brokerage",
        GoalMeasure.Savings => "Savings",
        GoalMeasure.AccountBalance => "Account",
        GoalMeasure.DebtPayoff => "Debt payoff",
        _ => "Net worth"
    };

    public static string Filing(FilingStatus status) => status == FilingStatus.MarriedFilingJointly ? "Married, joint" : "Single";

    public static string Order(WithdrawalOrder order) => order switch
    {
        WithdrawalOrder.PreTaxFirst => "401k first",
        WithdrawalOrder.TaxableFirst => "Taxable first",
        WithdrawalOrder.Proportional => "Proportional",
        _ => "Fill tax bracket"
    };

    public static string Conversion(RothConversionMode mode, decimal? amount, decimal bracket) => mode switch
    {
        RothConversionMode.FillBracket => $"Convert to {bracket:0.##}%",
        RothConversionMode.FixedAmount => $"Convert {Fmt.Money(amount ?? 0)}",
        _ => "No conversions"
    };

    // One line naming the choices a retirement result came from.
    public static string Strategy(RetirementAssumptions a)
    {
        var parts = new List<string> { Order(a.WithdrawalOrder) };
        if (a.WithdrawalOrder == WithdrawalOrder.FillBracket)
            parts[0] = $"Fill {a.BracketToFillPercentage:0.##}% bracket";
        parts.Add(Conversion(a.RothConversionMode, a.RothConversionAmount, a.BracketToFillPercentage));
        parts.Add(Filing(a.FilingStatus));
        parts.Add($"State {a.StateTaxPercentage:0.##}%");
        parts.Add($"Stocks {a.StockReturnPercentage:0.##}% · bonds {a.BondReturnPercentage:0.##}%");
        return string.Join(" · ", parts);
    }

    public static string Range(string range, DateOnly? baseline) => range switch
    {
        "ytd" => "YTD",
        "all" => "All time",
        _ => baseline is { } date ? $"Since {Fmt.Date(date)}" : string.Empty
    };

    public static string Contributor(ContributionContributorType contributor)
        => contributor == ContributionContributorType.Self ? "You" : contributor.ToString();

    public static string Paycheck(PaycheckType type) => type == PaycheckType.Bonus ? "Bonus" : "Paycheck";

    public static string Deduction(DeductionType type) => type switch
    {
        DeductionType.FederalTax => "Federal tax",
        DeductionType.StateTax => "State tax",
        DeductionType.SocialSecurity => "Social Security",
        _ => type.ToString()
    };
}
