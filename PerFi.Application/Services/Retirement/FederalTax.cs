namespace PerFi.Application.Services.Retirement;

// Federal income tax for a single filer. Amounts are in today's dollars, so the 2026 figures apply to every year.
// Sources: IRS Rev. Proc. 2025-32 (brackets, deduction, long-term gains) and IRS Pub. 915 (Social Security).
internal static class FederalTax
{
    private const decimal StandardDeduction = 16_100m;
    private const decimal SocialSecurityBase = 25_000m;
    private const decimal SocialSecurityAdjustedBase = 34_000m;

    private static readonly (decimal Top, decimal Rate)[] Brackets =
    [
        (12_400m, 0.10m), (50_400m, 0.12m), (105_700m, 0.22m), (201_775m, 0.24m),
        (256_225m, 0.32m), (640_600m, 0.35m), (decimal.MaxValue, 0.37m)
    ];

    private static readonly (decimal Top, decimal Rate)[] GainBrackets =
        [(49_450m, 0m), (545_500m, 0.15m), (decimal.MaxValue, 0.20m)];

    public static decimal TaxableSocialSecurity(decimal otherIncome, decimal benefit)
    {
        if (benefit <= 0)
            return 0;

        var provisional = otherIncome + benefit / 2;
        if (provisional <= SocialSecurityBase)
            return 0;

        if (provisional <= SocialSecurityAdjustedBase)
            return Math.Min(benefit / 2, (provisional - SocialSecurityBase) / 2);

        var lower = Math.Min(benefit / 2, (SocialSecurityAdjustedBase - SocialSecurityBase) / 2);
        return Math.Min(benefit * 0.85m, (provisional - SocialSecurityAdjustedBase) * 0.85m + lower);
    }

    // Gains are long-term and sit on top of ordinary income.
    public static decimal Tax(decimal ordinary, decimal gains, decimal socialSecurity = 0)
    {
        var income = ordinary + TaxableSocialSecurity(ordinary + gains, socialSecurity);
        var taxable = Math.Max(0, income - StandardDeduction);
        var taxableGains = Math.Max(0, gains - Math.Max(0, StandardDeduction - income));
        var owed = 0m;
        var floor = 0m;

        foreach (var (top, rate) in Brackets)
        {
            if (taxable > floor)
                owed += (Math.Min(taxable, top) - floor) * rate;
            floor = top;
        }

        floor = 0;
        var ceiling = taxable + taxableGains;
        foreach (var (top, rate) in GainBrackets)
        {
            var from = Math.Max(floor, taxable);
            var to = Math.Min(top, ceiling);
            if (to > from)
                owed += (to - from) * rate;
            floor = top;
        }

        return owed;
    }
}
