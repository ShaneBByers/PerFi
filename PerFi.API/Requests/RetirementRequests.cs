namespace PerFi.API.Requests;

public sealed record SaveBudgetRequest(decimal YearlyAmount, int? StartAge, int? EndAge);

public sealed record SaveExtraExpenseRequest(string? Name, decimal YearlyAmount, int? StartAge, int? EndAge);
