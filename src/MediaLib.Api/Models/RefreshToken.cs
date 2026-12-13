namespace MediaLib.Api.Models;

public class RefreshToken
{
    public int Id { get; set; }
    public string Token { get; set; } = string.Empty;

    public string UtilisateurId { get; set; } = string.Empty;
    public Utilisateur Utilisateur { get; set; } = null!;

    public DateTime DateCreation { get; set; }
    public DateTime DateExpiration { get; set; }
    public bool EstRevoque { get; set; }
    public DateTime? DateRevocation { get; set; }

    public bool EstActif => !EstRevoque && DateExpiration > DateTime.UtcNow;
}
