using PerFi.Domain.Entities;

namespace PerFi.API.Requests;

public sealed record SaveGoalRequest(string Name, GoalMeasure Measure, decimal TargetAmount, DateOnly? TargetDate, int? AccountId = null);
