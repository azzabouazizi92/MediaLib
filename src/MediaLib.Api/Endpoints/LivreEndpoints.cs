using MediaLib.Api.Infrastructure;
using MediaLib.Api.Services;
using MediaLib.Shared;
using MediaLib.Shared.Dtos;

namespace MediaLib.Api.Endpoints;

public static class LivreEndpoints
{
    public static IEndpointRouteBuilder MapLivreEndpoints(this IEndpointRouteBuilder app)
    {
        var livres = app.MapGroup("/api/livres").WithTags("Livres");

        livres.MapGet("/", async (
            string? recherche,
            int? categorieId,
            string? tri,
            int? page,
            int? pageSize,
            ILivreService service,
            CancellationToken ct) =>
        {
            var resultat = await service.RechercherAsync(recherche, categorieId, tri, page ?? 1, pageSize ?? 10, ct);
            return TypedResults.Ok(resultat);
        })
        .WithName("ListerLivres")
        .WithSummary("Liste paginée des livres avec recherche (titre, auteur, ISBN), filtre par catégorie et tri.")
        .Produces<PagedResult<LivreDto>>(StatusCodes.Status200OK)
        .AllowAnonymous();

        livres.MapGet("/{id:int}", async (int id, ILivreService service, CancellationToken ct) =>
        {
            var livre = await service.ObtenirAsync(id, ct);
            return TypedResults.Ok(livre);
        })
        .WithName("ObtenirLivre")
        .WithSummary("Renvoie le détail d'un livre.")
        .Produces<LivreDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .AllowAnonymous();

        livres.MapPost("/", async (LivreCreateRequest request, ILivreService service, CancellationToken ct) =>
        {
            var livre = await service.CreerAsync(request, ct);
            return TypedResults.Created($"/api/livres/{livre.Id}", livre);
        })
        .WithName("CreerLivre")
        .WithSummary("Crée un nouveau livre (Bibliothécaire ou Admin).")
        .Produces<LivreDto>(StatusCodes.Status201Created)
        .ProducesValidationProblem()
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status409Conflict)
        .AddEndpointFilter<ValidationFilter<LivreCreateRequest>>()
        .RequireAuthorization(Politiques.PeutGererCatalogue);

        livres.MapPut("/{id:int}", async (int id, LivreUpdateRequest request, ILivreService service, CancellationToken ct) =>
        {
            var livre = await service.ModifierAsync(id, request, ct);
            return TypedResults.Ok(livre);
        })
        .WithName("ModifierLivre")
        .WithSummary("Modifie un livre existant (Bibliothécaire ou Admin).")
        .Produces<LivreDto>(StatusCodes.Status200OK)
        .ProducesValidationProblem()
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status409Conflict)
        .AddEndpointFilter<ValidationFilter<LivreUpdateRequest>>()
        .RequireAuthorization(Politiques.PeutGererCatalogue);

        livres.MapDelete("/{id:int}", async (int id, ILivreService service, CancellationToken ct) =>
        {
            await service.SupprimerAsync(id, ct);
            return TypedResults.NoContent();
        })
        .WithName("SupprimerLivre")
        .WithSummary("Supprime un livre (Bibliothécaire ou Admin).")
        .Produces(StatusCodes.Status204NoContent)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status409Conflict)
        .RequireAuthorization(Politiques.PeutGererCatalogue);

        return app;
    }
}
