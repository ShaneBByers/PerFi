using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using PerFi.Domain.Entities;
using PerFi.Infrastructure;
using PerFi.Infrastructure.Entities;
using PerFi.Infrastructure.Services;
using PerFi.Tests.Shared;
using Xunit;

namespace PerFi.Tests.Infrastructure.Integration;

public sealed class RetirementBudgetRepositoryTests
{
    private const string OtherUserId = "other-user";

    [Fact]
    public async Task CategoryBudgetsAndExtras_AreLimitedToTheirOwner()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<PerFiDbContext>().UseSqlite(connection).Options;
        await using var dbContext = new PerFiDbContext(options);
        await dbContext.Database.EnsureCreatedAsync();

        dbContext.Users.Add(new ApplicationUser { Id = FakeCurrentUserService.DefaultUserId, UserName = "test-user" });
        dbContext.Users.Add(new ApplicationUser { Id = OtherUserId, UserName = "other" });
        var group = new TransactionCategoryGroupEntity
        {
            Id = 1, Name = "Home", UserId = OtherUserId, DisplayOrder = 0, TransactionCategories = []
        };
        dbContext.TransactionCategoryGroups.Add(group);
        dbContext.TransactionCategories.Add(new TransactionCategoryEntity
        {
            Id = 1, Name = "Rent", DisplayOrderInGroup = 0, TransactionCategoryGroupId = 1,
            TransactionCategoryGroup = group, Transactions = []
        });
        await dbContext.SaveChangesAsync();

        var owner = new RetirementBudgetRepository(dbContext, new FakeCurrentUserService(OtherUserId));
        var other = new RetirementBudgetRepository(dbContext, new FakeCurrentUserService());

        Assert.True((await owner.SaveCategoryBudgetAsync(new CategoryBudget(1, 100, null, 65))).IsSuccess);
        var extra = (await owner.AddExtraExpenseAsync(new ExtraExpense(0, "Health", 500, null, null))).Value;

        Assert.True((await other.SaveCategoryBudgetAsync(new CategoryBudget(1, 0, null, null))).IsFailure);
        Assert.True((await other.DeleteCategoryBudgetAsync(1)).IsFailure);
        Assert.True((await other.UpdateExtraExpenseAsync(new ExtraExpense(extra, "Mine", 1, null, null))).IsFailure);
        Assert.True((await other.DeleteExtraExpenseAsync(extra)).IsFailure);
        Assert.Empty(await other.GetCategoryBudgetsAsync());
        Assert.Empty(await other.GetExtraExpensesAsync());

        Assert.Equal(new CategoryBudget(1, 100, null, 65), Assert.Single(await owner.GetCategoryBudgetsAsync()));
        Assert.Equal("Health", Assert.Single(await owner.GetExtraExpensesAsync()).Name);
    }
}
