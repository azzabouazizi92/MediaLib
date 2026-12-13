using MediaLib.Api.Data;
using MediaLib.Api.Infrastructure;
using MediaLib.Api.Models;
using MediaLib.Shared.Dtos;
using Microsoft.EntityFrameworkCore;

namespace MediaLib.Api.Services;

public interface IEmpruntService
{
    Task<EmpruntDto> EmprunterAsync(int livreId, string utilisateurId, CancellationToken ct = default);
    Task<IReadOnlyList<EmpruntDto>> MesEmpruntsAsync(string utilisateurId, CancellationToken ct = default);
    Task<IReadOnlyList<EmpruntDto>> ListerAsync(bool? enRetard, bool? enCours, string? utilisateurId, CancellationToken ct = default);
    Task<EmpruntDto> RetournerAsync(int id, CancellationToken ct = default);
}

public class EmpruntService : IEmpruntService
{
    public const int MaxEmpruntsEnCours = 5;
    public const int DureeEmpruntJours = 21;

    private readonly MediaLibDbContext _context;

    public EmpruntService(MediaLibDbContext context)
    {
        _context = context;
    }

    public async Task<EmpruntDto> EmprunterAsync(int livreId, string utilisateurId, CancellationToken ct = default)
    {
        var utilisateur = await _context.Users.FirstOrDefaultAsync(u => u.Id == utilisateurId, ct)
            ?? throw MediaLibException.NotFound("Utilisateur introuvable.");

        if (!utilisateur.Actif)
        {
            throw MediaLibException.Forbidden("Votre compte est désactivé. Contactez un administrateur.");
        }

        var enCours = await _context.Emprunts.CountAsync(e => e.UtilisateurId == utilisateurId && e.DateRetourEffective == null, ct);
        if (enCours >= MaxEmpruntsEnCours)
        {
            throw MediaLibException.Conflict($"Vous avez déjà {MaxEmpruntsEnCours} emprunts en cours. La limite est atteinte.");
        }

        var livre = await _context.Livres.FirstOrDefaultAsync(l => l.Id == livreId, ct)
            ?? throw MediaLibException.NotFound($"Le livre {livreId} est introuvable.");

        if (livre.NombreDisponibles <= 0)
        {
            throw MediaLibException.Conflict("Aucun exemplaire de ce livre n'est disponible actuellement.");
        }

        var dejaEmprunte = await _context.Emprunts.AnyAsync(e =>
            e.LivreId == livreId && e.UtilisateurId == utilisateurId && e.DateRetourEffective == null, ct);
        if (dejaEmprunte)
        {
            throw MediaLibException.Conflict("Vous empruntez déjà ce livre.");
        }

        var maintenant = DateTime.UtcNow;
        var emprunt = new Emprunt
        {
            LivreId = livre.Id,
            Livre = livre,
            UtilisateurId = utilisateur.Id,
            Utilisateur = utilisateur,
            DateEmprunt = maintenant,
            DateRetourPrevue = maintenant.AddDays(DureeEmpruntJours),
            DateRetourEffective = null
        };

        livre.NombreDisponibles--;
        _context.Emprunts.Add(emprunt);
        await _context.SaveChangesAsync(ct);

        return emprunt.ToDto();
    }

    public async Task<IReadOnlyList<EmpruntDto>> MesEmpruntsAsync(string utilisateurId, CancellationToken ct = default)
    {
        var emprunts = await _context.Emprunts
            .AsNoTracking()
            .Include(e => e.Livre)
            .Include(e => e.Utilisateur)
            .Where(e => e.UtilisateurId == utilisateurId)
            .OrderByDescending(e => e.DateEmprunt)
            .ToListAsync(ct);

        return emprunts.Select(e => e.ToDto()).ToList();
    }

    public async Task<IReadOnlyList<EmpruntDto>> ListerAsync(bool? enRetard, bool? enCours, string? utilisateurId, CancellationToken ct = default)
    {
        var query = _context.Emprunts
            .AsNoTracking()
            .Include(e => e.Livre)
            .Include(e => e.Utilisateur)
            .AsQueryable();

        var maintenant = DateTime.UtcNow;

        if (enRetard == true)
        {
            query = query.Where(e => e.DateRetourEffective == null && e.DateRetourPrevue < maintenant);
        }

        if (enCours == true)
        {
            query = query.Where(e => e.DateRetourEffective == null);
        }

        if (!string.IsNullOrWhiteSpace(utilisateurId))
        {
            query = query.Where(e => e.UtilisateurId == utilisateurId);
        }

        var emprunts = await query
            .OrderByDescending(e => e.DateEmprunt)
            .ToListAsync(ct);

        return emprunts.Select(e => e.ToDto()).ToList();
    }

    public async Task<EmpruntDto> RetournerAsync(int id, CancellationToken ct = default)
    {
        var emprunt = await _context.Emprunts
            .Include(e => e.Livre)
            .Include(e => e.Utilisateur)
            .FirstOrDefaultAsync(e => e.Id == id, ct)
            ?? throw MediaLibException.NotFound($"L'emprunt {id} est introuvable.");

        if (emprunt.DateRetourEffective is not null)
        {
            throw MediaLibException.Conflict("Ce livre a déjà été retourné.");
        }

        emprunt.DateRetourEffective = DateTime.UtcNow;
        emprunt.Livre.NombreDisponibles = Math.Min(emprunt.Livre.NombreExemplaires, emprunt.Livre.NombreDisponibles + 1);

        await _context.SaveChangesAsync(ct);

        return emprunt.ToDto();
    }
}
