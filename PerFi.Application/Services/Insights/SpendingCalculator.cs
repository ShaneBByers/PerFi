using PerFi.Domain.Entities;
using PerFi.Domain.Entities.Insights;

namespace PerFi.Application.Services.Insights;

// Spending is money out: transactions with a negative amount, on their date.
internal static class SpendingCalculator
{
    private const int UsualMonths = 3;
    private const int RecentMonths = 6;

    public static SpendingSummary Summary(FinanceData data, DateOnly? requestedMonth)
    {
        var spending = data.Transactions.Where(t => t.Amount < 0).ToList();
        if (spending.Count == 0)
            return new SpendingSummary(null, [], 0, null, null, []);

        var first = MonthOf(spending.Min(t => t.Date));
        var latest = MonthOf(spending.Max(t => t.Date));
        var month = requestedMonth is { } requested ? MonthOf(requested) : latest;

        var months = new List<DateOnly>();
        for (var m = latest; m >= first; m = m.AddMonths(-1))
            months.Add(m);

        var byCategory = spending
            .GroupBy(t => t.Category.Id)
            .ToDictionary(
                group => group.Key,
                group => group.GroupBy(t => MonthOf(t.Date)).ToDictionary(g => g.Key, g => -g.Sum(t => t.Amount)));

        var categories = data.Categories.Where(c => byCategory.ContainsKey(c.Id)).ToList();

        var groups = categories
            .GroupBy(category => category.Group.Id)
            .Select(group =>
            {
                var shown = group
                    .Select(category => (Category: category, Line: Line(byCategory[category.Id], month, first)))
                    .Where(item => item.Line.Amount > 0 || item.Line.Usual > 0)
                    .OrderByDescending(item => item.Line.Amount)
                    .ThenBy(item => item.Category.DisplayOrderInGroup)
                    .ToList();

                var totals = new Dictionary<DateOnly, decimal>();
                foreach (var (key, amount) in shown.SelectMany(item => byCategory[item.Category.Id]))
                    totals[key] = totals.GetValueOrDefault(key) + amount;

                var definition = data.CategoryGroups.FirstOrDefault(g => g.Id == group.Key) ?? group.First().Group;

                return (Definition: definition, Shown: shown, Summary: Line(totals, month, first));
            })
            .Where(group => group.Shown.Count > 0)
            .OrderBy(group => group.Definition.DisplayOrder)
            .ThenBy(group => group.Definition.Name, StringComparer.OrdinalIgnoreCase)
            .Select(group => new SpendingGroup(
                group.Definition.Id,
                group.Definition.Name,
                group.Summary,
                [.. group.Shown.Select(item => new SpendingCategory(item.Category.Id, item.Category.Name, item.Line))]))
            .ToList();

        var overall = new Dictionary<DateOnly, decimal>();
        foreach (var (key, amount) in byCategory.Values.SelectMany(v => v))
            overall[key] = overall.GetValueOrDefault(key) + amount;
        var total = Line(overall, month, first);

        return new SpendingSummary(month, months, total.Amount, total.Usual, total.Difference, groups);
    }

    // The categories furthest from usual, either way.
    public static IReadOnlyList<SpendingMover> Movers(SpendingSummary summary, int count)
        => [.. summary.Groups
            .SelectMany(g => g.Categories)
            .Where(c => c.Summary.Difference is not null)
            .OrderByDescending(c => Math.Abs(c.Summary.Difference!.Value))
            .Take(count)
            .Select(c => new SpendingMover(c.Name, c.Summary.Amount, c.Summary.Difference!.Value))];

    // Usual is the average of up to three months before, counting only months since spending was first recorded.
    private static SpendingLine Line(IReadOnlyDictionary<DateOnly, decimal> amounts, DateOnly month, DateOnly first)
    {
        var amount = amounts.GetValueOrDefault(month);
        var before = Enumerable.Range(1, UsualMonths)
            .Select(i => month.AddMonths(-i))
            .Where(m => m >= first)
            .ToList();
        decimal? usual = before.Count == 0 ? null : before.Sum(m => amounts.GetValueOrDefault(m)) / before.Count;

        var recent = Enumerable.Range(0, RecentMonths)
            .Select(i => month.AddMonths(i - RecentMonths + 1))
            .Where(m => m >= first)
            .Select(m => new DatedValue(m, amounts.GetValueOrDefault(m)))
            .ToList();

        return new SpendingLine(amount, usual, usual is null ? null : amount - usual, recent);
    }

    private static DateOnly MonthOf(DateOnly date) => new(date.Year, date.Month, 1);
}
