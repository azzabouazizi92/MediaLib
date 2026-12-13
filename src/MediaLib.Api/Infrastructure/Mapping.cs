using MediaLib.Api.Models;
using MediaLib.Shared.Dtos;

namespace MediaLib.Api.Infrastructure;

public static class Mapping
{
    public static LivreDto ToDto(this Livre livre) => new()
    {
        Id = livre.Id,
        Titre = livre.Titre,
        Isbn = livre.Isbn,
        Resume = livre.Resume,
        AnneePublication = livre.AnneePublication,
        NombreExemplaires = livre.NombreExemplaires,
        NombreDisponibles = livre.NombreDisponibles,
        CouvertureUrl = livre.CouvertureUrl,
        AuteurId = livre.AuteurId,
        AuteurNom = livre.Auteur is null ? string.Empty : $"{livre.Auteur.Prenom} {livre.Auteur.Nom}".Trim(),
        CategorieId = livre.CategorieId,
        CategorieLibelle = livre.Categorie?.Libelle ?? string.Empty
    };

    public static AuteurDto ToDto(this Auteur auteur) => new()
    {
        Id = auteur.Id,
        Nom = auteur.Nom,
        Prenom = auteur.Prenom,
        Biographie = auteur.Biographie,
        NombreLivres = auteur.Livres?.Count ?? 0
    };

    public static CategorieDto ToDto(this Categorie categorie) => new()
    {
        Id = categorie.Id,
        Libelle = categorie.Libelle,
        NombreLivres = categorie.Livres?.Count ?? 0
    };

    public static EmpruntDto ToDto(this Emprunt emprunt) => new()
    {
        Id = emprunt.Id,
        LivreId = emprunt.LivreId,
        LivreTitre = emprunt.Livre?.Titre ?? string.Empty,
        UtilisateurId = emprunt.UtilisateurId,
        UtilisateurNom = emprunt.Utilisateur is null
            ? string.Empty
            : $"{emprunt.Utilisateur.Prenom} {emprunt.Utilisateur.Nom}".Trim(),
        DateEmprunt = emprunt.DateEmprunt,
        DateRetourPrevue = emprunt.DateRetourPrevue,
        DateRetourEffective = emprunt.DateRetourEffective
    };

    public static UtilisateurDto ToDto(this Utilisateur utilisateur, IEnumerable<string> roles) => new()
    {
        Id = utilisateur.Id,
        Nom = utilisateur.Nom,
        Prenom = utilisateur.Prenom,
        Email = utilisateur.Email ?? string.Empty,
        DateInscription = utilisateur.DateInscription,
        Actif = utilisateur.Actif,
        Roles = roles.ToList()
    };
}
