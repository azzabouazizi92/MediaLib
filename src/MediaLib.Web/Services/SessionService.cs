using System.Net.Http.Json;
using MediaLib.Shared.Dtos;
using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;

namespace MediaLib.Web.Services;

public class SessionService
{
    private const string CleStockage = "medialib.session";

    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ProtectedLocalStorage _stockage;
    private AuthSession? _session;
    private bool _chargementEffectue;

    public event Action? Changed;

    public SessionService(IHttpClientFactory httpClientFactory, ProtectedLocalStorage stockage)
    {
        _httpClientFactory = httpClientFactory;
        _stockage = stockage;
    }

    public async Task<AuthSession?> GetSessionAsync()
    {
        if (_chargementEffectue)
        {
            return _session;
        }

        try
        {
            var resultat = await _stockage.GetAsync<AuthSession>(CleStockage);
            if (resultat.Success && resultat.Value is not null)
            {
                _session = resultat.Value;
            }

            _chargementEffectue = true;
        }
        catch
        {
            // Hors d'un circuit interactif (prérendu), le stockage protégé n'est pas disponible.
            // On ne marque pas le chargement comme effectué afin de réessayer dans le circuit interactif.
        }

        return _session;
    }

    public async Task<ApiResult<AuthSession>> ConnexionAsync(ConnexionRequest request)
    {
        try
        {
            var client = _httpClientFactory.CreateClient("api");
            using var response = await client.PostAsJsonAsync("/api/auth/connexion", request);

            if (!response.IsSuccessStatusCode)
            {
                return ApiResult<AuthSession>.Echec((int)response.StatusCode, await ApiResult.LireErreurAsync(response));
            }

            var auth = await response.Content.ReadFromJsonAsync<AuthResponse>();
            if (auth is null)
            {
                return ApiResult<AuthSession>.Echec((int)response.StatusCode, "Réponse d'authentification invalide.");
            }

            var session = new AuthSession
            {
                AccessToken = auth.AccessToken,
                RefreshToken = auth.RefreshToken,
                ExpiresAtUtc = DateTime.UtcNow.AddSeconds(auth.ExpiresIn),
                Utilisateur = auth.Utilisateur
            };

            await SauvegarderAsync(session);
            return ApiResult<AuthSession>.Ok(session);
        }
        catch (Exception ex)
        {
            return ApiResult<AuthSession>.Echec(0, $"Impossible de contacter l'API : {ex.Message}");
        }
    }

    public async Task<ApiResult<UtilisateurDto>> InscriptionAsync(InscriptionRequest request)
    {
        try
        {
            var client = _httpClientFactory.CreateClient("api");
            using var response = await client.PostAsJsonAsync("/api/auth/inscription", request);

            if (!response.IsSuccessStatusCode)
            {
                return ApiResult<UtilisateurDto>.Echec((int)response.StatusCode, await ApiResult.LireErreurAsync(response));
            }

            var utilisateur = await response.Content.ReadFromJsonAsync<UtilisateurDto>();
            if (utilisateur is null)
            {
                return ApiResult<UtilisateurDto>.Echec((int)response.StatusCode, "Réponse d'inscription invalide.");
            }

            return ApiResult<UtilisateurDto>.Ok(utilisateur, (int)response.StatusCode);
        }
        catch (Exception ex)
        {
            return ApiResult<UtilisateurDto>.Echec(0, $"Impossible de contacter l'API : {ex.Message}");
        }
    }

    public async Task<bool> RefreshAsync()
    {
        var session = await GetSessionAsync();
        if (session is null || string.IsNullOrWhiteSpace(session.RefreshToken))
        {
            return false;
        }

        try
        {
            var client = _httpClientFactory.CreateClient("api");
            using var response = await client.PostAsJsonAsync("/api/auth/refresh", new RefreshRequest
            {
                RefreshToken = session.RefreshToken
            });

            if (!response.IsSuccessStatusCode)
            {
                return false;
            }

            var auth = await response.Content.ReadFromJsonAsync<AuthResponse>();
            if (auth is null)
            {
                return false;
            }

            await SauvegarderAsync(new AuthSession
            {
                AccessToken = auth.AccessToken,
                RefreshToken = auth.RefreshToken,
                ExpiresAtUtc = DateTime.UtcNow.AddSeconds(auth.ExpiresIn),
                Utilisateur = auth.Utilisateur
            });

            return true;
        }
        catch
        {
            return false;
        }
    }

    public async Task DeconnexionAsync()
    {
        var session = await GetSessionAsync();

        if (session is not null)
        {
            try
            {
                var client = _httpClientFactory.CreateClient("api");
                using var response = await client.PostAsJsonAsync("/api/auth/deconnexion", new RefreshRequest
                {
                    RefreshToken = session.RefreshToken
                });
            }
            catch
            {
                // La déconnexion locale doit réussir même si l'API est indisponible.
            }
        }

        await ClearAsync();
    }

    public async Task ClearAsync()
    {
        _session = null;
        _chargementEffectue = true;

        try
        {
            await _stockage.DeleteAsync(CleStockage);
        }
        catch
        {
            // Le stockage protégé peut être indisponible hors d'un circuit interactif.
        }

        Changed?.Invoke();
    }

    public async Task MettreAJourUtilisateurAsync(UtilisateurDto utilisateur)
    {
        var session = await GetSessionAsync();
        if (session is null)
        {
            return;
        }

        session.Utilisateur = utilisateur;
        await SauvegarderAsync(session);
    }

    private async Task SauvegarderAsync(AuthSession session)
    {
        _session = session;
        _chargementEffectue = true;

        try
        {
            await _stockage.SetAsync(CleStockage, session);
        }
        catch
        {
            // Le jeton reste en mémoire pour le circuit en cours.
        }

        Changed?.Invoke();
    }
}
