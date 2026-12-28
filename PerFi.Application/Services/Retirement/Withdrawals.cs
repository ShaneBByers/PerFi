using PerFi.Domain.Entities;

namespace PerFi.Application.Services.Retirement;

// What left the accounts in one year and what it cost. Converted money stays invested.
// Short is spending the accounts could not pay; Surplus is money taken out and invested again.
internal readonly record struct Flows(
    double PreTax, double Taxable, double Roth, double Hsa, double Converted,
    double Tax, double Penalty, double Short, double Surplus)
{
    public double Withdrawn => PreTax + Taxable + Roth + Hsa;
}

// One year of retirement spending: where it comes from and the tax on it.
internal static class Withdrawals
{
    private const double PenaltyRate = 0.10;
    private const double HsaPenaltyRate = 0.20;
    private const double Tolerance = 0.005;

    private enum Source
    {
        Current401k,
        PreTax,
        Taxable,
        RothContributions,
        SeasonedConversions,
        NewConversions,
        RothEarnings,
        Hsa
    }

    private const int Sources = 8;

    // IRS Pub. 590-B, Table III (Uniform Lifetime), from age 72.
    private static readonly double[] Divisors =
    [
        27.4, 26.5, 25.5, 24.6, 23.7, 22.9, 22.0, 21.1, 20.2, 19.4, 18.5, 17.7, 16.8, 16.0, 15.2, 14.4, 13.7,
        12.9, 12.2, 11.5, 10.8, 10.1, 9.5, 8.9, 8.4, 7.8, 7.3, 6.8, 6.4, 6.0, 5.6, 5.2, 4.9, 4.6, 4.3, 4.1,
        3.9, 3.7, 3.5, 3.4, 3.3, 3.1, 3.0, 2.9, 2.8, 2.7, 2.5, 2.3, 2.0
    ];

    public static int RequiredDistributionAge(int birthYear) => birthYear >= 1960 ? 75 : 73;

    // The share of a year, ending on a birthday, that falls before 59½.
    public static double PenaltyShare(int age) => age < 59 ? 1 : age == 59 ? 0.5 : 0;

    // Leaving your employer in or after the year you turn 55 opens that 401k.
    public static bool RuleOf55Applies(int retirementAge) => retirementAge >= 55;

    // Takes one year out of the pots. Spending is after tax; when it is 0, "gross" is taken before tax.
    // A part year scales every amount, so the year is worked out on whole-year figures first.
    public static Flows Take(
        EnginePlan plan, Pots pots, int age, double spending, double gross, double fraction, bool convert)
    {
        var year = new Year(plan, pots, age, fraction, spending > 0 ? spending : gross, convert);
        var draw = spending > 0 ? year.ToSpend(spending) : year.ToTake(gross);
        return year.Apply(draw, fraction);
    }

    private sealed record Draw(
        double[] Taken, double From401k, double FromPreTax, double Tax, double Penalty, double Net,
        double Short, double Surplus);

    private sealed class Year
    {
        private readonly Pots _pots;
        private readonly RetirementAssumptions _rules;
        private readonly int _age;
        private readonly double[] _available = new double[Sources];
        private readonly double _benefit;
        private readonly double _share;
        private readonly bool _ruleOf55;
        private readonly bool _convert;
        private readonly double _rmd401k;
        private readonly double _rmdPreTax;
        private readonly double _medical;
        private readonly double _gainShare;

        public Year(EnginePlan plan, Pots pots, int age, double fraction, double need, bool convert)
        {
            _pots = pots;
            _rules = plan.Assumptions;
            _age = age;
            _share = PenaltyShare(age);
            _ruleOf55 = RuleOf55Applies(plan.RetirementAge);
            _benefit = age >= _rules.SocialSecurityStartAge ? (double)_rules.SocialSecurityAnnualAmount : 0;
            _convert = convert && _rules.RothConversionMode != RothConversionMode.None && age < _rules.SocialSecurityStartAge;
            _gainShare = pots.Taxable > 0 ? Math.Max(0, 1 - pots.TaxableBasis / pots.Taxable) : 0;

            double Yearly(double balance) => Math.Max(0, balance) / fraction;

            var roth = Yearly(pots.Roth);
            var own = Math.Min(roth, Yearly(pots.RothContributions));
            var seasoned = Math.Min(roth - own, Yearly(pots.Conversions.Where(c => age - c.Age >= 5).Sum(c => c.Amount)));
            var recent = Math.Min(roth - own - seasoned, Yearly(pots.Conversions.Where(c => age - c.Age < 5).Sum(c => c.Amount)));

            var from401k = Yearly(pots.Current401k);
            var preTax = Yearly(pots.PreTax);
            if (age >= RequiredDistributionAge(plan.BirthDate.Year))
            {
                var divisor = Divisors[Math.Min(age - 72, Divisors.Length - 1)];
                _rmd401k = from401k / divisor;
                _rmdPreTax = preTax / divisor;
            }

            var hsa = Yearly(pots.Hsa);
            _medical = Math.Min(Math.Min((double)_rules.YearlyMedicalAmount, need), hsa);

            _available[(int)Source.Current401k] = from401k - _rmd401k;
            _available[(int)Source.PreTax] = preTax - _rmdPreTax;
            _available[(int)Source.Taxable] = Yearly(pots.Taxable);
            _available[(int)Source.RothContributions] = own;
            _available[(int)Source.SeasonedConversions] = seasoned;
            _available[(int)Source.NewConversions] = recent;
            _available[(int)Source.RothEarnings] = roth - own - seasoned - recent;
            _available[(int)Source.Hsa] = hsa - _medical;
        }

