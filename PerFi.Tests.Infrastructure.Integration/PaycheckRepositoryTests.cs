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
    public async Task Update_WithContributions_MovesLinksUnlinksAndRemovesThem()
    {
        var repository = Repository();
        var id = (await repository.AddPaycheckAsync(Pay(), [Contribution(1), Contribution(1)])).Value;
        var oneOff = new ContributionEntity { Date = Pay().PayDate, Amount = 25, Contributor = ContributionContributorType.Self, AccountId = 1 };
        var foreign = new ContributionEntity { Date = Pay().PayDate, Amount = 99, Contributor = ContributionContributorType.Self, AccountId = 2 };
        _dbContext.Contributions.AddRange(oneOff, foreign);
        await _dbContext.SaveChangesAsync();
        _dbContext.ChangeTracker.Clear();
        var linked = await _dbContext.Contributions.AsNoTracking().Where(c => c.PaycheckId == id).OrderBy(c => c.Id).ToListAsync();

        // A date change alone takes the contributions dated on the pay date with it.
        var moved = Pay(id) with { PayDate = Pay().PayDate.AddDays(1) };
        Assert.True((await repository.UpdatePaycheckAsync(moved, null)).IsSuccess);
        _dbContext.ChangeTracker.Clear();
        Assert.All(await _dbContext.Contributions.Where(c => c.PaycheckId == id).ToListAsync(),
            c => Assert.Equal(moved.PayDate, c.Date));

        _dbContext.ChangeTracker.Clear();
        var refused = await repository.UpdatePaycheckAsync(moved, [Contribution(1) with { Id = foreign.Id }]);
        Assert.True(refused.IsFailure);

        _dbContext.ChangeTracker.Clear();
        var result = await repository.UpdatePaycheckAsync(moved, [Contribution(1) with { Id = oneOff.Id }], [linked[0].Id]);

        Assert.True(result.IsSuccess);
        _dbContext.ChangeTracker.Clear();
        var all = await _dbContext.Contributions.ToListAsync();
        Assert.Equal(id, all.Single(c => c.Id == oneOff.Id).PaycheckId);
        Assert.Null(all.Single(c => c.Id == linked[0].Id).PaycheckId);
        Assert.DoesNotContain(all, c => c.Id == linked[1].Id);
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
