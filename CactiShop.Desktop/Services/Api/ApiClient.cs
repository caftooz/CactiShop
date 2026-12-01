using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using CactiShop.Desktop.Services.Interfaces;

namespace CactiShop.Desktop.Services.Api;

/// <summary>Centralized, cancellation-aware HTTP transport. Authentication state is never mutated by an arbitrary API response.</summary>
public sealed class ApiClient(HttpClient client, ISessionService session)
{
    public Task<T> GetAsync<T>(string url, CancellationToken ct = default) =>
        SendAsync<T>(new HttpRequestMessage(HttpMethod.Get, url), ct);

    public Task<T> PostAsync<T>(string url, object? body, CancellationToken ct = default) =>
        SendAsync<T>(CreateRequest(HttpMethod.Post, url, body), ct);

    public Task<T> PutAsync<T>(string url, object? body, CancellationToken ct = default) =>
        SendAsync<T>(CreateRequest(HttpMethod.Put, url, body), ct);

    public Task<T> PatchAsync<T>(string url, object? body = null, CancellationToken ct = default) =>
        SendAsync<T>(CreateRequest(HttpMethod.Patch, url, body), ct);

    public async Task SendAsync(HttpMethod method, string url, object? body = null, CancellationToken ct = default)
    {
        using var response = await SendRawAsync(CreateRequest(method, url, body), ct).ConfigureAwait(false);
    }

    public async Task<T> UploadFileAsync<T>(string url, string filePath, string fieldName = "file", CancellationToken ct = default)
    {
        await using var stream = File.OpenRead(filePath);
        using var file = new StreamContent(stream);
        file.Headers.ContentType = new MediaTypeHeaderValue(Path.GetExtension(filePath).ToLowerInvariant() switch
        {
            ".png" => "image/png",
            ".webp" => "image/webp",
            ".jpg" or ".jpeg" => "image/jpeg",
            _ => "application/octet-stream"
        });
        using var form = new MultipartFormDataContent();
        form.Add(file, fieldName, Path.GetFileName(filePath));
        using var request = new HttpRequestMessage(HttpMethod.Post, url) { Content = form };
        return await SendAsync<T>(request, ct).ConfigureAwait(false);
    }

    private async Task<T> SendAsync<T>(HttpRequestMessage request, CancellationToken ct)
    {
        using var response = await SendRawAsync(request, ct).ConfigureAwait(false);
        if (response.StatusCode == HttpStatusCode.NoContent)
        {
            throw new ApiException((int)response.StatusCode, "Сервер вернул пустой ответ.");
        }

        var value = await response.Content.ReadFromJsonAsync<T>(cancellationToken: ct).ConfigureAwait(false);
        return value is not null ? value : throw new ApiException((int)response.StatusCode, "Сервер вернул пустой ответ.");
    }

    private async Task<HttpResponseMessage> SendRawAsync(HttpRequestMessage request, CancellationToken ct)
    {
        using (request)
        {
            if (!string.IsNullOrWhiteSpace(session.Token))
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", session.Token);

            HttpResponseMessage response;
            try
            {
                response = await client.SendAsync(request, HttpCompletionOption.ResponseContentRead, ct).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (!ct.IsCancellationRequested)
            {
                throw new ApiException(408, "Сервер не ответил вовремя.");
            }

            if (response.IsSuccessStatusCode) return response;

            var status = (int)response.StatusCode;
            using (response)
                throw new ApiException(status, await ReadErrorMessageAsync(response, ct).ConfigureAwait(false));
        }
    }

    private static HttpRequestMessage CreateRequest(HttpMethod method, string url, object? body)
    {
        var request = new HttpRequestMessage(method, url);
        if (body is not null) request.Content = JsonContent.Create(body);
        return request;
    }

    private static async Task<string> ReadErrorMessageAsync(HttpResponseMessage response, CancellationToken ct)
    {
        var content = await response.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
        try
        {
            using var json = JsonDocument.Parse(content);
            if (json.RootElement.ValueKind == JsonValueKind.Object)
                foreach (var key in new[] { "message", "title", "detail" })
                    if (json.RootElement.TryGetProperty(key, out var item) && item.ValueKind == JsonValueKind.String &&
                        !string.IsNullOrWhiteSpace(item.GetString()))
                        return item.GetString()!;
        }
        catch (JsonException) { }

        return response.StatusCode switch
        {
            >= HttpStatusCode.MultipleChoices and < HttpStatusCode.BadRequest => "Укажите конечный адрес API в Api:BaseUrl (проверьте HTTPS и порт).",
            HttpStatusCode.Unauthorized => "Сервер отклонил авторизацию. Проверьте токен и права доступа.",
            HttpStatusCode.Forbidden => "Недостаточно прав для выполнения операции.",
            HttpStatusCode.NotFound => "Запрашиваемый ресурс не найден.",
            _ => string.IsNullOrWhiteSpace(content) ? $"Ошибка сервера ({(int)response.StatusCode})." : content
        };
    }
}
