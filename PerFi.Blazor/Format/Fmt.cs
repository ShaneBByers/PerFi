using System.Globalization;

namespace PerFi.Blazor.Format;

public static class Fmt
{
    public const string None = "—";

    private static readonly CultureInfo Culture = CultureInfo.GetCultureInfo("en-US");

    private static decimal Round(decimal value) => Math.Round(value, MidpointRounding.AwayFromZero);

    public static string Money(decimal value)
    {
        var rounded = Round(value);
        return (rounded < 0 ? "−$" : "$") + Math.Abs(rounded).ToString("N0", Culture);
    }

    public static string Money(decimal? value) => value is null ? None : Money(value.Value);

    public static string Delta(decimal value) => (Round(value) > 0 ? "+" : string.Empty) + Money(value);

    public static string Delta(decimal? value) => value is null ? None : Delta(value.Value);

    public static string Short(decimal value)
    {
        var size = Math.Abs(value);
        var sign = value < 0 && Round(size) != 0 ? "−" : string.Empty;

        if (size >= 1_000_000)
            return $"{sign}${(size / 1_000_000).ToString(size >= 10_000_000 ? "0.#" : "0.##", Culture)}M";
        if (size >= 1_000)
            return $"{sign}${(size / 1_000).ToString("0.#", Culture)}k";

        return $"{sign}${Round(size).ToString("0", Culture)}";
    }

    // A percentage change, always signed.
    public static string Percent(decimal? value) => value is null
        ? None
        : $"{(value > 0 ? "+" : value < 0 ? "−" : string.Empty)}{Math.Abs(value.Value).ToString("0.0", Culture)}%";

    public static string Rate(decimal? value) => value is null ? None : $"{value.Value.ToString("0.0", Culture)}%";

    public static string Tone(decimal value) => Round(value) > 0 ? "up" : Round(value) < 0 ? "down" : "muted";

    public static string Tone(decimal? value) => value is null ? "muted" : Tone(value.Value);

    public static string Date(DateOnly date) => date.ToString("MMM d", Culture);

    public static string FullDate(DateOnly date) => date.ToString("MMM d, yyyy", Culture);

    public static string Month(DateOnly date) => date.ToString("MMM ’yy", Culture);

    public static string MonthName(DateOnly date) => date.ToString("MMM", Culture);

    public static string Number(decimal value) => value.ToString("0.####", CultureInfo.InvariantCulture);

    // Reads what a person types, such as "$1,200.50". Returns false for blank or unreadable text.
    public static bool TryReadAmount(string? text, out decimal amount)
    {
        var cleaned = (text ?? string.Empty).Replace("$", string.Empty).Replace(",", string.Empty).Replace("−", "-").Trim();
        return decimal.TryParse(cleaned, NumberStyles.Number, CultureInfo.InvariantCulture, out amount);
    }
}
