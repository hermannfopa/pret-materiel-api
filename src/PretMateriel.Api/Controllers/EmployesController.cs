using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PretMateriel.Api.Contrats;
using PretMateriel.Api.Demo;
using PretMateriel.Domaine;
using PretMateriel.Infrastructure;

namespace PretMateriel.Api.Controllers;

[ApiController]
[Route("api/employes")]
[Authorize(Roles = Roles.Gestionnaire)]
public class EmployesController(PretMaterielContext db) : ControllerBase
{
    [HttpGet]
    public async Task<List<EmployeDto>> Lister(CancellationToken ct) =>
        await db.Employes.OrderBy(e => e.Nom).Select(e => new EmployeDto(e.Id, e.Nom, e.Courriel)).ToListAsync(ct);

    [HttpPost]
    [InterditEnDemo]
    public async Task<ActionResult<EmployeDto>> Creer(CreerEmploye demande, CancellationToken ct)
    {
        var employe = new Employe(demande.Nom, demande.Courriel);
        db.Employes.Add(employe);
        await db.SaveChangesAsync(ct);
        return StatusCode(StatusCodes.Status201Created, new EmployeDto(employe.Id, employe.Nom, employe.Courriel));
    }
}
