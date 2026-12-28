using PerFi.Domain.Entities;
using PerFi.Domain.Entities.Insights;

namespace PerFi.Application.Services.Insights;

internal static class GoalCalculator
{
    public static IReadOnlyList<GoalProgress> Progress(FinanceData data, Ledger ledger)
        => [.. data.Goals.Select(goal => Progress(ledger, goal))];

    private static GoalProgress Progress(Ledger ledger, Goal goal)
    {
        var current = ledger.Count == 0 ? 0 : Milestones.Value(ledger, goal.Measure, ledger.Last);
        var reached = current >= goal.TargetAmount;

        DateOnly? estimate = null;
        if (!reached && ledger.Count > 0)
            estimate = ledger.DateToReach(goal.TargetAmount - current, ledger.Pace(index => Milestones.Value(ledger, goal.Measure, index)));

        bool? onTrack = goal.TargetDate is { } target
            ? reached || estimate <= target
            : null;

        return new GoalProgress(goal.Id, goal.Name, goal.Measure, goal.TargetAmount, goal.TargetDate,
            current, current / goal.TargetAmount * 100, reached, estimate, onTrack);
    }
}
