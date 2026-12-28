using PerFi.Application.Services.Insights;
using PerFi.Domain.Entities;
using PerFi.Domain.Entities.Insights;

namespace PerFi.Application.Services.Retirement;

// "Today" is the last 12 months of spending. Retired amounts default to it until edited.
internal static class BudgetCalculator
{
    public static IReadOnlyList<(TransactionCategory Category, BudgetLine Line)> Lines(FinanceData data)
    {
        var from = data.Today.AddYears(-1);
        var spent = data.Transactions
            .Where(t => t.Amount < 0 && t.Date > from && t.Date <= data.Today)
            .GroupBy(t => t.Category.Id)
            .ToDictionary(g => g.Key, g => -g.Sum(t => t.Amount));
        var custom = data.CategoryBudgets.ToDictionary(b => b.TransactionCategoryId);

        return [.. data.Categories
            .Where(c => spent.ContainsKey(c.Id) || custom.ContainsKey(c.Id))
            .Select(c =>
            {
                var today = spent.GetValueOrDefault(c.Id);
                return custom.TryGetValue(c.Id, out var budget)
                    ? (c, new BudgetLine(c.Id, c.Name, today, budget.YearlyAmount, true, budget.StartAge, budget.EndAge))
                    : (c, new BudgetLine(c.Id, c.Name, today, today, false, null, null));
            })];
    }

    // Yearly spending that applies at an age. An end age is not included.
    public static Func<int, decimal> SpendingByAge(FinanceData data)
    {
        var items = Lines(data).Select(l => (Amount: l.Line.Retired, l.Line.StartAge, l.Line.EndAge))
            .Concat(data.ExtraExpenses.Select(e => (Amount: e.YearlyAmount, e.StartAge, e.EndAge)))
            .ToList();

        return age => items
            .Where(i => AppliesAt(age, i.StartAge, i.EndAge))
            .Sum(i => i.Amount);
    }

    public static int MonthsOfData(FinanceData data)
    {
        if (data.Transactions.Count == 0)
            return 0;

        var first = data.Transactions.Min(t => t.Date);
        var months = (data.Today.Year - first.Year) * 12 + data.Today.Month - first.Month + 1;
        return Math.Clamp(months, 0, 12);
    }

    public static RetirementBudget Build(
        FinanceData data, int retirementAge, EnginePlan? plan, Pots? atRetirement, IReadOnlyList<string> untaxed)
    {
        var lines = Lines(data);
        var retired = SpendingByAge(data)(retirementAge);

        var groups = lines
            .GroupBy(l => l.Category.Group.Id)
            .Select(g => (Definition: data.CategoryGroups.FirstOrDefault(c => c.Id == g.Key) ?? g.First().Category.Group, Items: g.ToList()))
            .OrderBy(g => g.Definition.DisplayOrder)
            .ThenBy(g => g.Definition.Name, StringComparer.OrdinalIgnoreCase)
            .Select(g => new BudgetGroup(
                g.Definition.Name,
                g.Items.Sum(i => i.Line.Today),
                g.Items.Where(i => AppliesAt(retirementAge, i.Line.StartAge, i.Line.EndAge)).Sum(i => i.Line.Retired),
                [.. g.Items.OrderBy(i => i.Category.DisplayOrderInGroup).Select(i => i.Line)]))
            .ToList();

        RetirementIncome? income = null;
        if (plan is not null && atRetirement is not null)
        {
            var gross = RetirementCalculator.Money(atRetirement.Total) * data.Assumptions.WithdrawalRatePercentage / 100;
            var year = RetirementEngine.FirstYear(plan, atRetirement, 0, (double)gross);
            var tax = RetirementCalculator.Money(year.Tax);
            var penalty = RetirementCalculator.Money(year.Penalty);
            var benefit = retirementAge >= data.Assumptions.SocialSecurityStartAge ? data.Assumptions.SocialSecurityAnnualAmount : 0;
            var after = gross + benefit - tax - penalty;
            income = new RetirementIncome(
                gross, benefit, tax, penalty, after, after - retired, after > 0 ? retired / after * 100 : null, untaxed);
        }

        return new RetirementBudget(
            retirementAge,
            MonthsOfData(data),
            lines.Sum(l => l.Line.Today),
            retired,
            income,
            groups,
            data.ExtraExpenses);
    }

    private static bool AppliesAt(int age, int? startAge, int? endAge)
        => (startAge is null || age >= startAge) && (endAge is null || age < endAge);
}
