using MediaLib.Shared.Dtos;

namespace MediaLib.Web.Services;

public class AuthSession
{
    public string AccessToken { get; set; } = string.Empty;
    public string RefreshToken { get; set; } = string.Empty;
    public DateTime ExpiresAtUtc { get; set; }
    public UtilisateurDto Utilisateur { get; set; } = new();
}
