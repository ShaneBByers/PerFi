using PerFi.Domain.Entities;

namespace PerFi.Application.Services.Insights;

internal static class AccountKindMap
{
    public static AccountGroup GroupOf(AccountKind kind) => kind switch
    {
        AccountKind.Plan401k or AccountKind.IRA => AccountGroup.Retirement,
        AccountKind.HSA => AccountGroup.HSA,
        AccountKind.Brokerage => AccountGroup.Brokerage,
        AccountKind.Asset => AccountGroup.Assets,
        AccountKind.Mortgage or AccountKind.Loan or AccountKind.CreditCard => AccountGroup.Debt,
        AccountKind.Checking => AccountGroup.Checking,
        AccountKind.Savings => AccountGroup.Savings,
        _ => AccountGroup.Other
    };

    public static bool IsInvested(AccountKind kind)
        => GroupOf(kind) is AccountGroup.Retirement or AccountGroup.HSA or AccountGroup.Brokerage;
}
