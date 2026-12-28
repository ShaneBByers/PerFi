namespace PerFi.Domain.Entities.Insights;

// Estimate is null when already reached or not moving towards it. OnTrack is null without a target date.
public sealed record GoalProgress(
    int Id,
    string Name,
    GoalMeasure Measure,
    decimal TargetAmount,
    DateOnly? TargetDate,
    decimal Current,
    decimal Percent,
    bool Reached,
    DateOnly? Estimate,
    bool? OnTrack,
    int? AccountId,
    string? AccountName);
