using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using PerFi.Domain.Entities;
using PerFi.Infrastructure;
using PerFi.Infrastructure.Entities;
using PerFi.Infrastructure.Services;
using PerFi.Tests.Shared;
using Xunit;

namespace PerFi.Tests.Infrastructure.Integration;

public sealed class AccountRepositoryTests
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

    private static InstitutionEntity SeedInstitution(PerFiDbContext dbContext, string userId = FakeCurrentUserService.DefaultUserId, string name = "First Bank")
    {
        var institution = new InstitutionEntity { Name = name, UserId = userId, Accounts = [] };
        dbContext.Institutions.Add(institution);
        return institution;
    }

    private static AccountEntity CreateAccountEntity(InstitutionEntity institution, string name, int displayOrder = 0)
        => new() { Name = name, DisplayOrder = displayOrder, Institution = institution, Kind = AccountKind.Checking };

    [Fact]
    public async Task GetAllAccountsAsync_OnlyReturnsCurrentUsersAccounts()
    {
        var options = await CreateSeededOptionsAsync(dbContext =>
        {
            var institution = SeedInstitution(dbContext);
            institution.Accounts.Add(CreateAccountEntity(institution, "Mine"));

            dbContext.Users.Add(new ApplicationUser { Id = "other-user", UserName = "other" });
            var otherInstitution = SeedInstitution(dbContext, "other-user");
            otherInstitution.Accounts.Add(CreateAccountEntity(otherInstitution, "TheirsToo"));

            return Task.CompletedTask;
        });

        await using var dbContext = new PerFiDbContext(options);
        var repository = new AccountRepository(dbContext, new FakeCurrentUserService());

        var accounts = await repository.GetAllAccountsAsync();

        var account = Assert.Single(accounts);
        Assert.Equal("Mine", account.Name);
    }

    [Fact]
    public async Task GetAccountByIdAsync_ForOtherUser_ReturnsNull()
    {
        var options = await CreateSeededOptionsAsync(dbContext =>
        {
            dbContext.Users.Add(new ApplicationUser { Id = "other-user", UserName = "other" });
            var institution = SeedInstitution(dbContext, "other-user");
            var account = CreateAccountEntity(institution, "Theirs");
            account.Id = 1;
            institution.Accounts.Add(account);
            return Task.CompletedTask;
        });

        await using var dbContext = new PerFiDbContext(options);
        var repository = new AccountRepository(dbContext, new FakeCurrentUserService());

        var result = await repository.GetAccountByIdAsync(1);

        Assert.Null(result);
    }

    [Fact]
    public async Task AddAccountAsync_WithMissingInstitution_ReturnsFailure()
    {
        var options = await CreateSeededOptionsAsync(dbContext => { SeedInstitution(dbContext); return Task.CompletedTask; });
        await using var dbContext = new PerFiDbContext(options);
        var repository = new AccountRepository(dbContext, new FakeCurrentUserService());

        var result = await repository.AddAccountAsync(new Account("Checking", AccountKind.Checking), 99);

        Assert.True(result.IsFailure);
    }

    [Fact]
    public async Task AddAccountAsync_WithValidData_AssignsNextDisplayOrder()
    {
        int institutionId = 0;
        var options = await CreateSeededOptionsAsync(dbContext =>
        {
            var institution = SeedInstitution(dbContext);
            institution.Accounts.Add(CreateAccountEntity(institution, "Existing", 1));
            dbContext.SaveChangesAsync().GetAwaiter().GetResult();
            institutionId = institution.Id;
            return Task.CompletedTask;
        });

        await using var dbContext = new PerFiDbContext(options);
        var repository = new AccountRepository(dbContext, new FakeCurrentUserService());

        var result = await repository.AddAccountAsync(new Account("New Account", AccountKind.Plan401k), institutionId);

        Assert.True(result.IsSuccess);
        var created = await repository.GetAccountByIdAsync(result.Value);
        Assert.Equal(2, created!.DisplayOrder);
        Assert.Equal(AccountKind.Plan401k, created.Kind);
    }

    [Fact]
    public async Task UpdateAccountAsync_WhenMissing_ReturnsFailure()
    {
        var options = await CreateSeededOptionsAsync(dbContext => { SeedInstitution(dbContext); return Task.CompletedTask; });
        await using var dbContext = new PerFiDbContext(options);
        var repository = new AccountRepository(dbContext, new FakeCurrentUserService());

        var result = await repository.UpdateAccountAsync(new Account(99, "Checking", AccountKind.Checking), 1);

        Assert.True(result.IsFailure);
    }

    [Fact]
    public async Task DeleteAccountAsync_WhenReferencedByBalance_ReturnsFailure()
    {
        int accountId = 0;
        var options = await CreateSeededOptionsAsync(dbContext =>
        {
            var institution = SeedInstitution(dbContext);
            var account = CreateAccountEntity(institution, "Checking");
            institution.Accounts.Add(account);
            dbContext.SaveChangesAsync().GetAwaiter().GetResult();
            accountId = account.Id;

            dbContext.FinanceSnapshots.Add(new FinanceSnapshotEntity
            {
                Date = new DateOnly(2026, 1, 1),
                UserId = FakeCurrentUserService.DefaultUserId,
                AccountBalances = [new AccountBalanceEntity { AccountId = accountId, Account = account, Balance = 5m }]
            });

            return Task.CompletedTask;
        });

        await using var dbContext = new PerFiDbContext(options);
        var repository = new AccountRepository(dbContext, new FakeCurrentUserService());

        var result = await repository.DeleteAccountAsync(accountId);

        Assert.True(result.IsFailure);
        Assert.Contains("referenced", result.Error);
    }

    [Fact]
    public async Task UpdateAccountAsync_WhenAGoalNeedsTheAccountType_ReturnsFailure()
    {
        AccountEntity account = null!;
        var options = await CreateSeededOptionsAsync(dbContext =>
        {
            var institution = SeedInstitution(dbContext);
            account = CreateAccountEntity(institution, "Checking");
            institution.Accounts.Add(account);
            dbContext.Goals.Add(new GoalEntity
            {
                UserId = FakeCurrentUserService.DefaultUserId,
                Name = "Buffer",
                Measure = GoalMeasure.AccountBalance,
                TargetAmount = 100,
                Account = account
            });
            return Task.CompletedTask;
        });

        await using var dbContext = new PerFiDbContext(options);
        var repository = new AccountRepository(dbContext, new FakeCurrentUserService());

        var loan = await repository.UpdateAccountAsync(
            new Account(account.Id, "Checking", AccountKind.Loan), account.InstitutionId);
        var savings = await repository.UpdateAccountAsync(
            new Account(account.Id, "Checking", AccountKind.Savings), account.InstitutionId);

        Assert.True(loan.IsFailure);
        Assert.True(savings.IsSuccess);
    }

    [Fact]
    public async Task DeleteAccountAsync_WithNoReferences_Succeeds()
    {
        int accountId = 0;
        var options = await CreateSeededOptionsAsync(dbContext =>
        {
            var institution = SeedInstitution(dbContext);
            var account = CreateAccountEntity(institution, "Checking");
            institution.Accounts.Add(account);
            dbContext.SaveChangesAsync().GetAwaiter().GetResult();
            accountId = account.Id;
            return Task.CompletedTask;
        });

        await using var dbContext = new PerFiDbContext(options);
        var repository = new AccountRepository(dbContext, new FakeCurrentUserService());

        var result = await repository.DeleteAccountAsync(accountId);

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public async Task ReorderAccountsAsync_AppliesNewDisplayOrder()
    {
        var ids = new List<int>();
        var options = await CreateSeededOptionsAsync(dbContext =>
        {
            var institution = SeedInstitution(dbContext);
            var first = CreateAccountEntity(institution, "First", 1);
            var second = CreateAccountEntity(institution, "Second", 2);
            institution.Accounts.Add(first);
            institution.Accounts.Add(second);
            dbContext.SaveChangesAsync().GetAwaiter().GetResult();
            ids.Add(first.Id);
            ids.Add(second.Id);
            return Task.CompletedTask;
        });

        await using var dbContext = new PerFiDbContext(options);
        var repository = new AccountRepository(dbContext, new FakeCurrentUserService());

        var result = await repository.ReorderAccountsAsync([ids[1], ids[0]]);

        Assert.True(result.IsSuccess);
        var accounts = await repository.GetAllAccountsAsync();
        Assert.Equal(["Second", "First"], accounts.Select(a => a.Name));
    }

    [Fact]
    public async Task AddAccountAsync_ForDifferentInstitutions_ScopesDisplayOrderPerInstitution()
    {
        int firstInstitutionId = 0, secondInstitutionId = 0;
        var options = await CreateSeededOptionsAsync(dbContext =>
        {
            var firstInstitution = SeedInstitution(dbContext);
            var secondInstitution = SeedInstitution(dbContext, name: "Second Bank");
            dbContext.SaveChangesAsync().GetAwaiter().GetResult();
            firstInstitutionId = firstInstitution.Id;
            secondInstitutionId = secondInstitution.Id;
            return Task.CompletedTask;
        });

        await using var dbContext = new PerFiDbContext(options);
        var repository = new AccountRepository(dbContext, new FakeCurrentUserService());

        var firstInstitutionFirstAccount = await repository.AddAccountAsync(new Account("First-1", AccountKind.Checking), firstInstitutionId);
        var firstInstitutionSecondAccount = await repository.AddAccountAsync(new Account("First-2", AccountKind.Checking), firstInstitutionId);
        var secondInstitutionFirstAccount = await repository.AddAccountAsync(new Account("Second-1", AccountKind.Checking), secondInstitutionId);
        var secondInstitutionSecondAccount = await repository.AddAccountAsync(new Account("Second-2", AccountKind.Checking), secondInstitutionId);

        Assert.Equal(1, (await repository.GetAccountByIdAsync(firstInstitutionFirstAccount.Value))!.DisplayOrder);
        Assert.Equal(2, (await repository.GetAccountByIdAsync(firstInstitutionSecondAccount.Value))!.DisplayOrder);
        Assert.Equal(1, (await repository.GetAccountByIdAsync(secondInstitutionFirstAccount.Value))!.DisplayOrder);
        Assert.Equal(2, (await repository.GetAccountByIdAsync(secondInstitutionSecondAccount.Value))!.DisplayOrder);
    }

    [Fact]
    public async Task ReorderAccountsAsync_WithAccountsFromDifferentInstitutions_ReturnsFailure()
    {
        var ids = new List<int>();
        var options = await CreateSeededOptionsAsync(dbContext =>
        {
            var firstInstitution = SeedInstitution(dbContext);
            var secondInstitution = SeedInstitution(dbContext, name: "Second Bank");
            var first = CreateAccountEntity(firstInstitution, "First", 1);
            var second = CreateAccountEntity(secondInstitution, "Second", 1);
            firstInstitution.Accounts.Add(first);
            dbContext.Accounts.Add(second);
            dbContext.SaveChangesAsync().GetAwaiter().GetResult();
            ids.Add(first.Id);
            ids.Add(second.Id);
            return Task.CompletedTask;
        });

        await using var dbContext = new PerFiDbContext(options);
        var repository = new AccountRepository(dbContext, new FakeCurrentUserService());

        var result = await repository.ReorderAccountsAsync([ids[1], ids[0]]);

        Assert.True(result.IsFailure);
    }
}
