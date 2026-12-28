using Microsoft.EntityFrameworkCore;
using PretMateriel.Domaine;
using PretMateriel.Infrastructure;

namespace PretMateriel.Api.Demo;

/// <summary>Remplit la base de démonstration avec des données fictives.</summary>
public class DonneesDemo(IServiceScopeFactory portees, TimeProvider horloge)
{
    public async Task CreerBaseAsync(CancellationToken ct)
    {
        await using var portee = portees.CreateAsyncScope();
        var db = portee.ServiceProvider.GetRequiredService<PretMaterielContext>();
        await db.Database.EnsureDeletedAsync(ct);
        await db.Database.EnsureCreatedAsync(ct);
        await ReinitialiserAsync(ct);
    }

    public async Task ReinitialiserAsync(CancellationToken ct)
    {
        await using var portee = portees.CreateAsyncScope();
        var db = portee.ServiceProvider.GetRequiredService<PretMaterielContext>();
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await db.Prets.ExecuteDeleteAsync(ct);
        await db.Equipements.ExecuteDeleteAsync(ct);
        await db.Employes.ExecuteDeleteAsync(ct);

        Equipement[] equipements =
        [
            new("Portable 14 pouces", "PC-1001"), new("Portable 16 pouces", "PC-1002"),
            new("Écran 27 pouces", "EC-2001"), new("Station d'accueil", "ST-3001"),
            new("Projecteur", "PJ-4001"), new("Casque sans fil", "CA-5001"),
            new("Tablette", "TB-6001"), new("Caméra de conférence", "CM-7001")
        ];
        Employe[] employes =
        [
            new("Alex Exemple", "alex@exemple.ca"), new("Camille Exemple", "camille@exemple.ca"),
            new("Dominique Exemple", "dominique@exemple.ca")
        ];
        var aujourdhui = DateOnly.FromDateTime(horloge.GetLocalNow().DateTime);

        db.AddRange(equipements);
        db.AddRange(employes);
        db.AddRange(
            new Pret(equipements[1], employes[0], aujourdhui.AddDays(-3), aujourdhui.AddDays(11)),
            new Pret(equipements[4], employes[1], aujourdhui.AddDays(-20), aujourdhui.AddDays(-6)));
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
    }
}

public class ReinitialisationHoraire(DonneesDemo donnees, ILogger<ReinitialisationHoraire> journal) : BackgroundService
{
    public override async Task StartAsync(CancellationToken ct)
    {
        await donnees.CreerBaseAsync(ct);
        await base.StartAsync(ct);
    }

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        using var minuterie = new PeriodicTimer(TimeSpan.FromHours(1));
        while (await minuterie.WaitForNextTickAsync(ct))
        {
            try
            {
                await donnees.ReinitialiserAsync(ct);
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                journal.LogError(e, "La remise à neuf des données de démonstration a échoué.");
            }
        }
    }
}
