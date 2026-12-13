namespace MediaLib.Shared;

public static class Roles
{
    public const string Membre = "Membre";
    public const string Bibliothecaire = "Bibliothecaire";
    public const string Admin = "Admin";

    public static readonly string[] Tous = [Membre, Bibliothecaire, Admin];
}

public static class Politiques
{
    public const string PeutGererCatalogue = "PeutGererCatalogue";
    public const string PeutEmprunter = "PeutEmprunter";
    public const string EstAdmin = "EstAdmin";
}
