using PerFi.Blazor.Contracts;

namespace PerFi.Blazor.Format;

public static class Labels
{
    public static string Group(AccountGroup group) => group switch
    {
        AccountGroup.Hysa => "HYSA",
        AccountGroup.Other => "Other accounts",
        _ => group.ToString()
    };

    public static string GroupColor(AccountGroup group) => group switch
    {
        AccountGroup.Retirement => "var(--retirement)",
        AccountGroup.Health => "var(--health)",
        AccountGroup.Investing => "var(--investing)",
        AccountGroup.Property => "var(--property)",
        AccountGroup.Debt => "var(--debt)",
        AccountGroup.Cash => "var(--cash)",
        AccountGroup.Hysa => "var(--savings)",
        _ => "var(--other)"
    };

    public static string Kind(AccountKind kind) => kind switch
    {
        AccountKind.Plan401k => "401k",
        AccountKind.Ira => "IRA",
        AccountKind.Hsa => "HSA",
        AccountKind.Hysa => "HYSA",
        AccountKind.CreditCard => "Credit card",
        _ => kind.ToString()
    };

    public static string KindColor(AccountKind kind) => kind switch
    {
        AccountKind.Plan401k => "var(--retirement)",
        AccountKind.Ira => "var(--investing)",
        AccountKind.Hsa => "var(--health)",
        AccountKind.Brokerage => "var(--employer)",
        _ => "var(--other)"
    };

    public static string Range(string range, DateOnly? baseline) => range switch
    {
        "ytd" => "YTD",
        "all" => "All time",
        _ => baseline is { } date ? $"Since {Fmt.Date(date)}" : string.Empty
    };

    public static string Contributor(ContributionContributorType contributor)
        => contributor == ContributionContributorType.Self ? "You" : contributor.ToString();
}
