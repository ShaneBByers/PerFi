using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using PerFi.Domain.Entities;
using PerFi.Infrastructure;
using PerFi.Infrastructure.Entities;
using PerFi.Infrastructure.Services;
using PerFi.Tests.Shared;
using Xunit;

namespace PerFi.Tests.Infrastructure.Integration;

public sealed class TransactionCategoryRepositoryTests
{
    private static async Task<DbContextOptions<PerFiDbContext>> CreateSeededOptionsAsync(Func<PerFiDbContext, Task> seed)
    {
        var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();

        var options = new DbContextOptionsBuilder<PerFiDbContext>().UseSqlite(connection).Options;

        await using var setupContext = new PerFiDbContext(options);
        await setupContext.Database.EnsureCreatedAsync();
        setupContext.Users.Add(new ApplicationUser { Id = FakeCurrentUserService.DefaultUserId, UserName = "test-user" });
        await seed(setupContext);
        await setupContext.SaveChangesAsync();

        return options;
    }

    private static TransactionCategoryGroupEntity SeedGroup(
        PerFiDbContext dbContext,
        int id = 1,
        string name = "Expenses",
        string userId = FakeCurrentUserService.DefaultUserId)
    {
        var group = new TransactionCategoryGroupEntity
        {
            Id = id,
            Name = name,
            UserId = userId,
            DisplayOrder = id,
            TransactionCategories = []
        };
        dbContext.TransactionCategoryGroups.Add(group);
        return group;
    }

    private static void SeedCategory(PerFiDbContext dbContext, TransactionCategoryGroupEntity group, int id, string name, int displayOrder)
        => dbContext.TransactionCategories.Add(new TransactionCategoryEntity
        {
            Id = id,
            Name = name,
            DisplayOrderInGroup = displayOrder,
            TransactionCategoryGroupId = group.Id,
            TransactionCategoryGroup = group,
            Transactions = []
        });

    [Fact]
    public async Task AddTransactionCategoryAsync_WithMissingGroup_ReturnsFailure()
    {
        var options = await CreateSeededOptionsAsync(_ => Task.CompletedTask);
        await using var dbContext = new PerFiDbContext(options);
        var repository = new TransactionCategoryRepository(dbContext, new FakeCurrentUserService());

        var result = await repository.AddTransactionCategoryAsync(new TransactionCategory(
            "Groceries",
            new TransactionCategoryGroup(99, "Unknown")), 99);

        Assert.True(result.IsFailure);
        Assert.Contains("Transaction category group with ID", result.Error);
    }

    [Fact]
    public async Task AddTransactionCategoryAsync_WithValidGroup_ReturnsSuccessAndAssignsDisplayOrder()
    {
        var options = await CreateSeededOptionsAsync(dbContext =>
        {
            SeedGroup(dbContext);
            return Task.CompletedTask;
        });

        await using var dbContext = new PerFiDbContext(options);
        var repository = new TransactionCategoryRepository(dbContext, new FakeCurrentUserService());

        var result = await repository.AddTransactionCategoryAsync(new TransactionCategory(
            "Groceries",
            new TransactionCategoryGroup(1, "Expenses")), 1);

        Assert.True(result.IsSuccess);
        var created = await repository.GetTransactionCategoryByIdAsync(result.Value);
        Assert.NotNull(created);
        Assert.Equal(1, created!.DisplayOrderInGroup);
    }

    [Fact]
    public async Task GetTransactionCategoryByIdAsync_ForOtherUser_ReturnsNull()
    {
        var options = await CreateSeededOptionsAsync(dbContext =>
        {
            dbContext.Users.Add(new ApplicationUser { Id = "other-user", UserName = "other" });
            var group = SeedGroup(dbContext, name: "Other Group", userId: "other-user");
            SeedCategory(dbContext, group, 1, "Other Category", 1);
            return Task.CompletedTask;
        });

        await using var dbContext = new PerFiDbContext(options);
        var repository = new TransactionCategoryRepository(dbContext, new FakeCurrentUserService());

        var result = await repository.GetTransactionCategoryByIdAsync(1);

        Assert.Null(result);
    }

    [Fact]
    public async Task ListingAndDeleting_IgnoreAnotherUsersCategories()
    {
        var options = await CreateSeededOptionsAsync(dbContext =>
        {
            dbContext.Users.Add(new ApplicationUser { Id = "other-user", UserName = "other" });
            SeedCategory(dbContext, SeedGroup(dbContext), 1, "Mine", 1);
            SeedCategory(dbContext, SeedGroup(dbContext, 2, "Other Group", "other-user"), 2, "Theirs", 1);
            return Task.CompletedTask;
        });

        await using var dbContext = new PerFiDbContext(options);
        var repository = new TransactionCategoryRepository(dbContext, new FakeCurrentUserService());

        var categories = await repository.GetAllTransactionCategoriesAsync();
        var deleted = await repository.DeleteTransactionCategoryAsync(2);

        Assert.Equal("Mine", Assert.Single(categories).Name);
        Assert.True(deleted.IsFailure);
        Assert.Equal(2, await dbContext.TransactionCategories.CountAsync());
    }

    [Fact]
    public async Task UpdateTransactionCategoryAsync_WhenMissing_ReturnsFailure()
    {
        var options = await CreateSeededOptionsAsync(dbContext =>
        {
            SeedGroup(dbContext);
            return Task.CompletedTask;
        });

        await using var dbContext = new PerFiDbContext(options);
        var repository = new TransactionCategoryRepository(dbContext, new FakeCurrentUserService());

        var result = await repository.UpdateTransactionCategoryAsync(new TransactionCategory(
            99,
            "Groceries",
            new TransactionCategoryGroup(1, "Expenses")), 1);

        Assert.True(result.IsFailure);
    }

