using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using PerFi.Console.Backup;
using PerFi.Domain.Entities;
using Xunit;

namespace PerFi.Tests.Console.Integration;

// These tests exercise PerFi.Console/ExampleData/example_backup.json - a fake but structurally complete backup,
// tracked in git (unlike the real, gitignored backup.json), used both as a manual "seed some example data"
// file and as a living contract test: if BackupDocument's schema evolves without updating Import/Export,
// the round-trip assertion below fails loudly instead of silently drifting. It is deliberately kept at
// schema 1.1 to prove older files still import; ui_example_backup.json tracks the current schema.
public sealed class ImportExampleBackupTests
{
    private static readonly string FixturePath = Path.Combine(AppContext.BaseDirectory, "TestData", "example_backup.json");
    private static readonly string UiFixturePath = Path.Combine(AppContext.BaseDirectory, "TestData", "ui_example_backup.json");

    [Fact]
    public async Task UiExampleFixture_SchemaVersion_MatchesCurrentBackupSchemaVersion()
    {
        var document = await LoadDocumentAsync(UiFixturePath);

        Assert.Equal(
            BackupDocument.CurrentSchemaVersion,
            document.SchemaVersion);
    }

    [Fact]
    public async Task ImportAsync_WithExampleFixture_CreatesExpectedData()
    {
        await using var host = await BackupOperationsTestHost.CreateAsync();

        await host.ImportOperation.ExecuteAsync(FixturePath, BackupOperationsTestHost.Username, dryRun: false);

        Assert.Equal(6, await host.DbContext.Institutions.CountAsync());
        Assert.Equal(12, await host.DbContext.Accounts.CountAsync());
        Assert.Equal(48, await host.DbContext.FinanceSnapshots.CountAsync());
        Assert.Equal(576, await host.DbContext.AccountBalances.CountAsync());
        Assert.Equal(6, await host.DbContext.TransactionCategoryGroups.CountAsync());
        Assert.Equal(17, await host.DbContext.TransactionCategories.CountAsync());
        Assert.Equal(72, await host.DbContext.Transactions.CountAsync());
        Assert.Equal(26, await host.DbContext.Contributions.CountAsync());
        Assert.Equal(1, await host.DbContext.UserConfigurations.CountAsync());
        Assert.Equal(2, await host.DbContext.SalaryProgressions.CountAsync());
        Assert.Equal(3, await host.DbContext.AccountContributionPlans.CountAsync());

        // Schema 1.1 predates account kinds, so its old type fields are ignored.
        Assert.All(await host.DbContext.Accounts.ToListAsync(), account => Assert.Equal(AccountKind.Other, account.Kind));

        var rentPayments = await host.DbContext.Transactions
            .Where(t => t.CounterpartyName == "Riverside Rentals LLC")
            .ToListAsync();
        Assert.NotEmpty(rentPayments);
        Assert.All(rentPayments, rent =>
        {
            Assert.InRange(rent.Amount, -1650m, -1550m);
            Assert.Equal("Monthly rent", rent.Description);
        });
    }

    [Fact]
    public async Task ImportAsync_WithUiExampleFixture_CreatesExpectedData()
    {
        await using var host = await BackupOperationsTestHost.CreateAsync();

        await host.ImportOperation.ExecuteAsync(UiFixturePath, BackupOperationsTestHost.Username, dryRun: false);

        Assert.Equal(14, await host.DbContext.Accounts.CountAsync());
        Assert.Equal(2, await host.DbContext.Accounts.CountAsync(account => account.Kind == AccountKind.Plan401k));
        Assert.False(await host.DbContext.Accounts.AnyAsync(account => account.Kind == AccountKind.Other));
        Assert.Equal(71, await host.DbContext.FinanceSnapshots.CountAsync());
        Assert.Equal(560, await host.DbContext.Contributions.CountAsync());
        Assert.Equal(180, await host.DbContext.Transactions.CountAsync());
    }

    [Fact]
    public async Task ImportAsync_WithDryRun_WritesNoData()
    {
        await using var host = await BackupOperationsTestHost.CreateAsync();

        await host.ImportOperation.ExecuteAsync(FixturePath, BackupOperationsTestHost.Username, dryRun: true);

        Assert.Empty(await host.DbContext.Accounts.ToListAsync());
        Assert.Empty(await host.DbContext.Institutions.ToListAsync());
    }

