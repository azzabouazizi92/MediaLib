using MediaLib.Api.Data;
using MediaLib.Api.Infrastructure;
using MediaLib.Api.Models;
using MediaLib.Shared.Dtos;
using Microsoft.EntityFrameworkCore;

namespace MediaLib.Api.Services;

public interface IAuteurService
{
    Task<IReadOnlyList<AuteurDto>> ListerAsync(CancellationToken ct = default);
    Task<AuteurDto> ObtenirAsync(int id, CancellationToken ct = default);
    Task<AuteurDto> CreerAsync(AuteurCreateRequest request, CancellationToken ct = default);
    Task<AuteurDto> ModifierAsync(int id, AuteurUpdateRequest request, CancellationToken ct = default);
    Task SupprimerAsync(int id, CancellationToken ct = default);
}

public class AuteurService : IAuteurService
{
    private readonly MediaLibDbContext _context;

    public AuteurService(MediaLibDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<AuteurDto>> ListerAsync(CancellationToken ct = default)
    {
        return await _context.Auteurs
            .AsNoTracking()
            .OrderBy(a => a.Nom).ThenBy(a => a.Prenom)
            .Select(a => new AuteurDto
            {
                Id = a.Id,
                Nom = a.Nom,
                Prenom = a.Prenom,
                Biographie = a.Biographie,
                NombreLivres = a.Livres.Count
            })
            .ToListAsync(ct);
    }

    public async Task<AuteurDto> ObtenirAsync(int id, CancellationToken ct = default)
    {
        var auteur = await _context.Auteurs
            .AsNoTracking()
            .Include(a => a.Livres)
            .FirstOrDefaultAsync(a => a.Id == id, ct)
            ?? throw MediaLibException.NotFound($"L'auteur {id} est introuvable.");

        return auteur.ToDto();
    }

    public async Task<AuteurDto> CreerAsync(AuteurCreateRequest request, CancellationToken ct = default)
    {
        var auteur = new Auteur
        {
            Nom = request.Nom.Trim(),
            Prenom = request.Prenom.Trim(),
            Biographie = request.Biographie?.Trim()
        };

        _context.Auteurs.Add(auteur);
        await _context.SaveChangesAsync(ct);

        return auteur.ToDto();
    }

    public async Task<AuteurDto> ModifierAsync(int id, AuteurUpdateRequest request, CancellationToken ct = default)
    {
        var auteur = await _context.Auteurs
            .Include(a => a.Livres)
            .FirstOrDefaultAsync(a => a.Id == id, ct)
            ?? throw MediaLibException.NotFound($"L'auteur {id} est introuvable.");

        auteur.Nom = request.Nom.Trim();
        auteur.Prenom = request.Prenom.Trim();
        auteur.Biographie = request.Biographie?.Trim();

        await _context.SaveChangesAsync(ct);

        return auteur.ToDto();
    }

    public async Task SupprimerAsync(int id, CancellationToken ct = default)
    {
        var auteur = await _context.Auteurs.FirstOrDefaultAsync(a => a.Id == id, ct)
            ?? throw MediaLibException.NotFound($"L'auteur {id} est introuvable.");

        if (await _context.Livres.AnyAsync(l => l.AuteurId == id, ct))
        {
            throw MediaLibException.Conflict("Cet auteur est lié à au moins un livre et ne peut pas être supprimé.");
        }

        _context.Auteurs.Remove(auteur);
        await _context.SaveChangesAsync(ct);
    }
}
