using MediaLib.Api.Data;
using MediaLib.Api.Infrastructure;
using MediaLib.Api.Models;
using MediaLib.Shared.Dtos;
using Microsoft.EntityFrameworkCore;

namespace MediaLib.Api.Services;

public interface ILivreService
{
    Task<PagedResult<LivreDto>> RechercherAsync(string? recherche, int? categorieId, string? tri, int page, int pageSize, CancellationToken ct = default);
    Task<LivreDto> ObtenirAsync(int id, CancellationToken ct = default);
    Task<LivreDto> CreerAsync(LivreCreateRequest request, CancellationToken ct = default);
    Task<LivreDto> ModifierAsync(int id, LivreUpdateRequest request, CancellationToken ct = default);
    Task SupprimerAsync(int id, CancellationToken ct = default);
}

public class LivreService : ILivreService
{
    private readonly MediaLibDbContext _context;

    public LivreService(MediaLibDbContext context)
    {
        _context = context;
    }

    public async Task<PagedResult<LivreDto>> RechercherAsync(string? recherche, int? categorieId, string? tri, int page, int pageSize, CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = _context.Livres
            .AsNoTracking()
            .Include(l => l.Auteur)
            .Include(l => l.Categorie)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(recherche))
        {
            var terme = recherche.Trim();
            query = query.Where(l =>
                l.Titre.Contains(terme) ||
                l.Isbn.Contains(terme) ||
                l.Auteur.Nom.Contains(terme) ||
                l.Auteur.Prenom.Contains(terme));
        }

        if (categorieId.HasValue)
        {
            query = query.Where(l => l.CategorieId == categorieId.Value);
        }

        var total = await query.CountAsync(ct);

        query = tri?.ToLowerInvariant() switch
        {
            "titre" or "titre_asc" => query.OrderBy(l => l.Titre),
            "titre_desc" => query.OrderByDescending(l => l.Titre),
            "annee" or "annee_asc" => query.OrderBy(l => l.AnneePublication),
            "annee_desc" => query.OrderByDescending(l => l.AnneePublication),
            "ancien" => query.OrderBy(l => l.Id),
            _ => query.OrderByDescending(l => l.Id)
        };

        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return new PagedResult<LivreDto>
        {
            Items = items.Select(l => l.ToDto()).ToList(),
            Page = page,
            PageSize = pageSize,
            TotalCount = total
        };
    }

    public async Task<LivreDto> ObtenirAsync(int id, CancellationToken ct = default)
    {
        var livre = await _context.Livres
            .AsNoTracking()
            .Include(l => l.Auteur)
            .Include(l => l.Categorie)
            .FirstOrDefaultAsync(l => l.Id == id, ct)
            ?? throw MediaLibException.NotFound($"Le livre {id} est introuvable.");

        return livre.ToDto();
    }

    public async Task<LivreDto> CreerAsync(LivreCreateRequest request, CancellationToken ct = default)
    {
        var isbn = NormaliserIsbn(request.Isbn);

        if (await _context.Livres.AnyAsync(l => l.Isbn == isbn, ct))
        {
            throw MediaLibException.Conflict($"Un livre avec l'ISBN {isbn} existe déjà.");
        }

        var auteur = await _context.Auteurs.FirstOrDefaultAsync(a => a.Id == request.AuteurId, ct)
            ?? throw MediaLibException.BadRequest("L'auteur sélectionné n'existe pas.");

        var categorie = await _context.Categories.FirstOrDefaultAsync(c => c.Id == request.CategorieId, ct)
            ?? throw MediaLibException.BadRequest("La catégorie sélectionnée n'existe pas.");

        var livre = new Livre
        {
            Titre = request.Titre.Trim(),
            Isbn = isbn,
            Resume = request.Resume?.Trim(),
            AnneePublication = request.AnneePublication,
            NombreExemplaires = request.NombreExemplaires,
            NombreDisponibles = request.NombreExemplaires,
            CouvertureUrl = string.IsNullOrWhiteSpace(request.CouvertureUrl) ? null : request.CouvertureUrl.Trim(),
            AuteurId = auteur.Id,
            Auteur = auteur,
            CategorieId = categorie.Id,
            Categorie = categorie
        };

        _context.Livres.Add(livre);
        await _context.SaveChangesAsync(ct);

        return livre.ToDto();
    }

    public async Task<LivreDto> ModifierAsync(int id, LivreUpdateRequest request, CancellationToken ct = default)
    {
        var livre = await _context.Livres.FirstOrDefaultAsync(l => l.Id == id, ct)
            ?? throw MediaLibException.NotFound($"Le livre {id} est introuvable.");

        var isbn = NormaliserIsbn(request.Isbn);
        if (await _context.Livres.AnyAsync(l => l.Isbn == isbn && l.Id != id, ct))
        {
            throw MediaLibException.Conflict($"Un autre livre utilise déjà l'ISBN {isbn}.");
        }

        var auteur = await _context.Auteurs.FirstOrDefaultAsync(a => a.Id == request.AuteurId, ct)
            ?? throw MediaLibException.BadRequest("L'auteur sélectionné n'existe pas.");

        var categorie = await _context.Categories.FirstOrDefaultAsync(c => c.Id == request.CategorieId, ct)
            ?? throw MediaLibException.BadRequest("La catégorie sélectionnée n'existe pas.");

        var empruntsEnCours = await _context.Emprunts.CountAsync(e => e.LivreId == id && e.DateRetourEffective == null, ct);
        var disponibles = request.NombreExemplaires - empruntsEnCours;
        if (disponibles < 0)
        {
            throw MediaLibException.Conflict(
                $"Impossible de réduire à {request.NombreExemplaires} exemplaire(s) : {empruntsEnCours} emprunt(s) sont en cours.");
        }

        livre.Titre = request.Titre.Trim();
        livre.Isbn = isbn;
        livre.Resume = request.Resume?.Trim();
        livre.AnneePublication = request.AnneePublication;
        livre.NombreExemplaires = request.NombreExemplaires;
        livre.NombreDisponibles = disponibles;
        livre.CouvertureUrl = string.IsNullOrWhiteSpace(request.CouvertureUrl) ? null : request.CouvertureUrl.Trim();
        livre.AuteurId = auteur.Id;
        livre.Auteur = auteur;
        livre.CategorieId = categorie.Id;
        livre.Categorie = categorie;

        await _context.SaveChangesAsync(ct);

        return livre.ToDto();
    }

    public async Task SupprimerAsync(int id, CancellationToken ct = default)
    {
        var livre = await _context.Livres.FirstOrDefaultAsync(l => l.Id == id, ct)
            ?? throw MediaLibException.NotFound($"Le livre {id} est introuvable.");

        if (await _context.Emprunts.AnyAsync(e => e.LivreId == id, ct))
        {
            throw MediaLibException.Conflict("Ce livre est lié à des emprunts et ne peut pas être supprimé.");
        }

        _context.Livres.Remove(livre);
        await _context.SaveChangesAsync(ct);
    }

    private static string NormaliserIsbn(string isbn) => isbn.Replace(" ", string.Empty).Replace("-", string.Empty).Trim().ToUpperInvariant();
}
