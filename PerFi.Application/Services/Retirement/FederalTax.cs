using PerFi.Domain.Entities;

namespace PerFi.Application.Services.Retirement;

// Federal income tax. Amounts are in today's dollars, so the 2026 figures apply to every year.
// Sources: IRS Rev. Proc. 2025-32 (brackets, deductions, long-term gains) and IRS Pub. 915 (Social Security).
internal static class FederalTax
{
    public static readonly IReadOnlyList<decimal> BracketRates = [10m, 12m, 22m, 24m, 32m, 35m];

    private sealed record Rules(
        double StandardDeduction,
        // Added to the deduction from age 65, for you only.
        double SeniorDeduction,
        double SocialSecurityBase,
        double SocialSecurityAdjustedBase,
        (double Top, double Rate)[] Brackets,
        (double Top, double Rate)[] GainBrackets);

    private static readonly Rules Single = new(16_100, 2_050, 25_000, 34_000,
    [
        (12_400, 0.10), (50_400, 0.12), (105_700, 0.22), (201_775, 0.24),
        (256_225, 0.32), (640_600, 0.35), (double.MaxValue, 0.37)
    ],
    [(49_450, 0), (545_500, 0.15), (double.MaxValue, 0.20)]);

    private static readonly Rules Joint = new(32_200, 1_650, 32_000, 44_000,
    [
        (24_800, 0.10), (100_800, 0.12), (211_400, 0.22), (403_550, 0.24),
        (512_450, 0.32), (768_700, 0.35), (double.MaxValue, 0.37)
    ],
    [(98_900, 0), (613_700, 0.15), (double.MaxValue, 0.20)]);

    private static Rules For(FilingStatus status) => status == FilingStatus.MarriedFilingJointly ? Joint : Single;

    public static double Deduction(FilingStatus status, bool senior)
        => For(status).StandardDeduction + (senior ? For(status).SeniorDeduction : 0);

    // Taxable income at the top of the bracket with this rate.
    public static double BracketTop(FilingStatus status, decimal ratePercentage)
        => For(status).Brackets.First(b => Math.Abs(b.Rate - (double)ratePercentage / 100) < 0.001).Top;

    public static double TaxableSocialSecurity(double otherIncome, double benefit, FilingStatus status = FilingStatus.Single)
    {
        if (benefit <= 0)
            return 0;

        var rules = For(status);
        var provisional = otherIncome + benefit / 2;
        if (provisional <= rules.SocialSecurityBase)
            return 0;

        var halfBand = (rules.SocialSecurityAdjustedBase - rules.SocialSecurityBase) / 2;
        if (provisional <= rules.SocialSecurityAdjustedBase)
            return Math.Min(benefit / 2, (provisional - rules.SocialSecurityBase) / 2);

        var lower = Math.Min(benefit / 2, halfBand);
        return Math.Min(benefit * 0.85, (provisional - rules.SocialSecurityAdjustedBase) * 0.85 + lower);
    }

    // Gains are long-term and sit on top of ordinary income.
    public static double Tax(
        double ordinary, double gains, double socialSecurity = 0,
        FilingStatus status = FilingStatus.Single, bool senior = false)
    {
        var rules = For(status);
        var deduction = Deduction(status, senior);
        var income = ordinary + TaxableSocialSecurity(ordinary + gains, socialSecurity, status);
        var taxable = Math.Max(0, income - deduction);
        var taxableGains = Math.Max(0, gains - Math.Max(0, deduction - income));
        var owed = 0d;
        var floor = 0d;

        foreach (var (top, rate) in rules.Brackets)
        {
            if (taxable > floor)
                owed += (Math.Min(taxable, top) - floor) * rate;
            floor = top;
        }

        floor = 0;
        var ceiling = taxable + taxableGains;
        foreach (var (top, rate) in rules.GainBrackets)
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
