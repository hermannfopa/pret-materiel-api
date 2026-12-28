using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PretMateriel.Api.Contrats;
using PretMateriel.Api.Demo;
using PretMateriel.Domaine;
using PretMateriel.Infrastructure;

namespace PretMateriel.Api.Controllers;

[ApiController]
[Route("api/equipements")]
public class EquipementsController(PretMaterielContext db) : ControllerBase
{
    [HttpGet]
    public async Task<List<EquipementDto>> Lister(CancellationToken ct) =>
        await Projeter(db.Equipements.OrderBy(e => e.Nom)).ToListAsync(ct);

    [HttpGet("{id:int}")]
    public async Task<ActionResult<EquipementDto>> Obtenir(int id, CancellationToken ct) =>
        await Projeter(db.Equipements.Where(e => e.Id == id)).SingleOrDefaultAsync(ct) is { } dto ? dto : NotFound();

    [HttpPost]
    [InterditEnDemo]
    [Authorize(Roles = Roles.Gestionnaire)]
    public async Task<ActionResult<EquipementDto>> Creer(CreerEquipement demande, CancellationToken ct)
    {
        var equipement = new Equipement(demande.Nom, demande.NumeroSerie);
        db.Equipements.Add(equipement);
        await db.SaveChangesAsync(ct);

        var dto = new EquipementDto(equipement.Id, equipement.Nom, equipement.NumeroSerie, Disponible: true);
        return CreatedAtAction(nameof(Obtenir), new { id = dto.Id }, dto);
    }

    private IQueryable<EquipementDto> Projeter(IQueryable<Equipement> source) =>
        source.Select(e => new EquipementDto(e.Id, e.Nom, e.NumeroSerie,
            !db.Prets.Any(p => p.EquipementId == e.Id && p.DateRetour == null)));
}
