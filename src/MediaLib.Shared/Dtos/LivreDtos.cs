using System.ComponentModel.DataAnnotations;

namespace MediaLib.Shared.Dtos;

public class LivreDto
{
    public int Id { get; set; }
    public string Titre { get; set; } = string.Empty;
    public string Isbn { get; set; } = string.Empty;
    public string? Resume { get; set; }
    public int AnneePublication { get; set; }
    public int NombreExemplaires { get; set; }
    public int NombreDisponibles { get; set; }
    public string? CouvertureUrl { get; set; }
    public int AuteurId { get; set; }
    public string AuteurNom { get; set; } = string.Empty;
    public int CategorieId { get; set; }
    public string CategorieLibelle { get; set; } = string.Empty;
    public bool Disponible => NombreDisponibles > 0;
}

public class LivreCreateRequest
{
    [Required(ErrorMessage = "Le titre est obligatoire.")]
    [StringLength(200, MinimumLength = 1)]
    public string Titre { get; set; } = string.Empty;

    [Required(ErrorMessage = "L'ISBN est obligatoire.")]
    [RegularExpression(@"^(?:\d{9}[\dXx]|\d{13})$", ErrorMessage = "L'ISBN doit contenir 10 ou 13 caractères (chiffres, X autorisé en dernière position pour ISBN-10).")]
    public string Isbn { get; set; } = string.Empty;

    [StringLength(2000)]
    public string? Resume { get; set; }

    [Range(1000, 2100, ErrorMessage = "L'année de publication doit être comprise entre 1000 et 2100.")]
    public int AnneePublication { get; set; }

    [Range(1, 10000, ErrorMessage = "Le nombre d'exemplaires doit être compris entre 1 et 10000.")]
    public int NombreExemplaires { get; set; }

    [Url(ErrorMessage = "L'URL de la couverture n'est pas valide.")]
    [StringLength(500)]
    public string? CouvertureUrl { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Un auteur valide est obligatoire.")]
    public int AuteurId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Une catégorie valide est obligatoire.")]
    public int CategorieId { get; set; }
}

public class LivreUpdateRequest : LivreCreateRequest
{
}
