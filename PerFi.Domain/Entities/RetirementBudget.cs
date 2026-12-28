namespace PerFi.Domain.Entities;

// What a transaction category is expected to cost each year in retirement, between optional ages.
public sealed record CategoryBudget(int TransactionCategoryId, decimal YearlyAmount, int? StartAge, int? EndAge);

// A retirement cost that has no transaction category, such as health insurance. EndAge is not included.
public sealed record ExtraExpense(int Id, string Name, decimal YearlyAmount, int? StartAge, int? EndAge);
