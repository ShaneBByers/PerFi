using Microsoft.EntityFrameworkCore;
using PerFi.Domain.Entities;
using PerFi.Domain.Interfaces;
using PerFi.Domain.Results;
using PerFi.Infrastructure.Entities;

namespace PerFi.Infrastructure.Services;

// Category budgets belong to whoever owns the category's group.
internal class RetirementBudgetRepository(PerFiDbContext dbContext, ICurrentUserService currentUserService)
    : IRetirementBudgetRepository
{
    public async Task<IReadOnlyList<CategoryBudget>> GetCategoryBudgetsAsync(CancellationToken cancellationToken = default)
        => await OwnedBudgets()
            .AsNoTracking()
            .OrderBy(b => b.TransactionCategoryId)
            .Select(b => new CategoryBudget(b.TransactionCategoryId, b.YearlyAmount, b.StartAge, b.EndAge))
            .ToListAsync(cancellationToken);

    public async Task<Result> SaveCategoryBudgetAsync(CategoryBudget budget, CancellationToken cancellationToken = default)
    {
        var owned = await dbContext.TransactionCategories.AnyAsync(
            c => c.Id == budget.TransactionCategoryId && c.TransactionCategoryGroup.UserId == currentUserService.UserId,
            cancellationToken);
        if (!owned)
            return Result.Failure($"Transaction category with ID '{budget.TransactionCategoryId}' not found.");

        var entity = await OwnedBudgets().FirstOrDefaultAsync(b => b.TransactionCategoryId == budget.TransactionCategoryId, cancellationToken);
        if (entity is null)
        {
            entity = new RetirementCategoryBudgetEntity { TransactionCategoryId = budget.TransactionCategoryId };
            dbContext.RetirementCategoryBudgets.Add(entity);
        }

        entity.YearlyAmount = budget.YearlyAmount;
        entity.StartAge = budget.StartAge;
        entity.EndAge = budget.EndAge;
        await dbContext.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }

    public async Task<Result> DeleteCategoryBudgetAsync(int transactionCategoryId, CancellationToken cancellationToken = default)
    {
        var entity = await OwnedBudgets().FirstOrDefaultAsync(b => b.TransactionCategoryId == transactionCategoryId, cancellationToken);
        if (entity is null)
            return Result.Failure($"Budget for category '{transactionCategoryId}' not found.");

        dbContext.RetirementCategoryBudgets.Remove(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<IReadOnlyList<ExtraExpense>> GetExtraExpensesAsync(CancellationToken cancellationToken = default)
        => await dbContext.RetirementExtraExpenses
            .AsNoTracking()
            .Where(e => e.UserId == currentUserService.UserId)
            .OrderBy(e => e.Id)
            .Select(e => new ExtraExpense(e.Id, e.Name, e.YearlyAmount, e.StartAge, e.EndAge))
            .ToListAsync(cancellationToken);

    public async Task<Result<int>> AddExtraExpenseAsync(ExtraExpense expense, CancellationToken cancellationToken = default)
    {
        var entity = new RetirementExtraExpenseEntity { UserId = currentUserService.UserId, Name = expense.Name };
        Apply(entity, expense);
        dbContext.RetirementExtraExpenses.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Result<int>.Success(entity.Id);
    }

    public async Task<Result> UpdateExtraExpenseAsync(ExtraExpense expense, CancellationToken cancellationToken = default)
    {
        var entity = await FindExtraAsync(expense.Id, cancellationToken);
        if (entity is null)
            return Result.Failure($"Expense with ID '{expense.Id}' not found.");

        Apply(entity, expense);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<Result> DeleteExtraExpenseAsync(int id, CancellationToken cancellationToken = default)
    {
        var entity = await FindExtraAsync(id, cancellationToken);
        if (entity is null)
            return Result.Failure($"Expense with ID '{id}' not found.");

        dbContext.RetirementExtraExpenses.Remove(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    private IQueryable<RetirementCategoryBudgetEntity> OwnedBudgets()
        => dbContext.RetirementCategoryBudgets
            .Where(b => b.TransactionCategory.TransactionCategoryGroup.UserId == currentUserService.UserId);

    private Task<RetirementExtraExpenseEntity?> FindExtraAsync(int id, CancellationToken cancellationToken)
        => dbContext.RetirementExtraExpenses.FirstOrDefaultAsync(e => e.Id == id && e.UserId == currentUserService.UserId, cancellationToken);

    private static void Apply(RetirementExtraExpenseEntity entity, ExtraExpense expense)
    {
        entity.Name = expense.Name;
        entity.YearlyAmount = expense.YearlyAmount;
        entity.StartAge = expense.StartAge;
        entity.EndAge = expense.EndAge;
    }
}
