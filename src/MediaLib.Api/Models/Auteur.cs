namespace MediaLib.Api.Models;

public class Auteur
{
    public int Id { get; set; }
    public string Nom { get; set; } = string.Empty;
    public string Prenom { get; set; } = string.Empty;
    public string? Biographie { get; set; }

    public ICollection<Livre> Livres { get; set; } = new List<Livre>();
}
