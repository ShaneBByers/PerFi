using PerFi.Blazor.Contracts;

namespace PerFi.Blazor.Format;

// Describes a contribution plan row, which can combine several amounts.
public static class PlanText
{
    public static string Amount(AccountContributionPlanResponse? row)
    {
        if (row is null)
            return "Off";

        var parts = new List<string>();
        if (row.PercentagePerPayCycle != 0) parts.Add($"{Fmt.Number(row.PercentagePerPayCycle)}%");
        if (row.DollarAmountPerPayCycle != 0) parts.Add(Fmt.Money(row.DollarAmountPerPayCycle));
        if (row.PercentageAnnual != 0) parts.Add($"{Fmt.Number(row.PercentageAnnual)}% yearly");
        if (row.DollarAmountAnnual != 0) parts.Add($"{Fmt.Money(row.DollarAmountAnnual)} yearly");

        return parts.Count == 0 ? "Off" : string.Join(" + ", parts);
    }
}
