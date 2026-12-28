using PerFi.Domain.Entities;

namespace PerFi.Application.Commands;

public sealed record SaveGoalCommand(
    string Name, GoalMeasure Measure, decimal TargetAmount, DateOnly? TargetDate, int? AccountId = null);