    [Fact]
    public async Task ImportAsync_WhenUserAlreadyHasData_Throws()
    {
        await using var host = await BackupOperationsTestHost.CreateAsync();
        await host.ImportOperation.ExecuteAsync(FixturePath, BackupOperationsTestHost.Username, dryRun: false);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => host.ImportOperation.ExecuteAsync(FixturePath, BackupOperationsTestHost.Username, dryRun: false));
    }

    [Fact]
    public async Task ImportThenExport_RoundTripsToTheSameDocument()
    {
        await using var host = await BackupOperationsTestHost.CreateAsync();
        await host.ImportOperation.ExecuteAsync(FixturePath, BackupOperationsTestHost.Username, dryRun: false);

        var exportedPath = Path.Combine(Path.GetTempPath(), $"perfi-backup-roundtrip-{Guid.NewGuid():N}.json");
        try
        {
            await host.ExportOperation.ExecuteAsync(exportedPath, BackupOperationsTestHost.Username);

            var original = await LoadDocumentAsync(FixturePath);
            var exported = await LoadDocumentAsync(exportedPath);

            // The export uses the current schema, where accounts from the older file have kind Other.
            var expected = original with
            {
                SchemaVersion = BackupDocument.CurrentSchemaVersion,
                Institutions = [.. original.Institutions.Select(institution => institution with
                {
                    Accounts = [.. institution.Accounts.Select(account => account with { Kind = nameof(AccountKind.Other) })]
                })]
            };

            // ExportedAtUtc is expected to change on every export; every other field must round-trip exactly.
            Assert.Equal(
                JsonSerializer.Serialize(expected with { ExportedAtUtc = default }, BackupJsonOptions.Default),
                JsonSerializer.Serialize(exported with { ExportedAtUtc = default }, BackupJsonOptions.Default));
        }
        finally
        {
            File.Delete(exportedPath);
        }
    }

    [Fact]
    public async Task ImportThenExport_KeepsWhatSchema20Added()
    {
        await using var host = await BackupOperationsTestHost.CreateAsync();
        await host.ImportOperation.ExecuteAsync(UiFixturePath, BackupOperationsTestHost.Username, dryRun: false);

        var exportedPath = Path.Combine(Path.GetTempPath(), $"perfi-backup-roundtrip-{Guid.NewGuid():N}.json");
        try
        {
            await host.ExportOperation.ExecuteAsync(exportedPath, BackupOperationsTestHost.Username);

            var original = await LoadDocumentAsync(UiFixturePath);
            var exported = await LoadDocumentAsync(exportedPath);

            Assert.Equal(original.RetirementAssumptions, exported.RetirementAssumptions);
            Assert.Equal(original.RetirementScenarios!.OrderBy(s => s.Name), exported.RetirementScenarios!.OrderBy(s => s.Name));
            Assert.Equal(original.Goals!.OrderBy(g => g.Name), exported.Goals!.OrderBy(g => g.Name));
            static IEnumerable<(string, decimal?)> Stocks(BackupDocument document) => document.Institutions
                .SelectMany(i => i.Accounts.Select(a => ($"{i.Name}/{a.Name}", a.StockPercentage)))
                .OrderBy(a => a.Item1);
            Assert.Equal(Stocks(original), Stocks(exported));
        }
        finally
        {
            File.Delete(exportedPath);
        }
    }

    [Fact]
    public async Task ImportAsync_WithASchema19File_UsesDefaultsForNewSettings()
    {
        await using var host = await BackupOperationsTestHost.CreateAsync();
        var document = await LoadDocumentAsync(UiFixturePath);
        var older = JsonNode.Parse(await File.ReadAllTextAsync(UiFixturePath))!.AsObject();
        older["schemaVersion"] = "1.9";
        older.Remove("retirementScenarios");
        older["goals"] = new JsonArray();
        older["retirementAssumptions"] = JsonNode.Parse(
            """{ "socialSecurityAnnualAmount": 0, "socialSecurityStartAge": 62, "planToAge": 95, "withdrawalRatePercentage": 4, "stockReturnPercentage": 5, "bondReturnPercentage": 2 }""");
        var path = Path.Combine(Path.GetTempPath(), $"perfi-backup-older-{Guid.NewGuid():N}.json");
        await File.WriteAllTextAsync(path, older.ToJsonString());

        try
        {
            await host.ImportOperation.ExecuteAsync(path, BackupOperationsTestHost.Username, dryRun: false);

            var saved = await host.DbContext.RetirementAssumptions.SingleAsync();
            Assert.Equal((12m, 60m, 17m, 6m), (saved.BracketToFillPercentage, saved.AssumedBasisPercentage,
                saved.StockVolatilityPercentage, saved.BondVolatilityPercentage));
            Assert.Equal(document.Institutions.Sum(i => i.Accounts.Count), await host.DbContext.Accounts.CountAsync());
        }
        finally
        {
            File.Delete(path);
        }
    }

    private static async Task<BackupDocument> LoadDocumentAsync(string path)
    {
        await using var stream = File.OpenRead(path);
        return await JsonSerializer.DeserializeAsync<BackupDocument>(stream, BackupJsonOptions.Default)
            ?? throw new InvalidOperationException($"Backup file '{path}' could not be parsed.");
    }
}
