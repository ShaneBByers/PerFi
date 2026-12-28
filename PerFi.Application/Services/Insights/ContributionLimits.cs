using PerFi.Domain.Entities;

namespace PerFi.Application.Services.Insights;

// IRS limits for people under 50. HSA is self-only coverage and includes employer money.
// A year that is missing has no limit rather than a guessed one.
internal static class ContributionLimits
{
    // 2027 401k and IRA limits were not yet published on irs.gov; HSA is from Rev. Proc. 2026-24.
    private static readonly Dictionary<int, (decimal? Plan401k, decimal? Ira, decimal? Hsa)> ByYear = new()
    {
        [2024] = (23000, 7000, 4150),
        [2025] = (23500, 7000, 4300),
        [2026] = (24500, 7500, 4400),
        [2027] = (null, null, 4500)
    };

    public static decimal? For(AccountKind kind, int year)
    {
        if (!ByYear.TryGetValue(year, out var limits))
            return null;

        return kind switch
        {
            AccountKind.Plan401k => limits.Plan401k,
            AccountKind.Ira => limits.Ira,
            AccountKind.Hsa => limits.Hsa,
            _ => null
        };
    }

    public static bool Counts(AccountKind kind, ContributionContributorType contributor)
        => contributor == ContributionContributorType.Self
            || (kind == AccountKind.Hsa && contributor == ContributionContributorType.Employer);
}
