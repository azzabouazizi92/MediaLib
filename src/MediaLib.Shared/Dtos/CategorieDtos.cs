using System.ComponentModel.DataAnnotations;

namespace MediaLib.Shared.Dtos;

public class CategorieDto
{
    public int Id { get; set; }
    public string Libelle { get; set; } = string.Empty;
    public int NombreLivres { get; set; }
}

public class CategorieCreateRequest
{
    [Required(ErrorMessage = "Le libellé est obligatoire.")]
    [StringLength(100, MinimumLength = 1)]
    public string Libelle { get; set; } = string.Empty;
}

public class CategorieUpdateRequest : CategorieCreateRequest
{
}
