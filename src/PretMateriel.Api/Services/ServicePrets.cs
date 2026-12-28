using Microsoft.EntityFrameworkCore;
using PretMateriel.Api.Contrats;
using PretMateriel.Domaine;
using PretMateriel.Infrastructure;

namespace PretMateriel.Api.Services;

public class ServicePrets(PretMaterielContext db, TimeProvider horloge)
{
    private DateOnly Aujourdhui => DateOnly.FromDateTime(horloge.GetLocalNow().DateTime);

    public async Task<List<PretDto>> ListerAsync(bool enRetardSeulement, CancellationToken ct)
    {
        var aujourdhui = Aujourdhui;
        var requete = db.Prets.AsNoTracking();

        if (enRetardSeulement)
            requete = requete.Where(p => p.DateRetour == null && p.DateRetourPrevue < aujourdhui);

        return await requete
            .OrderBy(p => p.DateRetourPrevue).ThenBy(p => p.Id)
            .Select(p => new PretDto(p.Id, p.Equipement.Nom, p.Employe.Nom, p.DatePret, p.DateRetourPrevue,
                p.DateRetour, p.DateRetour == null && p.DateRetourPrevue < aujourdhui))
            .ToListAsync(ct);
    }

    public async Task<PretDto?> ObtenirAsync(int id, CancellationToken ct)
    {
        var pret = await ChargerAsync(id, ct);
        return pret is null ? null : VersDto(pret);
    }

    /// <summary>Crée un prêt. Retourne null si l'équipement ou l'employé n'existe pas.</summary>
    public async Task<PretDto?> CreerAsync(CreerPret demande, CancellationToken ct)
    {
        var equipement = await db.Equipements.FindAsync([demande.EquipementId], ct);
        var employe = await db.Employes.FindAsync([demande.EmployeId], ct);
        if (equipement is null || employe is null)
            return null;

        if (await db.Prets.AnyAsync(p => p.EquipementId == equipement.Id && p.DateRetour == null, ct))
            throw new ErreurMetier("Cet équipement est déjà prêté.");

        var pretsActifs = await db.Prets.CountAsync(p => p.EmployeId == employe.Id && p.DateRetour == null, ct);
        if (pretsActifs >= Pret.MaximumPretsActifsParEmploye)
            throw new ErreurMetier($"Un employé ne peut pas avoir plus de {Pret.MaximumPretsActifsParEmploye} prêts actifs.");

        var pret = new Pret(equipement, employe, Aujourdhui, demande.DateRetourPrevue);
        db.Prets.Add(pret);
        await db.SaveChangesAsync(ct);
        return VersDto(pret);
    }

    public async Task<PretDto?> RetournerAsync(int id, CancellationToken ct)
    {
        var pret = await ChargerAsync(id, ct);
        if (pret is null)
            return null;

        pret.Retourner(Aujourdhui);
        await db.SaveChangesAsync(ct);
        return VersDto(pret);
    }

    private Task<Pret?> ChargerAsync(int id, CancellationToken ct) =>
        db.Prets.Include(p => p.Equipement).Include(p => p.Employe).SingleOrDefaultAsync(p => p.Id == id, ct);

    private PretDto VersDto(Pret p) =>
        new(p.Id, p.Equipement.Nom, p.Employe.Nom, p.DatePret, p.DateRetourPrevue, p.DateRetour, p.EstEnRetard(Aujourdhui));
}
