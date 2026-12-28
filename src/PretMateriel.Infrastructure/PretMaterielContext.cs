using Microsoft.EntityFrameworkCore;
using PretMateriel.Domaine;

namespace PretMateriel.Infrastructure;

public class PretMaterielContext(DbContextOptions<PretMaterielContext> options) : DbContext(options)
{
    public DbSet<Equipement> Equipements => Set<Equipement>();
    public DbSet<Employe> Employes => Set<Employe>();
    public DbSet<Pret> Prets => Set<Pret>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Equipement>(e =>
        {
            e.Property(x => x.Nom).HasMaxLength(100);
            e.Property(x => x.NumeroSerie).HasMaxLength(50);
            e.HasIndex(x => x.NumeroSerie).IsUnique();
        });

        modelBuilder.Entity<Employe>(e =>
        {
            e.Property(x => x.Nom).HasMaxLength(100);
            e.Property(x => x.Courriel).HasMaxLength(254);
            e.HasIndex(x => x.Courriel).IsUnique();
        });

        modelBuilder.Entity<Pret>(e =>
        {
            e.HasOne(x => x.Equipement).WithMany().HasForeignKey(x => x.EquipementId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Employe).WithMany().HasForeignKey(x => x.EmployeId).OnDelete(DeleteBehavior.Restrict);

            // Un seul prêt actif par équipement, même si deux demandes arrivent en même temps.
            e.HasIndex(x => x.EquipementId).IsUnique().HasFilter("[DateRetour] IS NULL");
        });
    }
}
