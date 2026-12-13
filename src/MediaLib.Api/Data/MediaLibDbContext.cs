using MediaLib.Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace MediaLib.Api.Data;

public class MediaLibDbContext : IdentityDbContext<Utilisateur, IdentityRole, string>
{
    public MediaLibDbContext(DbContextOptions<MediaLibDbContext> options) : base(options)
    {
    }

    public DbSet<Livre> Livres => Set<Livre>();
    public DbSet<Auteur> Auteurs => Set<Auteur>();
    public DbSet<Categorie> Categories => Set<Categorie>();
    public DbSet<Emprunt> Emprunts => Set<Emprunt>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<Utilisateur>(e =>
        {
            e.Property(u => u.Nom).HasMaxLength(100).IsRequired();
            e.Property(u => u.Prenom).HasMaxLength(100).IsRequired();
        });

        builder.Entity<Auteur>(e =>
        {
            e.Property(a => a.Nom).HasMaxLength(100).IsRequired();
            e.Property(a => a.Prenom).HasMaxLength(100).IsRequired();
            e.Property(a => a.Biographie).HasMaxLength(2000);
        });

        builder.Entity<Categorie>(e =>
        {
            e.Property(c => c.Libelle).HasMaxLength(100).IsRequired();
            e.HasIndex(c => c.Libelle).IsUnique();
        });

        builder.Entity<Livre>(e =>
        {
            e.Property(l => l.Titre).HasMaxLength(200).IsRequired();
            e.Property(l => l.Isbn).HasMaxLength(13).IsRequired();
            e.Property(l => l.Resume).HasMaxLength(2000);
            e.Property(l => l.CouvertureUrl).HasMaxLength(500);

            e.HasIndex(l => l.Isbn).IsUnique();

            e.HasOne(l => l.Auteur)
                .WithMany(a => a.Livres)
                .HasForeignKey(l => l.AuteurId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(l => l.Categorie)
                .WithMany(c => c.Livres)
                .HasForeignKey(l => l.CategorieId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Emprunt>(e =>
        {
            e.HasOne(em => em.Livre)
                .WithMany(l => l.Emprunts)
                .HasForeignKey(em => em.LivreId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(em => em.Utilisateur)
                .WithMany(u => u.Emprunts)
                .HasForeignKey(em => em.UtilisateurId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasIndex(em => new { em.UtilisateurId, em.DateRetourEffective });
        });

        builder.Entity<RefreshToken>(e =>
        {
            e.Property(t => t.Token).HasMaxLength(200).IsRequired();
            e.HasIndex(t => t.Token).IsUnique();

            e.HasOne(t => t.Utilisateur)
                .WithMany(u => u.RefreshTokens)
                .HasForeignKey(t => t.UtilisateurId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
