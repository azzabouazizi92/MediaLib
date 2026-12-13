using System.Text.Json;

namespace MediaLib.Web.Services;

public class ApiResult
{
    public bool Success { get; init; }
    public int StatusCode { get; init; }
    public string? Error { get; init; }

    public static ApiResult Ok(int statusCode = 200) => new() { Success = true, StatusCode = statusCode };

    public static ApiResult Echec(int statusCode, string error) =>
        new() { Success = false, StatusCode = statusCode, Error = error };

    public static async Task<string> LireErreurAsync(HttpResponseMessage response)
    {
        try
        {
            var texte = await response.Content.ReadAsStringAsync();
            if (string.IsNullOrWhiteSpace(texte))
            {
                return $"Erreur HTTP {(int)response.StatusCode}.";
            }

            using var document = JsonDocument.Parse(texte);
            var racine = document.RootElement;

            if (racine.TryGetProperty("detail", out var detail) && detail.ValueKind == JsonValueKind.String)
            {
                return detail.GetString() ?? texte;
            }

            if (racine.TryGetProperty("message", out var message) && message.ValueKind == JsonValueKind.String)
            {
                return message.GetString() ?? texte;
            }

            if (racine.TryGetProperty("errors", out var errors) && errors.ValueKind == JsonValueKind.Object)
            {
                var messages = new List<string>();
                foreach (var propriete in errors.EnumerateObject())
                {
                    if (propriete.Value.ValueKind == JsonValueKind.Array)
                    {
                        foreach (var item in propriete.Value.EnumerateArray())
                        {
                            if (item.ValueKind == JsonValueKind.String)
                            {
                                messages.Add(item.GetString()!);
                            }
                        }
                    }
                }

                if (messages.Count > 0)
                {
                    return string.Join(" ", messages);
                }
            }

            if (racine.TryGetProperty("title", out var title) && title.ValueKind == JsonValueKind.String)
            {
                return title.GetString() ?? texte;
            }

            return texte;
        }
        catch
        {
            return $"Erreur HTTP {(int)response.StatusCode}.";
        }
    }
}

public class ApiResult<T> : ApiResult
{
    public T? Value { get; init; }

    public static ApiResult<T> Ok(T value, int statusCode = 200) =>
        new() { Success = true, StatusCode = statusCode, Value = value };

    public static new ApiResult<T> Echec(int statusCode, string error) =>
        new() { Success = false, StatusCode = statusCode, Error = error };
}
