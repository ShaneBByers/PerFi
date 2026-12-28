namespace PerFi.Application.Services.Retirement;

// New money for one period, by how it will be taxed. RothOwn is the part of Roth you put in yourself.
internal readonly record struct Additions(
    double Current401k, double PreTax, double Roth, double RothOwn, double Hsa, double Taxable)
{
    public double Total => Current401k + PreTax + Roth + Hsa + Taxable;

    public static Additions operator +(Additions a, Additions b) => new(
        a.Current401k + b.Current401k, a.PreTax + b.PreTax, a.Roth + b.Roth,
        a.RothOwn + b.RothOwn, a.Hsa + b.Hsa, a.Taxable + b.Taxable);

    public Additions Scale(double factor) => new(
        Current401k * factor, PreTax * factor, Roth * factor, RothOwn * factor, Hsa * factor, Taxable * factor);
}

// Money in the accounts, grouped by how it comes out. Amounts are in today's dollars.
internal sealed class Pots
{
    // Pre-tax money in the 401k of your current employer, which the rule of 55 covers.
    public double Current401k { get; set; }
    public double PreTax { get; set; }
    public double Roth { get; set; }
    // Your own contributions inside Roth, reachable at any age.
    public double RothContributions { get; set; }
    public double Hsa { get; set; }
    public double Taxable { get; set; }
    public double TaxableBasis { get; set; }

    // Roth conversions, oldest first, with the age they were made.
    public List<(int Age, double Amount)> Conversions { get; private set; } = [];

    public double Total => Current401k + PreTax + Roth + Hsa + Taxable;

    public Pots Clone()
    {
        var copy = (Pots)MemberwiseClone();
        copy.Conversions = [.. Conversions];
        return copy;
    }

    // The same mix at a different size.
    public Pots Scaled(double factor)
    {
        var copy = Clone();
        copy.Grow(factor);
        copy.RothContributions *= factor;
        copy.TaxableBasis *= factor;
        copy.Conversions = [.. Conversions.Select(c => (c.Age, c.Amount * factor))];
        return copy;
    }

    // Contributions and basis don't move with the market.
    public void Grow(double factor)
    {
        Current401k *= factor;
        PreTax *= factor;
        Roth *= factor;
        Hsa *= factor;
        Taxable *= factor;
    }

    public void Add(Additions additions)
    {
        Current401k += additions.Current401k;
        PreTax += additions.PreTax;
        Roth += additions.Roth;
        RothContributions += additions.RothOwn;
        Hsa += additions.Hsa;
        Taxable += additions.Taxable;
        TaxableBasis += additions.Taxable;
    }

    public void MoveCurrent401kToPreTax()
    {
        PreTax += Current401k;
        Current401k = 0;
    }
}
