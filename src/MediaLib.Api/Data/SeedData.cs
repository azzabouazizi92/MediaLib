using MediaLib.Api.Models;
using MediaLib.Shared;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace MediaLib.Api.Data;

public static class SeedData
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<MediaLibDbContext>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<Utilisateur>>();

        await context.Database.MigrateAsync();

        foreach (var role in Roles.Tous)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }
        }

        await SeedUtilisateursAsync(userManager);
        await SeedCatalogueAsync(context);
    }

    private static async Task SeedUtilisateursAsync(UserManager<Utilisateur> userManager)
    {
        var comptes = new[]
        {
            new { Email = "membre@medialib.local", Nom = "Martin", Prenom = "Alice", MotDePasse = "Membre123!", Role = Roles.Membre },
            new { Email = "biblio@medialib.local", Nom = "Bernard", Prenom = "Bruno", MotDePasse = "Biblio123!", Role = Roles.Bibliothecaire },
            new { Email = "admin@medialib.local", Nom = "Dubois", Prenom = "Chloé", MotDePasse = "Admin123!", Role = Roles.Admin }
        };

        foreach (var compte in comptes)
        {
            var existant = await userManager.FindByEmailAsync(compte.Email);
            if (existant is not null)
            {
                continue;
            }

            var utilisateur = new Utilisateur
            {
                UserName = compte.Email,
                Email = compte.Email,
                EmailConfirmed = true,
                LockoutEnabled = true,
                Nom = compte.Nom,
                Prenom = compte.Prenom,
                DateInscription = DateTime.UtcNow,
                Actif = true
            };

            var resultat = await userManager.CreateAsync(utilisateur, compte.MotDePasse);
            if (resultat.Succeeded)
            {
                await userManager.AddToRoleAsync(utilisateur, compte.Role);
            }
        }
    }

    private static async Task SeedCatalogueAsync(MediaLibDbContext context)
    {
        if (await context.Livres.AnyAsync())
        {
            return;
        }

        var auteurs = new List<Auteur>
        {
            new() { Nom = "Hugo", Prenom = "Victor", Biographie = "Écrivain et poète français du XIXe siècle, figure du romantisme." },
            new() { Nom = "Zola", Prenom = "Émile", Biographie = "Romancier naturaliste, auteur des Rougon-Macquart." },
            new() { Nom = "Camus", Prenom = "Albert", Biographie = "Écrivain et philosophe français, prix Nobel de littérature 1957." },
            new() { Nom = "Verne", Prenom = "Jules", Biographie = "Pionnier du roman d'aventures et de science-fiction." },
            new() { Nom = "Proust", Prenom = "Marcel", Biographie = "Auteur d'À la recherche du temps perdu." },
            new() { Nom = "Saint-Exupéry", Prenom = "Antoine de", Biographie = "Aviateur et écrivain, auteur du Petit Prince." },
            new() { Nom = "Simenon", Prenom = "Georges", Biographie = "Créateur du commissaire Maigret." },
            new() { Nom = "Duras", Prenom = "Marguerite", Biographie = "Romancière et dramaturge, prix Goncourt 1984." },
            new() { Nom = "Le Clézio", Prenom = "J. M. G.", Biographie = "Écrivain franco-mauricien, prix Nobel de littérature 2008." },
            new() { Nom = "Nothomb", Prenom = "Amélie", Biographie = "Romancière belge contemporaine." }
        };

        var categories = new List<Categorie>
        {
            new() { Libelle = "Roman" },
            new() { Libelle = "Science-fiction" },
            new() { Libelle = "Policier" },
            new() { Libelle = "Essai" },
            new() { Libelle = "Jeunesse" }
        };

        context.Auteurs.AddRange(auteurs);
        context.Categories.AddRange(categories);
        await context.SaveChangesAsync();

        var ouvrages = new (string Titre, int Auteur, int Categorie, int Annee, int Exemplaires, string Resume)[]
        {
            ("Les Misérables", 0, 0, 1862, 4, "Le destin de Jean Valjean dans la France du XIXe siècle."),
            ("Notre-Dame de Paris", 0, 0, 1831, 3, "Quasimodo et Esmeralda autour de la cathédrale parisienne."),
            ("Germinal", 1, 0, 1885, 3, "La condition des mineurs du nord de la France."),
            ("L'Assommoir", 1, 0, 1877, 2, "Le quotidien ouvrier parisien et l'alcoolisme."),
            ("L'Étranger", 2, 0, 1942, 5, "Meursault face à l'absurde de l'existence."),
            ("La Peste", 2, 0, 1947, 3, "Une épidémie s'abat sur la ville d'Oran."),
            ("Vingt mille lieues sous les mers", 3, 1, 1870, 4, "Le capitaine Nemo et le Nautilus."),
            ("Le Tour du monde en quatre-vingts jours", 3, 1, 1872, 4, "Phileas Fogg parie de faire le tour du globe."),
            ("De la Terre à la Lune", 3, 1, 1865, 2, "Les débuts de la conquête spatiale imaginée."),
            ("Du côté de chez Swann", 4, 0, 1913, 2, "Premier tome d'À la recherche du temps perdu."),
            ("Le Petit Prince", 5, 4, 1943, 6, "Un aviateur rencontre un petit prince venu d'ailleurs."),
            ("Vol de nuit", 5, 0, 1931, 2, "Le courage des pilotes de l'aéropostale."),
            ("Maigret et le clochard", 6, 2, 1963, 3, "Une enquête du commissaire Maigret."),
            ("La Tête d'un homme", 6, 2, 1931, 2, "Un condamné et une course contre la montre."),
            ("L'Amant", 7, 0, 1984, 3, "Une jeunesse indochinoise et un amour interdit."),
            ("Un barrage contre le Pacifique", 7, 0, 1950, 2, "Une famille face à la misère en Indochine."),
            ("Désert", 8, 0, 1980, 2, "Lalla et les nomades du Sahara."),
            ("Le Chercheur d'or", 8, 0, 1985, 2, "Alexis à la recherche d'un trésor perdu."),
            ("Stupeur et Tremblements", 9, 0, 1999, 3, "Une expérience professionnelle au Japon."),
            ("Métaphysique des tubes", 9, 4, 2000, 2, "L'enfance racontée avec humour et poésie."),
            ("Les Fleurs du mal", 0, 3, 1857, 2, "Recueil poétique majeur de la modernité."),
            ("Le Rouge et le Noir", 1, 0, 1830, 3, "L'ascension et la chute de Julien Sorel."),
            ("Voyage au bout de la nuit", 2, 0, 1932, 2, "Le parcours de Bardamu dans un monde absurde."),
            ("Michel Strogoff", 3, 1, 1876, 3, "Un courrier du tsar traverse la Russie."),
            ("Sodome et Gomorrhe", 4, 0, 1921, 1, "Quatrième tome de la Recherche."),
            ("Terre des hommes", 5, 3, 1939, 3, "Réflexions sur la condition humaine et le courage."),
            ("L'Homme qui regardait passer les trains", 6, 2, 1938, 2, "Un drame psychologique et policier."),
            ("Écrire", 7, 3, 1993, 2, "Un essai sur l'acte d'écrire."),
            ("Ritournelle de la faim", 8, 0, 2008, 2, "Une fresque familiale sur fond d'histoire."),
            ("Hygiène de l'assassin", 9, 2, 1992, 3, "Un entretien journalistique qui tourne au drame.")
        };

        var livres = new List<Livre>();
        var index = 1;
        foreach (var ouvrage in ouvrages)
        {
            livres.Add(new Livre
            {
                Titre = ouvrage.Titre,
                Isbn = "978" + index.ToString("D10"),
                Resume = ouvrage.Resume,
                AnneePublication = ouvrage.Annee,
                NombreExemplaires = ouvrage.Exemplaires,
                NombreDisponibles = ouvrage.Exemplaires,
                AuteurId = auteurs[ouvrage.Auteur].Id,
                CategorieId = categories[ouvrage.Categorie].Id,
                CouvertureUrl = null
            });
            index++;
        }

        context.Livres.AddRange(livres);
        await context.SaveChangesAsync();
    }
}
