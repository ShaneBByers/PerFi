namespace PerFi.Blazor.Services;

// View choices that should survive moving between screens.
public sealed class ViewState
{
    public string Range { get; private set; } = "1";

    public bool SeparateCharts { get; set; }

    public HashSet<string> HiddenSeries { get; } = [];

    // Savings is background information, so it starts collapsed.
    public HashSet<string> ClosedGroups { get; } = ["Savings"];

    public event Action? RangeChanged;

    public void SetRange(string range)
    {
        var next = range.Trim().ToLowerInvariant();
        if (next != "ytd" && next != "all" && !(int.TryParse(next, out var entries) && entries > 0))
            next = "1";

        if (next == Range)
            return;

        Range = next;
        RangeChanged?.Invoke();
    }

    public static void Toggle(HashSet<string> set, string key)
    {
        if (!set.Remove(key))
            set.Add(key);
    }
}
