using PerFi.Domain.Entities;
using PerFi.Domain.Entities.Insights;

namespace PerFi.Application.Services.Insights;

internal static class GoalCalculator
{
    public static IReadOnlyList<GoalProgress> Progress(FinanceData data, Ledger ledger)
    {
        var accounts = ledger.Accounts.ToDictionary(account => account.Id);
        return
        [
            .. data.Goals.Select(goal => goal.Measure == GoalMeasure.DebtPayoff
                ? Payoff(ledger, goal, Name(accounts, goal))
                : Balance(ledger, goal, Name(accounts, goal)))
        ];
    }

    private static string? Name(IReadOnlyDictionary<int, LedgerAccount> accounts, Goal goal)
        => goal.AccountId is { } id && accounts.TryGetValue(id, out var account) ? account.Name : null;

    private static decimal Value(Ledger ledger, Goal goal, int index) => goal.Measure switch
    {
        GoalMeasure.HSA => ledger.Total(index, account => account.Group == AccountGroup.HSA),
        GoalMeasure.Brokerage => ledger.Total(index, account => account.Group == AccountGroup.Brokerage),
        GoalMeasure.Savings => ledger.Total(index, account => account.Group == AccountGroup.Savings),
        GoalMeasure.AccountBalance => ledger.Balance(index, goal.AccountId!.Value),
        _ => Milestones.Value(ledger, goal.Measure, index)
    };

    private static GoalProgress Balance(Ledger ledger, Goal goal, string? accountName)
    {
        var current = ledger.Count == 0 ? 0 : Value(ledger, goal, ledger.Last);
        var reached = current >= goal.TargetAmount;

        DateOnly? estimate = null;
        if (!reached && ledger.Count > 0)
            estimate = ledger.DateToReach(goal.TargetAmount - current, ledger.Pace(index => Value(ledger, goal, index)));

        return Result(goal, accountName, current, current / goal.TargetAmount * 100, reached, estimate);
    }

    // Balances of debts are negative. Progress runs from the most ever owed down to the target.
    private static GoalProgress Payoff(Ledger ledger, Goal goal, string? accountName)
    {
        var id = goal.AccountId!.Value;
        if (ledger.Count == 0 || !ledger.IsTracked(ledger.Last, id))
            return Result(goal, accountName, 0, 0, false, null);

        decimal Owed(int index) => Math.Max(0, -ledger.Balance(index, id));

        var current = Owed(ledger.Last);
        var most = Enumerable.Range(0, ledger.Count).Max(Owed);
        var reached = current <= goal.TargetAmount;
        var percent = reached ? 100
            : most > goal.TargetAmount ? Math.Clamp((most - current) / (most - goal.TargetAmount) * 100, 0, 100)
            : 0;
        var estimate = reached ? null : ledger.DateToReach(current - goal.TargetAmount, ledger.Pace(index => -Owed(index)));

        return Result(goal, accountName, current, percent, reached, estimate);
    }

    private static GoalProgress Result(
        Goal goal, string? accountName, decimal current, decimal percent, bool reached, DateOnly? estimate)
    {
        bool? onTrack = goal.TargetDate is { } target
            ? reached || estimate <= target
            : null;

        return new GoalProgress(goal.Id, goal.Name, goal.Measure, goal.TargetAmount, goal.TargetDate,
            current, percent, reached, estimate, onTrack, goal.AccountId, accountName);
    }
}
