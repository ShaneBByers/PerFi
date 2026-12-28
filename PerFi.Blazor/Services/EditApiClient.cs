using System.Net;
using System.Net.Http.Json;

namespace PerFi.Blazor.Services;

// Creates, updates and deletes for the screens that do not have their own client.
public sealed class EditApiClient(HttpClient httpClient)
{
    public Task<ApiResult> PostAsync(string path, object body, CancellationToken cancellationToken = default)
        => SendAsync(() => httpClient.PostAsJsonAsync(path, body, cancellationToken));

    public Task<ApiResult> PutAsync(string path, object body, CancellationToken cancellationToken = default)
        => SendAsync(() => httpClient.PutAsJsonAsync(path, body, cancellationToken));

    public Task<ApiResult> DeleteAsync(string path, CancellationToken cancellationToken = default)
        => SendAsync(() => httpClient.DeleteAsync(path, cancellationToken));

    // For a save that may be sent again: tells "created" apart from "already there".
    public async Task<(ApiResult Result, bool Created)> PostNewAsync(string path, object body, CancellationToken cancellationToken = default)
    {
        var status = default(HttpStatusCode);
        var result = await SendAsync(async () =>
        {
            var response = await httpClient.PostAsJsonAsync(path, body, cancellationToken);
            status = response.StatusCode;
            return response;
        });

        return (result, status == HttpStatusCode.Created);
    }

    private static async Task<ApiResult> SendAsync(Func<Task<HttpResponseMessage>> send)
    {
        try
        {
            using var response = await send();
            return response.IsSuccessStatusCode
                ? ApiResult.Success()
                : await ApiErrorParser.FromFailedResponseAsync(response);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            return ApiResult.Failure("Couldn’t reach the server.");
        }
    }
}
