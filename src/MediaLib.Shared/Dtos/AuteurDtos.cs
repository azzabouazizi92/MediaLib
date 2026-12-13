using System.ComponentModel.DataAnnotations;

namespace MediaLib.Shared.Dtos;

public class AuteurDto
{
    public int Id { get; set; }
    public string Nom { get; set; } = string.Empty;
    public string Prenom { get; set; } = string.Empty;
    public string? Biographie { get; set; }
    public int NombreLivres { get; set; }
}

public class AuteurCreateRequest
{
    [Required(ErrorMessage = "Le nom est obligatoire.")]
    [StringLength(100, MinimumLength = 1)]
    public string Nom { get; set; } = string.Empty;

    [Required(ErrorMessage = "Le prénom est obligatoire.")]
    [StringLength(100, MinimumLength = 1)]
    public string Prenom { get; set; } = string.Empty;

    [StringLength(2000)]
    public string? Biographie { get; set; }
}

public class AuteurUpdateRequest : AuteurCreateRequest
{
}