        private double Required => _rmd401k + _rmdPreTax;

        // The draw that leaves exactly the spending after tax and penalties.
        public Draw ToSpend(double spending)
        {
            var nothing = Evaluate(0);
            if (nothing.Net >= spending)
                return nothing with { Surplus = nothing.Net - spending };

            var most = _available.Sum();
            var everything = Evaluate(most);
            if (everything.Net <= spending)
                return everything with { Short = spending - everything.Net };

            // Regula falsi (Illinois): after-tax money rises steadily with the amount taken.
            double low = 0, lowGap = nothing.Net - spending, high = most, highGap = everything.Net - spending;
            var guess = Math.Min(most, -lowGap);
            var side = 0;
            var bounded = false;
            var draw = nothing;

            for (var i = 0; i < 80; i++)
            {
                draw = Evaluate(guess);
                var gap = draw.Net - spending;
                if (Math.Abs(gap) < Tolerance || high - low < Tolerance)
                    break;

                if (gap < 0)
                {
                    (low, lowGap) = (guess, gap);
                    if (side == -1)
                        highGap /= 2;
                    side = -1;
                }
                else
                {
                    (high, highGap, bounded) = (guess, gap, true);
                    if (side == 1)
                        lowGap /= 2;
                    side = 1;
                }

                // Until a guess lands above, step out by a bit more than what is missing.
                guess = !bounded && gap < 0
                    ? Math.Min(high, guess - gap * 1.25)
                    : low - lowGap * (high - low) / (highGap - lowGap);
            }

            return draw;
        }

        public Draw ToTake(double gross)
        {
            var wanted = Math.Max(0, gross - Required - _medical);
            var draw = Evaluate(Math.Min(wanted, _available.Sum()));
            var taken = Required + _medical + draw.Taken.Sum();

            return draw with { Short = Math.Max(0, gross - taken), Surplus = Math.Max(0, taken - gross) };
        }

        private Draw Evaluate(double amount)
        {
            var taken = Allocate(amount);
            double At(Source source) => taken[(int)source];

            var ordinary = Required + At(Source.Current401k) + At(Source.PreTax) + At(Source.Hsa)
                + At(Source.RothEarnings) * _share;
            var gains = At(Source.Taxable) * _gainShare;

            double from401k = 0, fromPreTax = 0;
            if (_convert)
            {
                // Before 59½, converting the rule of 55 401k would lock away penalty-free money.
                var left401k = _ruleOf55 && _share > 0 ? 0 : _available[(int)Source.Current401k] - At(Source.Current401k);
                var leftPreTax = _available[(int)Source.PreTax] - At(Source.PreTax);
                var conversion = _rules.RothConversionMode == RothConversionMode.FixedAmount
                    ? (double)(_rules.RothConversionAmount ?? 0)
                    : Room(ordinary, gains);
                fromPreTax = Math.Min(conversion, leftPreTax);
                from401k = Math.Min(conversion - fromPreTax, left401k);
                ordinary += fromPreTax + from401k;
            }

            var tax = FederalTax.Tax(ordinary, gains, _benefit, _rules.FilingStatus, _age >= 65)
                + (ordinary + gains) * (double)_rules.StateTaxPercentage / 100;

            var early = At(Source.PreTax) + At(Source.NewConversions) + At(Source.RothEarnings)
                + (_ruleOf55 ? 0 : At(Source.Current401k));
            var penalty = early * PenaltyRate * _share + (_age < 65 ? At(Source.Hsa) * HsaPenaltyRate : 0);
            var net = _benefit + Required + _medical + taken.Sum() - tax - penalty;

            return new Draw(taken, from401k, fromPreTax, tax, penalty, net, 0, 0);
        }

        // Ordinary income still below the top of the bracket to fill.
        private double Room(double ordinary, double gains)
        {
            var limit = FederalTax.BracketTop(_rules.FilingStatus, _rules.BracketToFillPercentage)
                + FederalTax.Deduction(_rules.FilingStatus, _age >= 65);
            if (_benefit <= 0)
                return Math.Max(0, limit - ordinary);

            // Taxable Social Security rises with the extra income, so search for where the two meet.
            double low = 0, high = Math.Max(0, limit - ordinary);
            for (var i = 0; i < 30 && high - low > 0.01; i++)
            {
                var middle = (low + high) / 2;
                var income = ordinary + middle;
                if (income + FederalTax.TaxableSocialSecurity(income + gains, _benefit, _rules.FilingStatus) > limit)
                    high = middle;
                else
                    low = middle;
            }

            return low;
        }

