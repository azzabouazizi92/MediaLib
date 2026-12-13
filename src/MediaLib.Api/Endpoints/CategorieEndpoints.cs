using MediaLib.Api.Infrastructure;
using MediaLib.Api.Services;
using MediaLib.Shared;
using MediaLib.Shared.Dtos;

namespace MediaLib.Api.Endpoints;

public static class CategorieEndpoints
{
    public static IEndpointRouteBuilder MapCategorieEndpoints(this IEndpointRouteBuilder app)
    {
        var categories = app.MapGroup("/api/categories").WithTags("Catégories");

        categories.MapGet("/", async (ICategorieService service, CancellationToken ct) =>
        {
            var liste = await service.ListerAsync(ct);
            return TypedResults.Ok(liste);
        })
        .WithName("ListerCategories")
        .WithSummary("Liste toutes les catégories.")
        .Produces<IReadOnlyList<CategorieDto>>(StatusCodes.Status200OK)
        .AllowAnonymous();

        categories.MapGet("/{id:int}", async (int id, ICategorieService service, CancellationToken ct) =>
        {
            var categorie = await service.ObtenirAsync(id, ct);
            return TypedResults.Ok(categorie);
        })
        .WithName("ObtenirCategorie")
        .WithSummary("Renvoie le détail d'une catégorie.")
        .Produces<CategorieDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .AllowAnonymous();

        categories.MapPost("/", async (CategorieCreateRequest request, ICategorieService service, CancellationToken ct) =>
        {
            var categorie = await service.CreerAsync(request, ct);
            return TypedResults.Created($"/api/categories/{categorie.Id}", categorie);
        })
        .WithName("CreerCategorie")
        .WithSummary("Crée une catégorie (Bibliothécaire ou Admin).")
        .Produces<CategorieDto>(StatusCodes.Status201Created)
        .ProducesValidationProblem()
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status409Conflict)
        .AddEndpointFilter<ValidationFilter<CategorieCreateRequest>>()
        .RequireAuthorization(Politiques.PeutGererCatalogue);

        categories.MapPut("/{id:int}", async (int id, CategorieUpdateRequest request, ICategorieService service, CancellationToken ct) =>
        {
            var categorie = await service.ModifierAsync(id, request, ct);
            return TypedResults.Ok(categorie);
        })
        .WithName("ModifierCategorie")
        .WithSummary("Modifie une catégorie (Bibliothécaire ou Admin).")
        .Produces<CategorieDto>(StatusCodes.Status200OK)
        .ProducesValidationProblem()
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status409Conflict)
        .AddEndpointFilter<ValidationFilter<CategorieUpdateRequest>>()
        .RequireAuthorization(Politiques.PeutGererCatalogue);

        categories.MapDelete("/{id:int}", async (int id, ICategorieService service, CancellationToken ct) =>
        {
            await service.SupprimerAsync(id, ct);
            return TypedResults.NoContent();
        })
        .WithName("SupprimerCategorie")
        .WithSummary("Supprime une catégorie si elle n'est liée à aucun livre.")
        .Produces(StatusCodes.Status204NoContent)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status409Conflict)
        .RequireAuthorization(Politiques.PeutGererCatalogue);

        return app;
    }
}
