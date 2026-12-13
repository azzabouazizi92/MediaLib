using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Components.Authorization;

namespace MediaLib.Web.Services;

public class MediaLibAuthenticationStateProvider : AuthenticationStateProvider
{
    private static readonly AuthenticationState Anonyme =
        new(new ClaimsPrincipal(new ClaimsIdentity()));

    private readonly SessionService _session;

    public MediaLibAuthenticationStateProvider(SessionService session)
    {
        _session = session;
        _session.Changed += Notifier;
    }

    public override async Task<AuthenticationState> GetAuthenticationStateAsync()
    {
        var session = await _session.GetSessionAsync();
        if (session is null || string.IsNullOrWhiteSpace(session.AccessToken))
        {
            return Anonyme;
        }

        var claims = ExtraireClaims(session);
        if (claims.Count == 0)
        {
            return Anonyme;
        }

        var identite = new ClaimsIdentity(claims, "jwt");
        return new AuthenticationState(new ClaimsPrincipal(identite));
    }

    private void Notifier()
    {
        NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());
    }

    private static List<Claim> ExtraireClaims(AuthSession session)
    {
        var claims = new List<Claim>();
        string? sub = null;
        string? email = null;
        var roles = new List<string>();

        try
        {
            var parties = session.AccessToken.Split('.');
            if (parties.Length >= 2)
            {
                var payload = parties[1].Replace('-', '+').Replace('_', '/');
                payload = payload.PadRight(payload.Length + (4 - payload.Length % 4) % 4, '=');

                using var document = JsonDocument.Parse(Convert.FromBase64String(payload));
                var racine = document.RootElement;

                if (racine.TryGetProperty("sub", out var claimSub) && claimSub.ValueKind == JsonValueKind.String)
                {
                    sub = claimSub.GetString();
                }

                if (racine.TryGetProperty("email", out var claimEmail) && claimEmail.ValueKind == JsonValueKind.String)
                {
                    email = claimEmail.GetString();
                }

                if (racine.TryGetProperty("role", out var claimRole))
                {
                    if (claimRole.ValueKind == JsonValueKind.String)
                    {
                        roles.Add(claimRole.GetString()!);
                    }
                    else if (claimRole.ValueKind == JsonValueKind.Array)
                    {
                        foreach (var item in claimRole.EnumerateArray())
                        {
                            if (item.ValueKind == JsonValueKind.String)
                            {
                                roles.Add(item.GetString()!);
                            }
                        }
                    }
                }
            }
        }
        catch
        {
            // Le jeton est peut-être malformé : on retombe sur les informations de session.
        }

        if (string.IsNullOrWhiteSpace(sub))
        {
            sub = session.Utilisateur.Id;
        }

        if (string.IsNullOrWhiteSpace(email))
        {
            email = session.Utilisateur.Email;
        }

        if (roles.Count == 0)
        {
            roles.AddRange(session.Utilisateur.Roles);
        }

        if (string.IsNullOrWhiteSpace(sub))
        {
            return claims;
        }

        claims.Add(new Claim(ClaimTypes.NameIdentifier, sub));
        claims.Add(new Claim(ClaimTypes.Name, $"{session.Utilisateur.Prenom} {session.Utilisateur.Nom}".Trim()));

        if (!string.IsNullOrWhiteSpace(email))
        {
            claims.Add(new Claim(ClaimTypes.Email, email));
        }

        foreach (var role in roles.Distinct())
        {
            claims.Add(new Claim(ClaimTypes.Role, role));
        }

        return claims;
    }
}
