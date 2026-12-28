namespace PerFi.Domain.Entities;

public sealed record Goal
{
    public int Id { get; set; }
    public string Name { get; }
    public GoalMeasure Measure { get; }
    public decimal TargetAmount { get; }
    public DateOnly? TargetDate { get; }

    public Goal(string name, GoalMeasure measure, decimal targetAmount, DateOnly? targetDate)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name, nameof(name));

        if (!Enum.IsDefined(measure))
            throw new ArgumentOutOfRangeException(nameof(measure), "Goal measure is not valid.");

        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(targetAmount);

        Name = name.Trim();
        Measure = measure;
        TargetAmount = targetAmount;
        TargetDate = targetDate;
    }
}
