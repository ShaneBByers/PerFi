using PerFi.Application.Services.Retirement;
using PerFi.Domain.Entities;
using PerFi.Domain.Entities.Insights;
using PerFi.Domain.Results;

namespace PerFi.Application.Interfaces;

public interface IRetirementService
{
    Task<RetirementOverview> GetOverviewAsync(WhatIf? whatIf = null, CancellationToken cancellationToken = default);
    Task<RetirementBudget> GetBudgetAsync(CancellationToken cancellationToken = default);
    Task<Result> SaveCategoryBudgetAsync(CategoryBudget budget, CancellationToken cancellationToken = default);
    Task<Result> ResetCategoryBudgetAsync(int transactionCategoryId, CancellationToken cancellationToken = default);
    Task<Result<int>> AddExtraExpenseAsync(ExtraExpense expense, CancellationToken cancellationToken = default);
    Task<Result> UpdateExtraExpenseAsync(ExtraExpense expense, CancellationToken cancellationToken = default);
    Task<Result> DeleteExtraExpenseAsync(int id, CancellationToken cancellationToken = default);
}
