using System.Net.Http.Json;
using PerFi.Blazor.Contracts;

namespace PerFi.Blazor.Services;

// Read models for the screens. A failed request throws HttpRequestException.
public sealed class InsightsApiClient(HttpClient httpClient)
{
    public async Task<T> GetAsync<T>(string path, CancellationToken cancellationToken = default)
        => await httpClient.GetFromJsonAsync<T>(path, cancellationToken)
            ?? throw new HttpRequestException($"Empty response from '{path}'.");

    public async Task<PlanPreview?> PreviewPlanAsync(object request, CancellationToken cancellationToken = default)
    {
        var response = await httpClient.PostAsJsonAsync("api/savings/plan/preview", request, cancellationToken);
        return response.IsSuccessStatusCode
            ? await response.Content.ReadFromJsonAsync<PlanPreview>(cancellationToken)
            : null;
    }
}
