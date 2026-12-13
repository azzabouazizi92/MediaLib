using System.Security.Claims;
using MediaLib.Api.Infrastructure;
using MediaLib.Api.Services;
using MediaLib.Shared;
using MediaLib.Shared.Dtos;

namespace MediaLib.Api.Endpoints;

public static class AuthEndpoints
{
    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var auth = app.MapGroup("/api/auth")
            .WithTags("Authentification");

        auth.MapPost("/inscription", async (InscriptionRequest request, IAuthService service, CancellationToken ct) =>
        {
            var utilisateur = await service.InscriptionAsync(request, ct);
            return TypedResults.Created("/api/auth/moi", utilisateur);
        })
        .WithName("Inscription")
        .WithSummary("Crée un nouveau compte avec le rôle Membre.")
        .Produces<UtilisateurDto>(StatusCodes.Status201Created)
        .ProducesValidationProblem()
        .ProducesProblem(StatusCodes.Status409Conflict)
        .AddEndpointFilter<ValidationFilter<InscriptionRequest>>()
        .RequireRateLimiting("auth")
        .AllowAnonymous();

        auth.MapPost("/connexion", async (ConnexionRequest request, IAuthService service, CancellationToken ct) =>
        {
            var reponse = await service.ConnexionAsync(request, ct);
            return TypedResults.Ok(reponse);
        })
        .WithName("Connexion")
        .WithSummary("Authentifie un utilisateur et renvoie un access token JWT et un refresh token.")
        .Produces<AuthResponse>(StatusCodes.Status200OK)
        .ProducesValidationProblem()
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .AddEndpointFilter<ValidationFilter<ConnexionRequest>>()
        .RequireRateLimiting("auth")
        .AllowAnonymous();

        auth.MapPost("/refresh", async (RefreshRequest request, IAuthService service, CancellationToken ct) =>
        {
            var reponse = await service.RefreshAsync(request, ct);
            return TypedResults.Ok(reponse);
        })
        .WithName("RafraichirToken")
        .WithSummary("Renouvelle l'access token à partir d'un refresh token valide.")
        .Produces<AuthResponse>(StatusCodes.Status200OK)
        .ProducesValidationProblem()
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .AddEndpointFilter<ValidationFilter<RefreshRequest>>()
        .RequireRateLimiting("auth")
        .AllowAnonymous();

        auth.MapPost("/deconnexion", async (RefreshRequest request, ClaimsPrincipal user, IAuthService service, CancellationToken ct) =>
        {
            var utilisateurId = user.Identity?.IsAuthenticated == true
                ? user.FindFirstValue(ClaimTypes.NameIdentifier)
                : null;

            await service.DeconnexionAsync(request, utilisateurId, ct);
            return TypedResults.NoContent();
        })
        .WithName("Deconnexion")
        .WithSummary("Révoque le refresh token fourni.")
        .Produces(StatusCodes.Status204NoContent)
        .ProducesValidationProblem()
        .AddEndpointFilter<ValidationFilter<RefreshRequest>>()
        .RequireRateLimiting("auth")
        .AllowAnonymous();

        auth.MapGet("/moi", async (ClaimsPrincipal user, IAuthService service, CancellationToken ct) =>
        {
            var utilisateurId = ObtenirUtilisateurId(user);
            var profil = await service.ProfilAsync(utilisateurId, ct);
            return TypedResults.Ok(profil);
        })
        .WithName("MonProfil")
        .WithSummary("Renvoie le profil de l'utilisateur connecté.")
        .Produces<UtilisateurDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .RequireAuthorization();

        auth.MapPut("/moi", async (ProfilUpdateRequest request, ClaimsPrincipal user, IAuthService service, CancellationToken ct) =>
        {
            var utilisateurId = ObtenirUtilisateurId(user);
            var profil = await service.ModifierProfilAsync(utilisateurId, request, ct);
            return TypedResults.Ok(profil);
        })
        .WithName("ModifierMonProfil")
        .WithSummary("Modifie le nom et le prénom de l'utilisateur connecté.")
        .Produces<UtilisateurDto>(StatusCodes.Status200OK)
        .ProducesValidationProblem()
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .AddEndpointFilter<ValidationFilter<ProfilUpdateRequest>>()
        .RequireAuthorization();

        var utilisateurs = app.MapGroup("/api/utilisateurs")
            .WithTags("Administration")
            .RequireAuthorization(Politiques.EstAdmin);

        utilisateurs.MapGet("/", async (IAuthService service, CancellationToken ct) =>
        {
            var liste = await service.ListerUtilisateursAsync(ct);
            return TypedResults.Ok(liste);
        })
        .WithName("ListerUtilisateurs")
        .WithSummary("Liste tous les utilisateurs (réservé aux administrateurs).")
        .Produces<IReadOnlyList<UtilisateurDto>>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status403Forbidden);

        utilisateurs.MapPut("/{id}/role", async (string id, ChangerRoleRequest request, IAuthService service, CancellationToken ct) =>
        {
            var utilisateur = await service.ChangerRoleAsync(id, request, ct);
            return TypedResults.Ok(utilisateur);
        })
        .WithName("ChangerRoleUtilisateur")
        .WithSummary("Change le rôle d'un utilisateur.")
        .Produces<UtilisateurDto>(StatusCodes.Status200OK)
        .ProducesValidationProblem()
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status409Conflict)
        .AddEndpointFilter<ValidationFilter<ChangerRoleRequest>>();

        utilisateurs.MapPut("/{id}/activation", async (string id, ActiverUtilisateurRequest request, IAuthService service, CancellationToken ct) =>
        {
            var utilisateur = await service.ChangerActivationAsync(id, request, ct);
            return TypedResults.Ok(utilisateur);
        })
        .WithName("ActiverDesactiverUtilisateur")
        .WithSummary("Active ou désactive un compte utilisateur.")
        .Produces<UtilisateurDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status409Conflict);

        return app;
    }

    private static string ObtenirUtilisateurId(ClaimsPrincipal user)
    {
        return user.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw MediaLibException.Unauthorized("Utilisateur non authentifié.");
    }
}
