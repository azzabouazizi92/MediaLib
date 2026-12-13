using MediaLib.Api.Data;
using MediaLib.Api.Infrastructure;
using MediaLib.Api.Models;
using MediaLib.Shared.Dtos;
using Microsoft.EntityFrameworkCore;

namespace MediaLib.Api.Services;

public interface ICategorieService
{
    Task<IReadOnlyList<CategorieDto>> ListerAsync(CancellationToken ct = default);
    Task<CategorieDto> ObtenirAsync(int id, CancellationToken ct = default);
    Task<CategorieDto> CreerAsync(CategorieCreateRequest request, CancellationToken ct = default);
    Task<CategorieDto> ModifierAsync(int id, CategorieUpdateRequest request, CancellationToken ct = default);
    Task SupprimerAsync(int id, CancellationToken ct = default);
}

public class CategorieService : ICategorieService
{
    private readonly MediaLibDbContext _context;

    public CategorieService(MediaLibDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<CategorieDto>> ListerAsync(CancellationToken ct = default)
    {
        return await _context.Categories
            .AsNoTracking()
            .OrderBy(c => c.Libelle)
            .Select(c => new CategorieDto
            {
                Id = c.Id,
                Libelle = c.Libelle,
                NombreLivres = c.Livres.Count
            })
            .ToListAsync(ct);
    }

    public async Task<CategorieDto> ObtenirAsync(int id, CancellationToken ct = default)
    {
        var categorie = await _context.Categories
            .AsNoTracking()
            .Include(c => c.Livres)
            .FirstOrDefaultAsync(c => c.Id == id, ct)
            ?? throw MediaLibException.NotFound($"La catégorie {id} est introuvable.");

        return categorie.ToDto();
    }

    public async Task<CategorieDto> CreerAsync(CategorieCreateRequest request, CancellationToken ct = default)
    {
        var libelle = request.Libelle.Trim();

        if (await _context.Categories.AnyAsync(c => c.Libelle == libelle, ct))
        {
            throw MediaLibException.Conflict($"La catégorie « {libelle} » existe déjà.");
        }

        var categorie = new Categorie { Libelle = libelle };
        _context.Categories.Add(categorie);
        await _context.SaveChangesAsync(ct);

        return categorie.ToDto();
    }

    public async Task<CategorieDto> ModifierAsync(int id, CategorieUpdateRequest request, CancellationToken ct = default)
    {
        var categorie = await _context.Categories
            .Include(c => c.Livres)
            .FirstOrDefaultAsync(c => c.Id == id, ct)
            ?? throw MediaLibException.NotFound($"La catégorie {id} est introuvable.");

        var libelle = request.Libelle.Trim();
        if (await _context.Categories.AnyAsync(c => c.Libelle == libelle && c.Id != id, ct))
        {
            throw MediaLibException.Conflict($"Une autre catégorie utilise déjà le libellé « {libelle} ».");
        }

        categorie.Libelle = libelle;
        await _context.SaveChangesAsync(ct);

        return categorie.ToDto();
    }

    public async Task SupprimerAsync(int id, CancellationToken ct = default)
    {
        var categorie = await _context.Categories.FirstOrDefaultAsync(c => c.Id == id, ct)
            ?? throw MediaLibException.NotFound($"La catégorie {id} est introuvable.");

        if (await _context.Livres.AnyAsync(l => l.CategorieId == id, ct))
        {
            throw MediaLibException.Conflict("Cette catégorie est liée à au moins un livre et ne peut pas être supprimée.");
        }

        _context.Categories.Remove(categorie);
        await _context.SaveChangesAsync(ct);
    }
}
