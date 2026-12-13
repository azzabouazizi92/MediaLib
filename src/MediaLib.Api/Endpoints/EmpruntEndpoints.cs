using System.Security.Claims;
using MediaLib.Api.Infrastructure;
using MediaLib.Api.Services;
using MediaLib.Shared;
using MediaLib.Shared.Dtos;

namespace MediaLib.Api.Endpoints;

public static class EmpruntEndpoints
{
    public static IEndpointRouteBuilder MapEmpruntEndpoints(this IEndpointRouteBuilder app)
    {
        var emprunts = app.MapGroup("/api/emprunts").WithTags("Emprunts");

        emprunts.MapPost("/", async (EmpruntCreateRequest request, ClaimsPrincipal user, IEmpruntService service, CancellationToken ct) =>
        {
            var utilisateurId = ObtenirUtilisateurId(user);
            var emprunt = await service.EmprunterAsync(request.LivreId, utilisateurId, ct);
            return TypedResults.Created($"/api/emprunts/{emprunt.Id}", emprunt);
        })
        .WithName("EmprunterLivre")
        .WithSummary("Emprunte un livre pour 21 jours (5 emprunts en cours maximum).")
        .Produces<EmpruntDto>(StatusCodes.Status201Created)
        .ProducesValidationProblem()
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status409Conflict)
        .AddEndpointFilter<ValidationFilter<EmpruntCreateRequest>>()
        .RequireAuthorization(Politiques.PeutEmprunter);

        emprunts.MapGet("/moi", async (ClaimsPrincipal user, IEmpruntService service, CancellationToken ct) =>
        {
            var utilisateurId = ObtenirUtilisateurId(user);
            var liste = await service.MesEmpruntsAsync(utilisateurId, ct);
            return TypedResults.Ok(liste);
        })
        .WithName("MesEmprunts")
        .WithSummary("Renvoie les emprunts en cours et l'historique de l'utilisateur connecté.")
        .Produces<IReadOnlyList<EmpruntDto>>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .RequireAuthorization(Politiques.PeutEmprunter);

        emprunts.MapPost("/{id:int}/retour", async (int id, IEmpruntService service, CancellationToken ct) =>
        {
            var emprunt = await service.RetournerAsync(id, ct);
            return TypedResults.Ok(emprunt);
        })
        .WithName("EnregistrerRetour")
        .WithSummary("Enregistre le retour d'un livre (Bibliothécaire ou Admin).")
        .Produces<EmpruntDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status409Conflict)
        .RequireAuthorization(Politiques.PeutGererCatalogue);

        emprunts.MapGet("/", async (bool? enRetard, bool? enCours, string? utilisateurId, IEmpruntService service, CancellationToken ct) =>
        {
            var liste = await service.ListerAsync(enRetard, enCours, utilisateurId, ct);
            return TypedResults.Ok(liste);
        })
        .WithName("ListerEmprunts")
        .WithSummary("Liste tous les emprunts avec filtres « en retard » et « en cours » (Bibliothécaire ou Admin).")
        .Produces<IReadOnlyList<EmpruntDto>>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .RequireAuthorization(Politiques.PeutGererCatalogue);

        return app;
    }

    private static string ObtenirUtilisateurId(ClaimsPrincipal user)
    {
        return user.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw MediaLibException.Unauthorized("Utilisateur non authentifié.");
    }
}
