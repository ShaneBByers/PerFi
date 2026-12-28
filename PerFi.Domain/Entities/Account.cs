namespace PerFi.Domain.Entities;

public sealed record Account
{
    public int Id { get; set; }
    public string Name { get; }
    public AccountKind Kind { get; }
    public int InstitutionId { get; set; }
    public int DisplayOrder { get; set; }
    public TaxTreatment? TaxTreatment { get; set; }
    // From this date the account counts as 0. Null while the account is open.
    public DateOnly? ClosedDate { get; set; }
    // Share held in stocks now, in whole percents. Null when not entered.
    public decimal? StockPercentage { get; set; }

    public Account(string name, AccountKind kind)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name, nameof(name));

        if (!Enum.IsDefined(kind))
            throw new ArgumentOutOfRangeException(nameof(kind), "Account kind must be a valid kind.");

        Name = name.Trim();
        Kind = kind;
    }

    public Account(int id, string name, AccountKind kind, int institutionId = 0)
        : this(name, kind)
    {
        Id = id;
        InstitutionId = institutionId;
    }
}