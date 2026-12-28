using PerFi.Domain.Entities;
using PerFi.Domain.Results;

namespace PerFi.Domain.Interfaces;

public interface IRetirementBudgetRepository
{
    Task<IReadOnlyList<CategoryBudget>> GetCategoryBudgetsAsync(CancellationToken cancellationToken = default);
    Task<Result> SaveCategoryBudgetAsync(CategoryBudget budget, CancellationToken cancellationToken = default);
    Task<Result> DeleteCategoryBudgetAsync(int transactionCategoryId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ExtraExpense>> GetExtraExpensesAsync(CancellationToken cancellationToken = default);
    Task<Result<int>> AddExtraExpenseAsync(ExtraExpense expense, CancellationToken cancellationToken = default);
    Task<Result> UpdateExtraExpenseAsync(ExtraExpense expense, CancellationToken cancellationToken = default);
    Task<Result> DeleteExtraExpenseAsync(int id, CancellationToken cancellationToken = default);
}