    [Fact]
    public async Task UpdateTransactionCategoryAsync_WithMissingGroup_ReturnsFailure()
    {
        var options = await CreateSeededOptionsAsync(dbContext =>
        {
            SeedCategory(dbContext, SeedGroup(dbContext), 1, "Groceries", 1);
            return Task.CompletedTask;
        });

        await using var dbContext = new PerFiDbContext(options);
        var repository = new TransactionCategoryRepository(dbContext, new FakeCurrentUserService());

        var result = await repository.UpdateTransactionCategoryAsync(new TransactionCategory(
            1,
            "Rent",
            new TransactionCategoryGroup(99, "Missing")), 99);

        Assert.True(result.IsFailure);
        Assert.Contains("Transaction category group with ID", result.Error);
    }

    [Fact]
    public async Task UpdateTransactionCategoryAsync_WithValidData_UpdatesName()
    {
        var options = await CreateSeededOptionsAsync(dbContext =>
        {
            SeedCategory(dbContext, SeedGroup(dbContext), 1, "Groceries", 1);
            return Task.CompletedTask;
        });

        await using var dbContext = new PerFiDbContext(options);
        var repository = new TransactionCategoryRepository(dbContext, new FakeCurrentUserService());

        var result = await repository.UpdateTransactionCategoryAsync(new TransactionCategory(
            1,
            "Rent",
            new TransactionCategoryGroup(1, "Expenses")), 1);

        Assert.True(result.IsSuccess);
        var updated = await repository.GetTransactionCategoryByIdAsync(1);
        Assert.Equal("Rent", updated!.Name);
    }

    [Fact]
    public async Task DeleteTransactionCategoryAsync_WhenMissing_ReturnsFailure()
    {
        var options = await CreateSeededOptionsAsync(_ => Task.CompletedTask);
        await using var dbContext = new PerFiDbContext(options);
        var repository = new TransactionCategoryRepository(dbContext, new FakeCurrentUserService());

        var result = await repository.DeleteTransactionCategoryAsync(99);

        Assert.True(result.IsFailure);
    }

    [Fact]
    public async Task ReorderTransactionCategoriesAsync_AppliesNewDisplayOrder()
    {
        var options = await CreateSeededOptionsAsync(dbContext =>
        {
            var group = SeedGroup(dbContext);
            SeedCategory(dbContext, group, 1, "Groceries", 1);
            SeedCategory(dbContext, group, 2, "Rent", 2);
            return Task.CompletedTask;
        });

        await using var dbContext = new PerFiDbContext(options);
        var repository = new TransactionCategoryRepository(dbContext, new FakeCurrentUserService());

        var result = await repository.ReorderTransactionCategoriesAsync([2, 1]);

        Assert.True(result.IsSuccess);
        var categories = await repository.GetAllTransactionCategoriesAsync();
        Assert.Equal(["Rent", "Groceries"], categories.Select(c => c.Name));
    }

    [Fact]
    public async Task AddTransactionCategoryAsync_ForDifferentGroups_ScopesDisplayOrderPerGroup()
    {
        var options = await CreateSeededOptionsAsync(dbContext =>
        {
            SeedGroup(dbContext);
            SeedGroup(dbContext, 2, "Income");
            return Task.CompletedTask;
        });

        await using var dbContext = new PerFiDbContext(options);
        var repository = new TransactionCategoryRepository(dbContext, new FakeCurrentUserService());

        var firstGroupFirstCategory = await repository.AddTransactionCategoryAsync(new TransactionCategory("Groceries", new TransactionCategoryGroup(1, "Expenses")), 1);
        var firstGroupSecondCategory = await repository.AddTransactionCategoryAsync(new TransactionCategory("Rent", new TransactionCategoryGroup(1, "Expenses")), 1);
        var secondGroupFirstCategory = await repository.AddTransactionCategoryAsync(new TransactionCategory("Paycheck", new TransactionCategoryGroup(2, "Income")), 2);

        Assert.Equal(1, (await repository.GetTransactionCategoryByIdAsync(firstGroupFirstCategory.Value))!.DisplayOrderInGroup);
        Assert.Equal(2, (await repository.GetTransactionCategoryByIdAsync(firstGroupSecondCategory.Value))!.DisplayOrderInGroup);
        Assert.Equal(1, (await repository.GetTransactionCategoryByIdAsync(secondGroupFirstCategory.Value))!.DisplayOrderInGroup);
    }

    [Fact]
    public async Task ReorderTransactionCategoriesAsync_WithCategoriesFromDifferentGroups_ReturnsFailure()
    {
        var options = await CreateSeededOptionsAsync(dbContext =>
        {
            SeedCategory(dbContext, SeedGroup(dbContext), 1, "Groceries", 1);
            SeedCategory(dbContext, SeedGroup(dbContext, 2, "Income"), 2, "Paycheck", 1);
            return Task.CompletedTask;
        });

        await using var dbContext = new PerFiDbContext(options);
        var repository = new TransactionCategoryRepository(dbContext, new FakeCurrentUserService());

        var result = await repository.ReorderTransactionCategoriesAsync([2, 1]);

        Assert.True(result.IsFailure);
    }
}
