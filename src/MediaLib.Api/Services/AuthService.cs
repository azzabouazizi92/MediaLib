using MediaLib.Api.Data;
using MediaLib.Api.Infrastructure;
using MediaLib.Api.Models;
using MediaLib.Api.Options;
using MediaLib.Shared;
using MediaLib.Shared.Dtos;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace MediaLib.Api.Services;

public interface IAuthService
{
    Task<UtilisateurDto> InscriptionAsync(InscriptionRequest request, CancellationToken ct = default);
    Task<AuthResponse> ConnexionAsync(ConnexionRequest request, CancellationToken ct = default);
    Task<AuthResponse> RefreshAsync(RefreshRequest request, CancellationToken ct = default);
    Task DeconnexionAsync(RefreshRequest request, string? utilisateurId, CancellationToken ct = default);
    Task<UtilisateurDto> ProfilAsync(string utilisateurId, CancellationToken ct = default);
    Task<UtilisateurDto> ModifierProfilAsync(string utilisateurId, ProfilUpdateRequest request, CancellationToken ct = default);
    Task<IReadOnlyList<UtilisateurDto>> ListerUtilisateursAsync(CancellationToken ct = default);
    Task<UtilisateurDto> ChangerRoleAsync(string utilisateurId, ChangerRoleRequest request, CancellationToken ct = default);
    Task<UtilisateurDto> ChangerActivationAsync(string utilisateurId, ActiverUtilisateurRequest request, CancellationToken ct = default);
}

public class AuthService : IAuthService
{
    private readonly UserManager<Utilisateur> _userManager;
    private readonly SignInManager<Utilisateur> _signInManager;
    private readonly MediaLibDbContext _context;
    private readonly ITokenService _tokenService;
    private readonly JwtOptions _jwtOptions;

