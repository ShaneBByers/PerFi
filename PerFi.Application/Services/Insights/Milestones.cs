using PerFi.Domain.Entities;
using PerFi.Domain.Entities.Insights;

namespace PerFi.Application.Services.Insights;

internal static class Milestones
{
    public static decimal StepFor(MilestoneSeries series) => series switch
    {
        MilestoneSeries.NetWorth => 50_000,
        MilestoneSeries.Invested or MilestoneSeries.Retirement => 25_000,
        _ => 5_000
    };

    public static decimal Value(Ledger ledger, MilestoneSeries series, int index) => series switch
    {
        MilestoneSeries.NetWorth => ledger.Total(index),
        MilestoneSeries.Invested => ledger.Total(index, account => account.IsInvested),
        MilestoneSeries.Retirement => ledger.Total(index, account => account.Group == AccountGroup.Retirement),
        MilestoneSeries.Health => ledger.Total(index, account => account.Group == AccountGroup.Health),
        _ => ledger.Total(index, account => account.Group == AccountGroup.Investing)
    };

    public static int? AgeAt(UserConfiguration? configuration, DateOnly date)
    {
        if (configuration is null)
            return null;

        var age = date.Year - configuration.BirthDate.Year;
        return date < configuration.BirthDate.AddYears(age) ? age - 1 : age;
    }

    // Levels first passed after the first entry, then an estimate for the next one.
    public static IReadOnlyList<MilestoneLevel> Levels(Ledger ledger, UserConfiguration? configuration, MilestoneSeries series)
    {
        if (ledger.Count == 0)
            return [];

        var values = Enumerable.Range(0, ledger.Count).Select(index => Value(ledger, series, index)).ToList();
        var size = StepFor(series);
        var highest = values.Max();
        var reached = new List<(decimal Level, DateOnly Date, bool Estimate)>();

        for (var level = (Math.Floor(values[0] / size) + 1) * size; level <= highest; level += size)
            reached.Add((level, ledger.Dates[values.FindIndex(value => value >= level)], false));

        var next = (Math.Floor(highest / size) + 1) * size;
        var pace = ledger.Pace(index => values[index]);
        if (ledger.DateToReach(next - values[^1], pace) is { } estimate)
            reached.Add((next, estimate, true));

        return
        [
            .. reached.Select((item, i) => new MilestoneLevel(
                item.Level,
                item.Date,
                AgeAt(configuration, item.Date),
                i == 0 ? null : (int)Math.Max(0, Math.Round((item.Date.DayNumber - reached[i - 1].Date.DayNumber) / 30.44)),
                item.Estimate))
        ];
    }
}
