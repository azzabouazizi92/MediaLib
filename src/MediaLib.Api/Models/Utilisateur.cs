using Microsoft.AspNetCore.Identity;

namespace MediaLib.Api.Models;

public class Utilisateur : IdentityUser
{
    public string Nom { get; set; } = string.Empty;
    public string Prenom { get; set; } = string.Empty;
    public DateTime DateInscription { get; set; } = DateTime.UtcNow;
    public bool Actif { get; set; } = true;

    public ICollection<Emprunt> Emprunts { get; set; } = new List<Emprunt>();
    public ICollection<RefreshToken> RefreshTokens { get; set; } = new List<RefreshToken>();
}
