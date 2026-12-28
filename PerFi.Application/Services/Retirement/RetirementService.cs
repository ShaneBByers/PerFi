using PerFi.Application.Interfaces;
using PerFi.Application.Services.Insights;
using PerFi.Domain.Entities;
using PerFi.Domain.Entities.Insights;
using PerFi.Domain.Interfaces;
using PerFi.Domain.Results;

namespace PerFi.Application.Services.Retirement;

internal class RetirementService(FinanceDataLoader loader, IRetirementBudgetRepository budgets) : IRetirementService
{
    public async Task<RetirementOverview> GetOverviewAsync(WhatIf? whatIf = null, CancellationToken cancellationToken = default)
        => RetirementCalculator.Overview(await loader.LoadAsync(cancellationToken), whatIf);

    public async Task<RetirementBudget> GetBudgetAsync(CancellationToken cancellationToken = default)
        => RetirementCalculator.Budget(await loader.LoadAsync(cancellationToken));

    public async Task<Result> SaveCategoryBudgetAsync(CategoryBudget budget, CancellationToken cancellationToken = default)
        => Check(budget.YearlyAmount, budget.StartAge, budget.EndAge) is { } error
            ? Result.Failure(error)
            : await budgets.SaveCategoryBudgetAsync(budget, cancellationToken);

    public Task<Result> ResetCategoryBudgetAsync(int transactionCategoryId, CancellationToken cancellationToken = default)
        => budgets.DeleteCategoryBudgetAsync(transactionCategoryId, cancellationToken);

    public async Task<Result<int>> AddExtraExpenseAsync(ExtraExpense expense, CancellationToken cancellationToken = default)
        => Check(expense) is { } error
            ? Result<int>.Failure(error)
            : await budgets.AddExtraExpenseAsync(expense with { Name = expense.Name.Trim() }, cancellationToken);

    public async Task<Result> UpdateExtraExpenseAsync(ExtraExpense expense, CancellationToken cancellationToken = default)
        => Check(expense) is { } error
            ? Result.Failure(error)
            : await budgets.UpdateExtraExpenseAsync(expense with { Name = expense.Name.Trim() }, cancellationToken);

    public Task<Result> DeleteExtraExpenseAsync(int id, CancellationToken cancellationToken = default)
        => budgets.DeleteExtraExpenseAsync(id, cancellationToken);

    private static string? Check(ExtraExpense expense)
        => string.IsNullOrWhiteSpace(expense.Name) || expense.Name.Length > 200
            ? "Name is required, up to 200 characters."
            : Check(expense.YearlyAmount, expense.StartAge, expense.EndAge);

    private static string? Check(decimal amount, int? startAge, int? endAge)
    {
        if (amount < 0)
            return "Amount cannot be negative.";
        if (startAge is < 0 or > 120 || endAge is < 0 or > 120)
            return "Ages must be from 0 to 120.";
        return startAge >= endAge ? "The end age must be after the start age." : null;
    }
}
