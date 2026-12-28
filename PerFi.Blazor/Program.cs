using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using ApexCharts;
using PerFi.Blazor.Auth;
using PerFi.Blazor.Configuration;
using PerFi.Blazor;
using PerFi.Blazor.Services;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

builder.Services.AddOptions<ApiOptions>()
	.Bind(builder.Configuration.GetSection(ApiOptions.SectionName));

var apiBaseUrl = ResolveApiBaseUrl(builder.Configuration[$"{ApiOptions.SectionName}:BaseUrl"], builder.HostEnvironment);

builder.Services.AddAuthorizationCore();
builder.Services.AddApexCharts();
builder.Services.AddScoped<IToastService, ToastService>();
builder.Services.AddScoped<IDateRangeService, DateRangeService>();
builder.Services.AddScoped<ViewState>();
builder.Services.AddScoped<PerFiAuthenticationStateProvider>();
builder.Services.AddScoped<AuthenticationStateProvider>(sp => sp.GetRequiredService<PerFiAuthenticationStateProvider>());
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddTransient<CookieRequestHandler>();
builder.Services.AddTransient<AuthMessageHandler>();

builder.Services.AddHttpClient(HttpClientNames.AnonymousApiClient, client =>
{
	client.BaseAddress = new Uri(apiBaseUrl);
}).AddHttpMessageHandler<CookieRequestHandler>();

builder.Services.AddHttpClient(HttpClientNames.AuthenticatedApiClient, client =>
{
	client.BaseAddress = new Uri(apiBaseUrl);
}).AddHttpMessageHandler<CookieRequestHandler>()
	.AddHttpMessageHandler<AuthMessageHandler>();

builder.Services.AddHttpClient<IAccountTypesApiClient, AccountTypesApiClient>(client =>
{
	client.BaseAddress = new Uri(apiBaseUrl);
}).AddHttpMessageHandler<CookieRequestHandler>()
	.AddHttpMessageHandler<AuthMessageHandler>();

builder.Services.AddHttpClient<IAccountTypeGroupsApiClient, AccountTypeGroupsApiClient>(client =>
{
	client.BaseAddress = new Uri(apiBaseUrl);
}).AddHttpMessageHandler<CookieRequestHandler>()
	.AddHttpMessageHandler<AuthMessageHandler>();

builder.Services.AddHttpClient<IInstitutionsApiClient, InstitutionsApiClient>(client =>
{
	client.BaseAddress = new Uri(apiBaseUrl);
}).AddHttpMessageHandler<CookieRequestHandler>()
	.AddHttpMessageHandler<AuthMessageHandler>();

builder.Services.AddHttpClient<IAccountsApiClient, AccountsApiClient>(client =>
{
	client.BaseAddress = new Uri(apiBaseUrl);
}).AddHttpMessageHandler<CookieRequestHandler>()
	.AddHttpMessageHandler<AuthMessageHandler>();

builder.Services.AddHttpClient<ISnapshotsApiClient, SnapshotsApiClient>(client =>
{
	client.BaseAddress = new Uri(apiBaseUrl);
}).AddHttpMessageHandler<CookieRequestHandler>()
	.AddHttpMessageHandler<AuthMessageHandler>();

builder.Services.AddHttpClient<IContributionsApiClient, ContributionsApiClient>(client =>
{
	client.BaseAddress = new Uri(apiBaseUrl);
}).AddHttpMessageHandler<CookieRequestHandler>()
	.AddHttpMessageHandler<AuthMessageHandler>();

builder.Services.AddHttpClient<ISalaryProgressionsApiClient, SalaryProgressionsApiClient>(client =>
{
	client.BaseAddress = new Uri(apiBaseUrl);
}).AddHttpMessageHandler<CookieRequestHandler>()
	.AddHttpMessageHandler<AuthMessageHandler>();

builder.Services.AddHttpClient<IAccountContributionPlansApiClient, AccountContributionPlansApiClient>(client =>
{
	client.BaseAddress = new Uri(apiBaseUrl);
}).AddHttpMessageHandler<CookieRequestHandler>()
	.AddHttpMessageHandler<AuthMessageHandler>();

builder.Services.AddHttpClient<IUserConfigurationApiClient, UserConfigurationApiClient>(client =>
{
	client.BaseAddress = new Uri(apiBaseUrl);
}).AddHttpMessageHandler<CookieRequestHandler>()
	.AddHttpMessageHandler<AuthMessageHandler>();

builder.Services.AddHttpClient<ITransactionCategoryGroupsApiClient, TransactionCategoryGroupsApiClient>(client =>
{
	client.BaseAddress = new Uri(apiBaseUrl);
}).AddHttpMessageHandler<CookieRequestHandler>()
	.AddHttpMessageHandler<AuthMessageHandler>();

builder.Services.AddHttpClient<ITransactionCategoriesApiClient, TransactionCategoriesApiClient>(client =>
{
	client.BaseAddress = new Uri(apiBaseUrl);
}).AddHttpMessageHandler<CookieRequestHandler>()
	.AddHttpMessageHandler<AuthMessageHandler>();

builder.Services.AddHttpClient<ITransactionsApiClient, TransactionsApiClient>(client =>
{
	client.BaseAddress = new Uri(apiBaseUrl);
}).AddHttpMessageHandler<CookieRequestHandler>()
	.AddHttpMessageHandler<AuthMessageHandler>();

builder.Services.AddHttpClient<INetWorthProjectionApiClient, NetWorthProjectionApiClient>(client =>
{
	client.BaseAddress = new Uri(apiBaseUrl);
}).AddHttpMessageHandler<CookieRequestHandler>()
	.AddHttpMessageHandler<AuthMessageHandler>();

builder.Services.AddHttpClient<InsightsApiClient>(client =>
{
	client.BaseAddress = new Uri(apiBaseUrl);
}).AddHttpMessageHandler<CookieRequestHandler>()
	.AddHttpMessageHandler<AuthMessageHandler>();

await builder.Build().RunAsync();

static string ResolveApiBaseUrl(string? configuredBaseUrl, IWebAssemblyHostEnvironment hostEnvironment)
{
	if (string.IsNullOrWhiteSpace(configuredBaseUrl))
		return hostEnvironment.IsDevelopment() ? "http://localhost:5239" : hostEnvironment.BaseAddress;

	if (Uri.TryCreate(configuredBaseUrl, UriKind.Absolute, out _))
		return configuredBaseUrl;

	if (Uri.TryCreate(new Uri(hostEnvironment.BaseAddress), configuredBaseUrl, out var resolved))
		return resolved.ToString();

	throw new InvalidOperationException($"Invalid Api:BaseUrl value '{configuredBaseUrl}'. Configure an absolute URL or relative path.");
}
