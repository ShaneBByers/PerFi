using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using PerFi.API.Requests;
using PerFi.Application.Commands;
using PerFi.Domain.Entities;
using PerFi.Infrastructure.Entities;
using PerFi.Tests.Shared;
using Xunit;

namespace PerFi.Tests.API.Integration;

public class InsightsApiTests(PerFiApiFactory factory) : IClassFixture<PerFiApiFactory>
{
    private static readonly string[] Routes =
    [
        "/api/home",
        "/api/update/form",
        "/api/networth/summary",
        "/api/networth/investments",
        "/api/networth/history",
        "/api/savings/contributions",
        "/api/savings/plan",
        "/api/savings/paycheck",
        "/api/paychecks",
        "/api/retirement/overview",
        "/api/retirement/budget",
        "/api/retirement/settings",
        "/api/retirement/ages",
        "/api/retirement/allocation",
        "/api/retirement/scenarios",
        "/api/retirement/smallest",
        "/api/goals",
        "/api/spending/summary",
        "/api/progress/milestones",
        "/api/progress/upcoming",
        "/api/progress/years",
        "/api/progress/debt",
        "/api/retirement/overview"
    ];

    public static TheoryData<string> GetRoutes => new(Routes);

    [Theory]
    [MemberData(nameof(GetRoutes))]
    public async Task Get_WithoutToken_ReturnsUnauthorized(string route)
    {
        using var client = CreateClient();

        var response = await client.GetAsync(route);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task PreviewPlan_WithoutToken_ReturnsUnauthorized()
    {
        using var client = CreateClient();

        var response = await client.PostAsJsonAsync("/api/savings/plan/preview", PreviewRequest(1));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [MemberData(nameof(GetRoutes))]
    public async Task Get_WithNoData_ReturnsOk(string route)
    {
        using var client = await CreateSignedInClientAsync();

        var response = await client.GetAsync(route);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task NewEndpoints_WithData_ReturnTheSignedInUsersData()
    {
        using var client = await CreateSignedInClientAsync();
        var accountId = await SeedAsync(client);

        foreach (var route in Routes)
        {
            var response = await client.GetAsync(route);
            Assert.True(response.StatusCode == HttpStatusCode.OK, $"{route} returned {response.StatusCode}");
        }

        var preview = await client.PostAsJsonAsync("/api/savings/plan/preview", PreviewRequest(accountId));
        Assert.Equal(HttpStatusCode.OK, preview.StatusCode);
        Assert.Equal(500m, (await preview.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("perPaycheck").GetDecimal());

        var home = await client.GetFromJsonAsync<JsonElement>("/api/home");
        Assert.Equal(11_600m, home.GetProperty("netWorth").GetDecimal());

        var paycheck = await client.PostAsJsonAsync("/api/paychecks", new SavePaycheckCommand(
            new DateOnly(2024, 1, 19), PaycheckType.Regular, 4_000m, [new(DeductionType.FederalTax, 400m)],
            [new(accountId, ContributionContributorType.Self, 200m)]));
        Assert.Equal(HttpStatusCode.Created, paycheck.StatusCode);
        var year = await client.GetFromJsonAsync<JsonElement>("/api/savings/paycheck?year=2024");
        Assert.Equal(3_400m, year.GetProperty("total").GetProperty("takeHome").GetDecimal());

        using var otherClient = await CreateSignedInClientAsync();
        var otherHome = await otherClient.GetFromJsonAsync<JsonElement>("/api/home");
        Assert.Equal(0m, otherHome.GetProperty("netWorth").GetDecimal());
    }

    [Fact]
    public async Task UpdateScenariosAndAccountGoals_BelongToTheSignedInUser()
    {
        using var client = await CreateSignedInClientAsync();
        var accountId = await SeedAsync(client);
        var saveId = Guid.NewGuid();
        var update = new SaveUpdateCommand(saveId, new DateOnly(2024, 2, 2), new Dictionary<int, decimal> { [accountId] = 10_500m },
            [new SavePaycheckCommand(new DateOnly(2024, 2, 2), PaycheckType.Regular, 4_000m, [],
                [new(accountId, ContributionContributorType.Self, 200m)])]);

        Assert.Equal(HttpStatusCode.Created, (await client.PostAsJsonAsync("/api/update", update)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsJsonAsync("/api/update", update)).StatusCode);

        var goal = new SaveGoalRequest("Account goal", GoalMeasure.AccountBalance, 20_000m, null, accountId);
        Assert.Equal(HttpStatusCode.Created, (await client.PostAsJsonAsync("/api/goals", goal)).StatusCode);
        var scenario = new RetirementScenario(0, "Early", RetireAge: 52);
        Assert.Equal(HttpStatusCode.Created, (await client.PostAsJsonAsync("/api/retirement/scenarios", scenario)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync("/api/retirement/scenarios", scenario)).StatusCode);
        var scenarioId = (await client.GetFromJsonAsync<JsonElement>("/api/retirement/scenarios"))[0].GetProperty("id").GetInt32();

        var withdrawals = await client.PostAsJsonAsync("/api/retirement/withdrawals", new { order = 2 });
        Assert.Equal(HttpStatusCode.OK, withdrawals.StatusCode);
        Assert.Equal(4, (await withdrawals.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("orders").GetArrayLength());

        var simulation = await client.PostAsJsonAsync("/api/retirement/simulate", new { runs = 100, choices = new { order = 1 } });
        Assert.Equal(HttpStatusCode.OK, simulation.StatusCode);
        Assert.Equal(3, (await simulation.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("examples").GetArrayLength());
        Assert.Equal(HttpStatusCode.BadRequest,
            (await client.PostAsJsonAsync("/api/retirement/simulate", new { runs = 50_000 })).StatusCode);

        using var other = await CreateSignedInClientAsync();
        Assert.Equal(0, (await other.GetFromJsonAsync<JsonElement>("/api/retirement/scenarios")).GetArrayLength());
        Assert.Equal(HttpStatusCode.NotFound, (await other.DeleteAsync($"/api/retirement/scenarios/{scenarioId}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await other.PutAsJsonAsync($"/api/retirement/scenarios/{scenarioId}", scenario)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await other.PostAsJsonAsync("/api/goals", goal)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await other.PostAsJsonAsync("/api/update", update with { SaveId = Guid.NewGuid() })).StatusCode);
    }

    private static PlanPreviewRequest PreviewRequest(int accountId)
        => new(accountId, new CreateAccountContributionPlanRequest(
            ContributionContributorType.Self, new DateOnly(2024, 1, 5), 500m, 0m, 0m, 0m, 0m, 0m, 0m, 0m));

    private static async Task<int> SeedAsync(HttpClient client)
    {
        var institution = await CreateAsync(client, "/api/institutions", new CreateInstitutionRequest("Test Bank"));
        var k401 = await CreateAsync(client, "/api/accounts", new CreateAccountRequest("401k", institution, AccountKind.Plan401k));
        var checking = await CreateAsync(client, "/api/accounts", new CreateAccountRequest("Checking", institution, AccountKind.Checking));

        await CreateAsync(client, "/api/snapshots", new CreateFinanceSnapshotRequest(
            new DateOnly(2024, 1, 5), new Dictionary<int, decimal> { [k401] = 9_000m, [checking] = 1_000m }));
        await CreateAsync(client, "/api/snapshots", new CreateFinanceSnapshotRequest(
            new DateOnly(2024, 1, 19), new Dictionary<int, decimal> { [k401] = 10_000m, [checking] = 1_600m }));
        await CreateAsync(client, "/api/contributions", new CreateContributionRequest(
            new DateOnly(2024, 1, 19), 500m, ContributionContributorType.Self, k401));

        await CreateAsync(client, "/api/salaryprogressions", new CreateSalaryProgressionRequest(new DateOnly(2024, 1, 1), 100_000m));
        await CreateAsync(client, "/api/userconfiguration", new CreateUserConfigurationRequest(
            new DateOnly(1990, 1, 1), PayCycleType.BiWeekly, new DateOnly(2024, 1, 5), 3m, 3m, 60));

        var categoryGroup = await CreateAsync(client, "/api/transactioncategorygroups", new CreateTransactionCategoryGroupRequest("Living"));
        var category = await CreateAsync(client, "/api/transactioncategories", new CreateTransactionCategoryRequest("Food", categoryGroup));
        await CreateAsync(client, "/api/transactions", new CreateTransactionRequest(
            new DateOnly(2024, 1, 10), "Grocer", 50m, category, checking, null));

        return k401;
    }

    private static async Task<int> CreateAsync<T>(HttpClient client, string route, T request)
    {
        var response = await client.PostAsJsonAsync(route, request);
        Assert.True(response.IsSuccessStatusCode, $"{route}: {response.StatusCode} {await response.Content.ReadAsStringAsync()}");

        // Some create endpoints put the whole entity, not just its id, into the Location header.
        var location = Uri.UnescapeDataString(response.Headers.Location?.OriginalString ?? string.Empty);
        var match = Regex.Match(location, @"(?:Id = |[/=])(\d+)");
        return match.Success ? int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture) : 0;
    }

    private HttpClient CreateClient()
        => factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

    // Each call makes its own user, so tests cannot see each other's data.
    private async Task<HttpClient> CreateSignedInClientAsync()
    {
        var client = CreateClient();
        var username = $"insights-{Guid.NewGuid():N}";

        using (var scope = factory.Services.CreateScope())
        {
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var result = await userManager.CreateAsync(new ApplicationUser { UserName = username }, PerFiApiFactory.TestPassword);
            Assert.True(result.Succeeded);
        }

        var login = await client.PostAsJsonAsync("/api/auth/login", new { username, password = PerFiApiFactory.TestPassword });
        var token = (await login.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("token").GetString();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        return client;
    }
}
