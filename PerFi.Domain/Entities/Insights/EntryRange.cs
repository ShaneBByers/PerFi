namespace PerFi.Domain.Entities.Insights;

// What the latest entry is compared against: N entries back, the start of its year, or the first entry.
public sealed record EntryRange
{
    public static readonly EntryRange Default = new(1, false, false);

    private EntryRange(int entries, bool isYearToDate, bool isAll)
    {
        Entries = entries;
        IsYearToDate = isYearToDate;
        IsAll = isAll;
    }

    public int Entries { get; }
    public bool IsYearToDate { get; }
    public bool IsAll { get; }

    public static bool TryParse(string? text, out EntryRange range)
    {
        range = Default;
        if (string.IsNullOrWhiteSpace(text))
            return true;

        if (text.Equals("ytd", StringComparison.OrdinalIgnoreCase))
            range = new EntryRange(0, true, false);
        else if (text.Equals("all", StringComparison.OrdinalIgnoreCase))
            range = new EntryRange(0, false, true);
        else if (int.TryParse(text, out var entries) && entries > 0)
            range = new EntryRange(entries, false, false);
        else
            return false;

        return true;
    }
}
