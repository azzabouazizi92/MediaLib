using System.ComponentModel.DataAnnotations;

namespace MediaLib.Shared.Dtos;

public class EmpruntDto
{
    public int Id { get; set; }
    public int LivreId { get; set; }
    public string LivreTitre { get; set; } = string.Empty;
    public string UtilisateurId { get; set; } = string.Empty;
    public string UtilisateurNom { get; set; } = string.Empty;
    public DateTime DateEmprunt { get; set; }
    public DateTime DateRetourPrevue { get; set; }
    public DateTime? DateRetourEffective { get; set; }
    public bool EstEnCours => DateRetourEffective is null;
    public bool EstEnRetard => DateRetourEffective is null && DateRetourPrevue < DateTime.UtcNow;
}

public class EmpruntCreateRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "Un livre valide est obligatoire.")]
    public int LivreId { get; set; }
}
