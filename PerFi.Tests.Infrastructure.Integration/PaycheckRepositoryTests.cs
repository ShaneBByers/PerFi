using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using PerFi.Domain.Entities;
using PerFi.Infrastructure;
using PerFi.Infrastructure.Entities;
using PerFi.Infrastructure.Services;
using PerFi.Tests.Shared;
using Xunit;

namespace PerFi.Tests.Infrastructure.Integration;

public sealed class PaycheckRepositoryTests : IAsyncLifetime
{
    private const string OtherUserId = "other-user";
    private readonly SqliteConnection _connection = new("Data Source=:memory:");
    private PerFiDbContext _dbContext = null!;

    public async Task InitializeAsync()
    {
        await _connection.OpenAsync();
        _dbContext = new PerFiDbContext(new DbContextOptionsBuilder<PerFiDbContext>().UseSqlite(_connection).Options);
        await _dbContext.Database.EnsureCreatedAsync();

        _dbContext.Users.Add(new ApplicationUser { Id = FakeCurrentUserService.DefaultUserId, UserName = "test-user" });
        _dbContext.Users.Add(new ApplicationUser { Id = OtherUserId, UserName = "other" });
        AddAccount(1, FakeCurrentUserService.DefaultUserId);
        AddAccount(2, OtherUserId);
        await _dbContext.SaveChangesAsync();
    }

    public async Task DisposeAsync()
    {
        await _dbContext.DisposeAsync();
        await _connection.DisposeAsync();
    }

    [Fact]
    public async Task Add_SavesNothingWhenAContributionAccountBelongsToSomeoneElse()
    {
        var result = await Repository().AddPaycheckAsync(Pay(), [Contribution(1), Contribution(2)]);

        Assert.True(result.IsFailure);
        Assert.Empty(await _dbContext.Paychecks.ToListAsync());
        Assert.Empty(await _dbContext.Contributions.ToListAsync());
    }

    [Fact]
    public async Task UpdateAndDelete_KeepContributionsAndAreLimitedToTheOwner()
    {
        var owner = Repository();
        var other = Repository(OtherUserId);
        var id = (await owner.AddPaycheckAsync(Pay(), [Contribution(1)])).Value;

        Assert.True((await owner.AddPaycheckAsync(Pay(), [])).IsFailure);
        Assert.True((await other.UpdatePaycheckAsync(Pay(id), null)).IsFailure);
        Assert.True((await other.DeletePaycheckAsync(id)).IsFailure);
        Assert.Empty(await other.GetPaychecksAsync());

        var changed = Pay(id) with { Deductions = [new(DeductionType.Medicare, 70), new(DeductionType.StateTax, 90)] };
        Assert.True((await owner.UpdatePaycheckAsync(changed, null)).IsSuccess);
        var saved = Assert.Single(await owner.GetPaychecksAsync());
        Assert.Equal([DeductionType.StateTax, DeductionType.Medicare], saved.Deductions.Select(d => d.Type));
        Assert.Equal(id, Assert.Single(await _dbContext.Contributions.ToListAsync()).PaycheckId);

        Assert.True((await owner.DeletePaycheckAsync(id)).IsSuccess);
        _dbContext.ChangeTracker.Clear();
        Assert.Null(Assert.Single(await _dbContext.Contributions.ToListAsync()).PaycheckId);
        Assert.Empty(await _dbContext.PaycheckDeductions.ToListAsync());
    }

    private PaycheckRepository Repository(string userId = FakeCurrentUserService.DefaultUserId)
        => new(_dbContext, new FakeCurrentUserService(userId));

    private static Paycheck Pay(int id = 0)
        => new(id, new DateOnly(2026, 1, 9), PaycheckType.Regular, 5_000, [new(DeductionType.FederalTax, 500)]);

    private static Contribution Contribution(int accountId)
        => new(new DateOnly(2026, 1, 9), 100, ContributionContributorType.Self, accountId);

    private void AddAccount(int id, string userId)
    {
        var institution = new InstitutionEntity { Id = id, Name = $"Bank {id}", UserId = userId, DisplayOrder = id };
        _dbContext.Institutions.Add(institution);
        _dbContext.Accounts.Add(new AccountEntity { Id = id, Name = $"Account {id}", InstitutionId = id, Kind = AccountKind.Plan401k });
    }
}
