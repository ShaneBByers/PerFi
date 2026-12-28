namespace PerFi.Domain.Entities;

public sealed record Goal
{
    public int Id { get; set; }
    public string Name { get; }
    public GoalMeasure Measure { get; }
    public decimal TargetAmount { get; }
    public DateOnly? TargetDate { get; }
    // Set only for goals about one account.
    public int? AccountId { get; }

    // For a debt payoff the target is the amount still owed, so it can be 0.
    public Goal(string name, GoalMeasure measure, decimal targetAmount, DateOnly? targetDate, int? accountId = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name, nameof(name));

        if (!Enum.IsDefined(measure))
            throw new ArgumentOutOfRangeException(nameof(measure), "Goal measure is not valid.");

        if (measure == GoalMeasure.DebtPayoff)
            ArgumentOutOfRangeException.ThrowIfNegative(targetAmount);
        else
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(targetAmount);

        if (IsAboutOneAccount(measure) && accountId is not > 0)
            throw new ArgumentException("Choose an account.", nameof(accountId));

        Name = name.Trim();
        Measure = measure;
        TargetAmount = targetAmount;
        TargetDate = targetDate;
        AccountId = IsAboutOneAccount(measure) ? accountId : null;
    }

    public static bool IsAboutOneAccount(GoalMeasure measure)
        => measure is GoalMeasure.AccountBalance or GoalMeasure.DebtPayoff;

    // Debt payoffs are for debts; account balance goals are for everything else.
    public static bool Fits(GoalMeasure measure, AccountKind kind)
        => !IsAboutOneAccount(measure)
            || (measure == GoalMeasure.DebtPayoff) == (kind is AccountKind.Mortgage or AccountKind.Loan or AccountKind.CreditCard);
}
