using PerFi.Domain.Entities;

namespace PerFi.Application.Services.Insights;

internal static class AccountKindMap
{
    private static readonly Dictionary<string, AccountKind> KindsByTypeName = new(StringComparer.OrdinalIgnoreCase)
    {
        ["401k"] = AccountKind.Plan401k,
        ["IRA"] = AccountKind.Ira,
        ["HSA"] = AccountKind.Hsa,
        ["Brokerage"] = AccountKind.Brokerage,
        ["Savings"] = AccountKind.Hysa,
        ["Checking"] = AccountKind.Cash,
        ["Asset"] = AccountKind.Property,
        ["Mortgage"] = AccountKind.Mortgage,
        ["Student Loan"] = AccountKind.Loan,
        ["Car Loan"] = AccountKind.Loan,
        ["Credit Card"] = AccountKind.CreditCard
    };

    public static AccountKind KindOf(string accountTypeName)
        => KindsByTypeName.GetValueOrDefault(accountTypeName.Trim(), AccountKind.Other);

    public static AccountGroup GroupOf(AccountKind kind) => kind switch
    {
        AccountKind.Plan401k or AccountKind.Ira => AccountGroup.Retirement,
        AccountKind.Hsa => AccountGroup.Health,
        AccountKind.Brokerage => AccountGroup.Investing,
        AccountKind.Property => AccountGroup.Property,
        AccountKind.Mortgage or AccountKind.Loan or AccountKind.CreditCard => AccountGroup.Debt,
        AccountKind.Cash => AccountGroup.Cash,
        AccountKind.Hysa => AccountGroup.Hysa,
        _ => AccountGroup.Other
    };

    public static bool IsInvested(AccountKind kind)
        => GroupOf(kind) is AccountGroup.Retirement or AccountGroup.Health or AccountGroup.Investing;
}