        // Penalty-free money always goes first. The HSA is the last resort beyond medical costs.
        private double[] Allocate(double amount)
        {
            var taken = new double[Sources];
            var remaining = amount;
            var open = _share == 0;

            void TakeUpTo(ReadOnlySpan<Source> sources, double limit)
            {
                foreach (var source in sources)
                {
                    var add = Math.Min(Math.Min(remaining, limit), _available[(int)source] - taken[(int)source]);
                    if (add <= 0)
                        continue;

                    taken[(int)source] += add;
                    remaining -= add;
                    limit -= add;
                }
            }

            void Proportionally(ReadOnlySpan<Source> sources)
            {
                var total = 0d;
                foreach (var source in sources)
                    total += _available[(int)source] - taken[(int)source];
                if (total <= 0 || remaining <= 0)
                    return;

                var part = Math.Min(1, remaining / total);
                foreach (var source in sources)
                {
                    var add = (_available[(int)source] - taken[(int)source]) * part;
                    taken[(int)source] += add;
                    remaining -= add;
                }
            }

            Source[] preTax = open ? [Source.Current401k, Source.PreTax] : _ruleOf55 ? [Source.Current401k] : [];
            Source[] roth = open
                ? [Source.RothContributions, Source.SeasonedConversions, Source.NewConversions, Source.RothEarnings]
                : [Source.RothContributions, Source.SeasonedConversions];
            Source[] penalized = open ? []
                : _ruleOf55 ? [Source.NewConversions, Source.PreTax, Source.RothEarnings]
                : [Source.NewConversions, Source.Current401k, Source.PreTax, Source.RothEarnings];
            Source[] taxable = [Source.Taxable];

            switch (_rules.WithdrawalOrder)
            {
                case WithdrawalOrder.PreTaxFirst:
                    TakeUpTo(preTax, double.MaxValue);
                    TakeUpTo(taxable, double.MaxValue);
                    TakeUpTo(roth, double.MaxValue);
                    TakeUpTo(penalized, double.MaxValue);
                    break;
                case WithdrawalOrder.TaxableFirst:
                    TakeUpTo(taxable, double.MaxValue);
                    TakeUpTo(preTax, double.MaxValue);
                    TakeUpTo(roth, double.MaxValue);
                    TakeUpTo(penalized, double.MaxValue);
                    break;
                case WithdrawalOrder.Proportional:
                    Proportionally([.. preTax, .. taxable, .. roth]);
                    Proportionally(penalized);
                    break;
                default:
                    TakeUpTo(preTax, Room(Required, 0));
                    TakeUpTo(taxable, double.MaxValue);
                    TakeUpTo(roth, double.MaxValue);
                    TakeUpTo(preTax, double.MaxValue);
                    TakeUpTo(penalized, double.MaxValue);
                    break;
            }

            TakeUpTo([Source.Hsa], double.MaxValue);
            return taken;
        }

        public Flows Apply(Draw draw, double fraction)
        {
            double At(Source source) => draw.Taken[(int)source] * fraction;

            var from401k = _rmd401k * fraction + At(Source.Current401k);
            var fromPreTax = _rmdPreTax * fraction + At(Source.PreTax);
            var converted401k = draw.From401k * fraction;
            var convertedPreTax = draw.FromPreTax * fraction;
            var converted = converted401k + convertedPreTax;
            var oldConversions = At(Source.SeasonedConversions) + At(Source.NewConversions);
            var roth = At(Source.RothContributions) + oldConversions + At(Source.RothEarnings);
            var hsa = _medical * fraction + At(Source.Hsa);
            var taxable = At(Source.Taxable);
            var surplus = draw.Surplus * fraction;

            var basisShare = _pots.Taxable > 0 ? _pots.TaxableBasis / _pots.Taxable : 0;

            _pots.Current401k = Math.Max(0, _pots.Current401k - from401k - converted401k);
            _pots.PreTax = Math.Max(0, _pots.PreTax - fromPreTax - convertedPreTax);
            _pots.Roth = Math.Max(0, _pots.Roth - roth) + converted;
            _pots.RothContributions = Math.Max(0, _pots.RothContributions - At(Source.RothContributions));
            UseConversions(oldConversions);
            if (converted > 0)
                _pots.Conversions.Add((_age, converted));
            _pots.Hsa = Math.Max(0, _pots.Hsa - hsa);
            _pots.Taxable = Math.Max(0, _pots.Taxable - taxable) + surplus;
            _pots.TaxableBasis = Math.Max(0, _pots.TaxableBasis - taxable * basisShare) + surplus;

            return new Flows(
                from401k + fromPreTax, taxable, roth, hsa, converted,
                draw.Tax * fraction, draw.Penalty * fraction, draw.Short * fraction, surplus);
        }

        private void UseConversions(double amount)
        {
            var conversions = _pots.Conversions;
            while (amount > 0 && conversions.Count > 0)
            {
                var (age, held) = conversions[0];
                if (held <= amount)
                    conversions.RemoveAt(0);
                else
                    conversions[0] = (age, held - amount);
                amount -= held;
            }
        }
    }
}
