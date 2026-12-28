using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PerFi.Application.Commands;
using PerFi.Application.Interfaces;
using PerFi.Domain.Entities;
using PerFi.Domain.Interfaces;
using PerFi.Infrastructure.Entities;
using Xunit;

namespace PerFi.Tests.Console.Integration;

// Runs on the real services and Sqlite so that rollback is real.
public sealed class UpdateSaveTests
{
    private static readonly DateOnly Date = new(2026, 1, 16);

    [Fact]
    public async Task SaveAsync_SavesEverythingOnceOrNothing()
    {
        await using var host = await BackupOperationsTestHost.CreateAsync();
        var account = await AddAccountAsync(host);
        var service = host.Services.GetRequiredService<IUpdateSaveService>();
        var saveId = Guid.NewGuid();
        var paycheck = new SavePaycheckCommand(Date, PaycheckType.Regular, 4_000m, [],
            [new(account, ContributionContributorType.Self, 200m)]);
        var command = new SaveUpdateCommand(saveId, Date, new Dictionary<int, decimal> { [account] = 1_000m }, [paycheck],
            [new(Date, 50m, ContributionContributorType.Self, account + 100)]);

        var failed = await service.SaveAsync(command);

        Assert.True(failed.IsFailure);
        Assert.Equal((0, 0, 0), await CountAsync(host));

        command = command with { Contributions = [new(Date, 50m, ContributionContributorType.Self, account)] };
        var saved = await service.SaveAsync(command);
        var again = await service.SaveAsync(command);

        Assert.False(saved.Value);
        Assert.True(again.Value);
        Assert.Equal((1, 1, 2), await CountAsync(host));

        var replaced = await service.SaveAsync(new SaveUpdateCommand(
            Guid.NewGuid(), Date, new Dictionary<int, decimal> { [account] = 1_100m }));

        Assert.False(replaced.Value);
        Assert.Equal((1, 1, 2), await CountAsync(host));
        Assert.Equal(1_100m, (await host.DbContext.AccountBalances.AsNoTracking().SingleAsync()).Balance);
    }

    private static async Task<int> AddAccountAsync(BackupOperationsTestHost host)
    {
        var userId = host.Services.GetRequiredService<ICurrentUserService>().UserId;
        var account = new AccountEntity
        {
            Name = "401k",
            Kind = AccountKind.Plan401k,
            Institution = new InstitutionEntity { Name = "Bank", UserId = userId }
        };
        host.DbContext.Accounts.Add(account);
        await host.DbContext.SaveChangesAsync();
        return account.Id;
    }

    private static async Task<(int Entries, int Paychecks, int Contributions)> CountAsync(BackupOperationsTestHost host)
        => (await host.DbContext.FinanceSnapshots.CountAsync(),
            await host.DbContext.Paychecks.CountAsync(),
            await host.DbContext.Contributions.CountAsync());
}
