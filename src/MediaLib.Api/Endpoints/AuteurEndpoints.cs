using MediaLib.Api.Infrastructure;
using MediaLib.Api.Services;
using MediaLib.Shared;
using MediaLib.Shared.Dtos;

namespace MediaLib.Api.Endpoints;

public static class AuteurEndpoints
{
    public static IEndpointRouteBuilder MapAuteurEndpoints(this IEndpointRouteBuilder app)
    {
        var auteurs = app.MapGroup("/api/auteurs").WithTags("Auteurs");

        auteurs.MapGet("/", async (IAuteurService service, CancellationToken ct) =>
        {
            var liste = await service.ListerAsync(ct);
            return TypedResults.Ok(liste);
        })
        .WithName("ListerAuteurs")
        .WithSummary("Liste tous les auteurs.")
        .Produces<IReadOnlyList<AuteurDto>>(StatusCodes.Status200OK)
        .AllowAnonymous();

        auteurs.MapGet("/{id:int}", async (int id, IAuteurService service, CancellationToken ct) =>
        {
            var auteur = await service.ObtenirAsync(id, ct);
            return TypedResults.Ok(auteur);
        })
        .WithName("ObtenirAuteur")
        .WithSummary("Renvoie le détail d'un auteur.")
        .Produces<AuteurDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .AllowAnonymous();

        auteurs.MapPost("/", async (AuteurCreateRequest request, IAuteurService service, CancellationToken ct) =>
        {
            var auteur = await service.CreerAsync(request, ct);
            return TypedResults.Created($"/api/auteurs/{auteur.Id}", auteur);
        })
        .WithName("CreerAuteur")
        .WithSummary("Crée un auteur (Bibliothécaire ou Admin).")
        .Produces<AuteurDto>(StatusCodes.Status201Created)
        .ProducesValidationProblem()
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .AddEndpointFilter<ValidationFilter<AuteurCreateRequest>>()
        .RequireAuthorization(Politiques.PeutGererCatalogue);

        auteurs.MapPut("/{id:int}", async (int id, AuteurUpdateRequest request, IAuteurService service, CancellationToken ct) =>
        {
            var auteur = await service.ModifierAsync(id, request, ct);
            return TypedResults.Ok(auteur);
        })
        .WithName("ModifierAuteur")
        .WithSummary("Modifie un auteur (Bibliothécaire ou Admin).")
        .Produces<AuteurDto>(StatusCodes.Status200OK)
        .ProducesValidationProblem()
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .AddEndpointFilter<ValidationFilter<AuteurUpdateRequest>>()
        .RequireAuthorization(Politiques.PeutGererCatalogue);

        auteurs.MapDelete("/{id:int}", async (int id, IAuteurService service, CancellationToken ct) =>
        {
            await service.SupprimerAsync(id, ct);
            return TypedResults.NoContent();
        })
        .WithName("SupprimerAuteur")
        .WithSummary("Supprime un auteur s'il n'est lié à aucun livre.")
        .Produces(StatusCodes.Status204NoContent)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status409Conflict)
        .RequireAuthorization(Politiques.PeutGererCatalogue);

        return app;
    }
}