    public AuthService(
        UserManager<Utilisateur> userManager,
        SignInManager<Utilisateur> signInManager,
        MediaLibDbContext context,
        ITokenService tokenService,
        IOptions<JwtOptions> jwtOptions)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _context = context;
        _tokenService = tokenService;
        _jwtOptions = jwtOptions.Value;
    }

    public async Task<UtilisateurDto> InscriptionAsync(InscriptionRequest request, CancellationToken ct = default)
    {
        var email = request.Email.Trim().ToLowerInvariant();

        if (await _userManager.FindByEmailAsync(email) is not null)
        {
            throw MediaLibException.Conflict("Un compte utilise déjà cette adresse e-mail.");
        }

        var utilisateur = new Utilisateur
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            LockoutEnabled = true,
            Nom = request.Nom.Trim(),
            Prenom = request.Prenom.Trim(),
            DateInscription = DateTime.UtcNow,
            Actif = true
        };

        var resultat = await _userManager.CreateAsync(utilisateur, request.MotDePasse);
        if (!resultat.Succeeded)
        {
            throw MediaLibException.BadRequest(string.Join(" ", resultat.Errors.Select(e => e.Description)));
        }

        await _userManager.AddToRoleAsync(utilisateur, Roles.Membre);

        return utilisateur.ToDto([Roles.Membre]);
    }

    public async Task<AuthResponse> ConnexionAsync(ConnexionRequest request, CancellationToken ct = default)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var utilisateur = await _userManager.FindByEmailAsync(email)
            ?? throw MediaLibException.Unauthorized("Adresse e-mail ou mot de passe incorrect.");

        var resultat = await _signInManager.CheckPasswordSignInAsync(utilisateur, request.MotDePasse, lockoutOnFailure: true);

        if (resultat.IsLockedOut)
        {
            throw MediaLibException.Unauthorized("Compte verrouillé après plusieurs tentatives échouées. Réessayez dans quelques minutes.");
        }

        if (!resultat.Succeeded)
        {
            throw MediaLibException.Unauthorized("Adresse e-mail ou mot de passe incorrect.");
        }

        if (!utilisateur.Actif)
        {
            throw MediaLibException.Forbidden("Votre compte est désactivé. Contactez un administrateur.");
        }

        return await GenererReponseAsync(utilisateur, ct);
    }

    public async Task<AuthResponse> RefreshAsync(RefreshRequest request, CancellationToken ct = default)
    {
        var maintenant = DateTime.UtcNow;

        var token = await _context.RefreshTokens
            .Include(t => t.Utilisateur)
            .FirstOrDefaultAsync(t => t.Token == request.RefreshToken, ct);

        if (token is null || !token.EstActif)
        {
            throw MediaLibException.Unauthorized("Refresh token invalide ou expiré. Veuillez vous reconnecter.");
        }

        if (!token.Utilisateur.Actif)
        {
            throw MediaLibException.Forbidden("Votre compte est désactivé. Contactez un administrateur.");
        }

        token.EstRevoque = true;
        token.DateRevocation = maintenant;

        return await GenererReponseAsync(token.Utilisateur, ct);
    }

    public async Task DeconnexionAsync(RefreshRequest request, string? utilisateurId, CancellationToken ct = default)
    {
        var token = await _context.RefreshTokens.FirstOrDefaultAsync(t => t.Token == request.RefreshToken, ct);
        if (token is null)
        {
            return;
        }

        if (utilisateurId is not null && token.UtilisateurId != utilisateurId)
        {
            throw MediaLibException.Forbidden("Ce refresh token n'appartient pas à l'utilisateur connecté.");
        }

        if (!token.EstRevoque)
        {
            token.EstRevoque = true;
            token.DateRevocation = DateTime.UtcNow;
            await _context.SaveChangesAsync(ct);
        }
    }

    public async Task<UtilisateurDto> ProfilAsync(string utilisateurId, CancellationToken ct = default)
    {
        var utilisateur = await _userManager.FindByIdAsync(utilisateurId)
            ?? throw MediaLibException.NotFound("Utilisateur introuvable.");

        var roles = await _userManager.GetRolesAsync(utilisateur);
        return utilisateur.ToDto(roles);
    }

    public async Task<UtilisateurDto> ModifierProfilAsync(string utilisateurId, ProfilUpdateRequest request, CancellationToken ct = default)
    {
        var utilisateur = await _userManager.FindByIdAsync(utilisateurId)
            ?? throw MediaLibException.NotFound("Utilisateur introuvable.");

        utilisateur.Nom = request.Nom.Trim();
        utilisateur.Prenom = request.Prenom.Trim();

        var resultat = await _userManager.UpdateAsync(utilisateur);
        if (!resultat.Succeeded)
        {
            throw MediaLibException.BadRequest(string.Join(" ", resultat.Errors.Select(e => e.Description)));
        }

        var roles = await _userManager.GetRolesAsync(utilisateur);
        return utilisateur.ToDto(roles);
    }

    public async Task<IReadOnlyList<UtilisateurDto>> ListerUtilisateursAsync(CancellationToken ct = default)
    {
        var utilisateurs = await _userManager.Users
            .AsNoTracking()
            .OrderBy(u => u.Nom).ThenBy(u => u.Prenom)
            .ToListAsync(ct);

        var resultat = new List<UtilisateurDto>(utilisateurs.Count);
        foreach (var utilisateur in utilisateurs)
        {
            var roles = await _userManager.GetRolesAsync(utilisateur);
            resultat.Add(utilisateur.ToDto(roles));
        }

        return resultat;
    }

    public async Task<UtilisateurDto> ChangerRoleAsync(string utilisateurId, ChangerRoleRequest request, CancellationToken ct = default)
    {
        if (!Roles.Tous.Contains(request.Role))
        {
            throw MediaLibException.BadRequest($"Rôle inconnu. Rôles autorisés : {string.Join(", ", Roles.Tous)}.");
        }

        var utilisateur = await _userManager.FindByIdAsync(utilisateurId)
            ?? throw MediaLibException.NotFound("Utilisateur introuvable.");

        var rolesActuels = await _userManager.GetRolesAsync(utilisateur);

        if (rolesActuels.Contains(Roles.Admin) && request.Role != Roles.Admin)
        {
            var administrateurs = await _userManager.GetUsersInRoleAsync(Roles.Admin);
            if (administrateurs.Count <= 1)
            {
                throw MediaLibException.Conflict("Impossible de retirer le rôle du dernier administrateur.");
            }
        }

        if (rolesActuels.Count > 0)
        {
            await _userManager.RemoveFromRolesAsync(utilisateur, rolesActuels);
        }

        await _userManager.AddToRoleAsync(utilisateur, request.Role);

        return utilisateur.ToDto([request.Role]);
    }

    public async Task<UtilisateurDto> ChangerActivationAsync(string utilisateurId, ActiverUtilisateurRequest request, CancellationToken ct = default)
    {
        var utilisateur = await _userManager.FindByIdAsync(utilisateurId)
            ?? throw MediaLibException.NotFound("Utilisateur introuvable.");

        if (utilisateur.Actif && !request.Actif)
        {
            var roles = await _userManager.GetRolesAsync(utilisateur);
            if (roles.Contains(Roles.Admin))
            {
                var administrateurs = await _userManager.GetUsersInRoleAsync(Roles.Admin);
                var adminsActifs = 0;
                foreach (var admin in administrateurs)
                {
                    if (admin.Actif)
                    {
                        adminsActifs++;
                    }
                }

                if (adminsActifs <= 1)
                {
                    throw MediaLibException.Conflict("Impossible de désactiver le dernier administrateur actif.");
                }
            }
        }

        utilisateur.Actif = request.Actif;
        var resultat = await _userManager.UpdateAsync(utilisateur);
        if (!resultat.Succeeded)
        {
            throw MediaLibException.BadRequest(string.Join(" ", resultat.Errors.Select(e => e.Description)));
        }

        if (!request.Actif)
        {
            await _context.RefreshTokens
                .Where(t => t.UtilisateurId == utilisateurId && !t.EstRevoque)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(t => t.EstRevoque, true)
                    .SetProperty(t => t.DateRevocation, DateTime.UtcNow), ct);
        }

        var rolesFinaux = await _userManager.GetRolesAsync(utilisateur);
        return utilisateur.ToDto(rolesFinaux);
    }

    private async Task<AuthResponse> GenererReponseAsync(Utilisateur utilisateur, CancellationToken ct)
    {
        var (accessToken, expiresIn) = await _tokenService.CreerAccessTokenAsync(utilisateur);
        var refreshToken = _tokenService.CreerRefreshToken();
        var maintenant = DateTime.UtcNow;

        _context.RefreshTokens.Add(new RefreshToken
        {
            Token = refreshToken,
            UtilisateurId = utilisateur.Id,
            DateCreation = maintenant,
            DateExpiration = maintenant.AddDays(_jwtOptions.RefreshTokenDays)
        });

        await _context.SaveChangesAsync(ct);

        var roles = await _userManager.GetRolesAsync(utilisateur);

        return new AuthResponse
        {
            AccessToken = accessToken,
            RefreshToken = refreshToken,
            ExpiresIn = expiresIn,
            Utilisateur = utilisateur.ToDto(roles)
        };
    }
}
