using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using MediaLib.Api.Models;
using MediaLib.Api.Options;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace MediaLib.Api.Services;

public interface ITokenService
{
    Task<(string Token, int ExpiresInSecondes)> CreerAccessTokenAsync(Utilisateur utilisateur);
    string CreerRefreshToken();
}

public class TokenService : ITokenService
{
    private readonly JwtOptions _options;
    private readonly UserManager<Utilisateur> _userManager;

    public TokenService(IOptions<JwtOptions> options, UserManager<Utilisateur> userManager)
    {
        _options = options.Value;
        _userManager = userManager;
    }

    public async Task<(string Token, int ExpiresInSecondes)> CreerAccessTokenAsync(Utilisateur utilisateur)
    {
        var roles = await _userManager.GetRolesAsync(utilisateur);
        var maintenant = DateTime.UtcNow;
        var expiration = maintenant.AddMinutes(_options.AccessTokenMinutes);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, utilisateur.Id),
            new(ClaimTypes.NameIdentifier, utilisateur.Id),
            new(ClaimTypes.Name, $"{utilisateur.Prenom} {utilisateur.Nom}".Trim()),
            new(JwtRegisteredClaimNames.Email, utilisateur.Email ?? string.Empty),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        foreach (var role in roles)
        {
            claims.Add(new Claim(ClaimTypes.Role, role));
        }

        var cle = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.Key));
        var identifiants = new SigningCredentials(cle, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: _options.Issuer,
            audience: _options.Audience,
            claims: claims,
            notBefore: maintenant,
            expires: expiration,
            signingCredentials: identifiants);

        var jwt = new JwtSecurityTokenHandler().WriteToken(token);
        return (jwt, (int)Math.Max(0, (expiration - maintenant).TotalSeconds));
    }

    public string CreerRefreshToken()
    {
        return Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
    }
}
