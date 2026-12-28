using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using PerFi.Blazor.Format;

namespace PerFi.Blazor.Components.Charts;

public sealed record ChartKey(string Name, string Color);

public sealed record ChartColumn(string Label, string Title, IReadOnlyList<decimal> Values, IReadOnlyList<(string Name, string Value)>? Extra = null);

// Null values leave a gap.
public sealed record ChartLine(string Name, string Color, IReadOnlyList<decimal?> Values, bool Dashed = false);

public sealed record AgeSeries(string Name, string Color, IReadOnlyList<(decimal Age, decimal Value)> Points, bool Dashed = false);

public sealed record AgeMarker(decimal Age, string Text);

public sealed record ValueMarker(decimal Value, string Text, string Color);

internal sealed record TipRow(string Name, string Value, string? Color = null);

// Scales, grid lines and hover targets shared by every chart. All text is encoded before it reaches markup.
internal sealed class ChartFrame
{
    public const int Left = 60, Right = 10, Top = 12, Bottom = 24;

    private readonly double _low;
    private readonly double _high;

    public ChartFrame(double min, double max, double width, double height, Func<decimal, string>? axis = null)
    {
        Width = width;
        Height = height;
        axis ??= Fmt.Short;

        var step = NiceStep(max - min == 0 ? 1 : max - min);
        _low = Math.Floor(min / step) * step;
        _high = Math.Ceiling(max / step) * step;
        if (_high <= _low)
            _high = _low + step;

        for (var value = _low; value <= _high + step / 2; value += step)
        {
            var strong = Math.Abs(value) < step / 2;
            var y = N(Y(value));
            Body.Append($"<line x1=\"{Left}\" x2=\"{N(Width - Right)}\" y1=\"{y}\" y2=\"{y}\" stroke=\"rgba(132,160,204,{(strong ? ".7" : ".14")})\"/>");
            Body.Append($"<text x=\"{Left - 8}\" y=\"{N(Y(value) + 4)}\" text-anchor=\"end\">{Encode(axis((decimal)Math.Round(value, 4)))}</text>");
        }
    }

    public double Width { get; }
    public double Height { get; }
    public double PlotWidth => Width - Left - Right;
    public double PlotHeight => Height - Top - Bottom;
    public StringBuilder Body { get; } = new();

    public double Y(double value) => Top + (_high - value) / (_high - _low) * PlotHeight;

    public double Spread(int index, int count) => Left + index / (double)Math.Max(1, count - 1) * PlotWidth;

    public void XLabel(double x, string text, string anchor = "middle")
        => Body.Append($"<text x=\"{N(x)}\" y=\"{N(Height - 6)}\" text-anchor=\"{anchor}\">{Encode(text)}</text>");

    // A full-height strip per point: hovering or tapping it shows every value there.
    public void Hit(double x, double width, string title, IEnumerable<TipRow> rows)
    {
        var tip = JsonSerializer.Serialize(new { t = title, r = rows.Select(row => new[] { row.Name, row.Value, row.Color ?? string.Empty }) });
        Body.Append($"<g class=\"hit\" data-tip=\"{Encode(tip)}\"><rect x=\"{N(x - width / 2)}\" y=\"{Top}\" width=\"{N(width)}\" height=\"{N(PlotHeight)}\" fill=\"transparent\"/><line x1=\"{N(x)}\" x2=\"{N(x)}\" y1=\"{Top}\" y2=\"{N(Top + PlotHeight)}\"/></g>");
    }

    public void Polyline(IEnumerable<(double X, double Y)> points, string color, bool dashed = false, string? clip = null, double width = 3)
        => Body.Append($"<polyline points=\"{Points(points)}\" fill=\"none\" stroke=\"{Encode(color)}\" stroke-width=\"{N(width)}\"{(dashed ? " stroke-dasharray=\"7 4\"" : string.Empty)}{(clip is null ? string.Empty : $" clip-path=\"url(#{clip})\"")}/>");

    public string Svg(string label)
        => $"<svg viewBox=\"0 0 {N(Width)} {N(Height)}\" role=\"img\" aria-label=\"{Encode(label)}\">{Body}</svg>";

    public static string Points(IEnumerable<(double X, double Y)> points)
        => string.Join(' ', points.Select(point => $"{N(point.X)},{N(point.Y)}"));

    public static string N(double value) => Math.Round(value, 2).ToString(CultureInfo.InvariantCulture);

    public static string Encode(string text) => HtmlEncoder.Default.Encode(text);

    private static double NiceStep(double range)
    {
        var raw = range / 4;
        var magnitude = Math.Pow(10, Math.Floor(Math.Log10(raw)));
        return new[] { 1, 2, 2.5, 5, 10 }.Select(m => m * magnitude).First(step => step >= raw);
    }
}
