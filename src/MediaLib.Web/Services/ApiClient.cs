using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace MediaLib.Web.Services;

public class ApiClient
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly SessionService _session;

    public ApiClient(IHttpClientFactory httpClientFactory, SessionService session)
    {
        _httpClientFactory = httpClientFactory;
        _session = session;
    }

    public async Task<ApiResult<T>> GetAsync<T>(string url)
    {
        var response = await EnvoyerAsync(HttpMethod.Get, url, null);
        return await LireAsync<T>(response);
    }

    public async Task<ApiResult<TReponse>> PostAsync<TRequete, TReponse>(string url, TRequete corps)
    {
        var response = await EnvoyerAsync(HttpMethod.Post, url, corps);
        return await LireAsync<TReponse>(response);
    }

    public async Task<ApiResult> PostAsync<TRequete>(string url, TRequete corps)
    {
        var response = await EnvoyerAsync(HttpMethod.Post, url, corps);
        return await LireSansContenuAsync(response);
    }

    public async Task<ApiResult<TReponse>> PutAsync<TRequete, TReponse>(string url, TRequete corps)
    {
        var response = await EnvoyerAsync(HttpMethod.Put, url, corps);
        return await LireAsync<TReponse>(response);
    }

    public async Task<ApiResult> PutAsync<TRequete>(string url, TRequete corps)
    {
        var response = await EnvoyerAsync(HttpMethod.Put, url, corps);
        return await LireSansContenuAsync(response);
    }

    public async Task<ApiResult> DeleteAsync(string url)
    {
        var response = await EnvoyerAsync(HttpMethod.Delete, url, null);
        return await LireSansContenuAsync(response);
    }

    private async Task<HttpResponseMessage> EnvoyerAsync(HttpMethod methode, string url, object? corps, bool tenterRafraichissement = true)
    {
        var session = await _session.GetSessionAsync();

        if (session is not null && session.ExpiresAtUtc <= DateTime.UtcNow.AddSeconds(30))
        {
            if (await _session.RefreshAsync())
            {
                session = await _session.GetSessionAsync();
            }
            else
            {
                await _session.ClearAsync();
                session = null;
            }
        }

        var client = _httpClientFactory.CreateClient("api");
        using var request = new HttpRequestMessage(methode, url);

        if (corps is not null)
        {
            request.Content = JsonContent.Create(corps);
        }

        if (session is not null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", session.AccessToken);
        }

        var response = await client.SendAsync(request);

        if (response.StatusCode == HttpStatusCode.Unauthorized && tenterRafraichissement && session is not null)
        {
            if (await _session.RefreshAsync())
            {
                response.Dispose();
                return await EnvoyerAsync(methode, url, corps, tenterRafraichissement: false);
            }

            await _session.ClearAsync();
        }

        return response;
    }

    private static async Task<ApiResult<T>> LireAsync<T>(HttpResponseMessage response)
    {
        if (!response.IsSuccessStatusCode)
        {
            var erreur = await ApiResult.LireErreurAsync(response);
            response.Dispose();
            return ApiResult<T>.Echec((int)response.StatusCode, erreur);
        }

        if (response.StatusCode == HttpStatusCode.NoContent || response.Content.Headers.ContentLength == 0)
        {
            response.Dispose();
            return ApiResult<T>.Ok(default!);
        }

        try
        {
            var valeur = await response.Content.ReadFromJsonAsync<T>();
            return ApiResult<T>.Ok(valeur!);
        }
        catch (Exception ex)
        {
            return ApiResult<T>.Echec((int)response.StatusCode, $"Réponse invalide de l'API : {ex.Message}");
        }
        finally
        {
            response.Dispose();
        }
    }

    private static async Task<ApiResult> LireSansContenuAsync(HttpResponseMessage response)
    {
        if (!response.IsSuccessStatusCode)
        {
            var erreur = await ApiResult.LireErreurAsync(response);
            response.Dispose();
            return ApiResult.Echec((int)response.StatusCode, erreur);
        }

        response.Dispose();
        return ApiResult.Ok((int)response.StatusCode);
    }
}
