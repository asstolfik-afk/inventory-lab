using System.Net.Http.Json;
using System.Text.Json;

namespace Front04;

public sealed class StockApi(HttpClient http)
{
    public Task<T> GetAsync<T>(string path) => SendAsync<T>(HttpMethod.Get, path);
    public Task<T> PostAsync<T>(string path, object input) => SendAsync<T>(HttpMethod.Post, path, input);
    public Task<T> PutAsync<T>(string path, object input) => SendAsync<T>(HttpMethod.Put, path, input);

    public async Task DeleteAsync(string path)
    {
        using var response = await SendAsync(HttpMethod.Delete, path, null);
    }

    private async Task<T> SendAsync<T>(HttpMethod method, string path, object? input = null)
    {
        using var response = await SendAsync(method, path, input);
        return await response.Content.ReadFromJsonAsync<T>()
            ?? throw new StockApiException("Сервер вернул пустой ответ.");
    }

    private async Task<HttpResponseMessage> SendAsync(HttpMethod method, string path, object? input)
    {
        using var request = new HttpRequestMessage(method, $"api/{path}");
        if (input is not null)
            request.Content = JsonContent.Create(input);

        HttpResponseMessage response;
        try
        {
            response = await http.SendAsync(request);
        }
        catch (HttpRequestException)
        {
            throw new StockApiException("Сервис учёта недоступен. Проверьте запуск Api03 и обновите страницу.");
        }
        catch (TaskCanceledException)
        {
            throw new StockApiException("Сервис учёта не ответил вовремя. Повторите попытку.");
        }
        if (response.IsSuccessStatusCode)
            return response;

        using (response)
            throw new StockApiException(await ReadMessageAsync(response));
    }

    private static async Task<string> ReadMessageAsync(HttpResponseMessage response)
    {
        try
        {
            var detail = await response.Content.ReadFromJsonAsync<JsonElement>();
            if (detail.ValueKind == JsonValueKind.Object)
            {
                if (detail.TryGetProperty("errors", out var errors) && errors.ValueKind == JsonValueKind.Object)
                {
                    var first = errors.EnumerateObject().SelectMany(field => field.Value.EnumerateArray())
                        .FirstOrDefault();
                    if (first.ValueKind == JsonValueKind.String)
                        return first.GetString()!;
                }
                if (detail.TryGetProperty("title", out var title) && title.ValueKind == JsonValueKind.String && (int)response.StatusCode < 500)
                    return title.GetString()!;
            }
        }
        catch (JsonException)
        {
            // Some transport errors do not have a JSON body.
        }
        return $"Сервис учёта вернул ошибку ({(int)response.StatusCode}).";
    }
}

public sealed class StockApiException(string message) : Exception(message);
