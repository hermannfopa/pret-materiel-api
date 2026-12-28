using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PretMateriel.Api.Contrats;
using PretMateriel.Api.Services;

namespace PretMateriel.Api.Controllers;

[ApiController]
[Route("api/prets")]
[Authorize(Roles = Roles.Gestionnaire)]
public class PretsController(ServicePrets service) : ControllerBase
{
    [HttpGet]
    public Task<List<PretDto>> Lister(CancellationToken ct, [FromQuery] bool enRetard = false) =>
        service.ListerAsync(enRetard, ct);

    [HttpGet("{id:int}")]
    public async Task<ActionResult<PretDto>> Obtenir(int id, CancellationToken ct) =>
        await service.ObtenirAsync(id, ct) is { } dto ? dto : NotFound();

    [HttpPost]
    public async Task<ActionResult<PretDto>> Creer(CreerPret demande, CancellationToken ct) =>
        await service.CreerAsync(demande, ct) is { } dto
            ? CreatedAtAction(nameof(Obtenir), new { id = dto.Id }, dto)
            : NotFound();

    [HttpPost("{id:int}/retour")]
    public async Task<ActionResult<PretDto>> Retourner(int id, CancellationToken ct) =>
        await service.RetournerAsync(id, ct) is { } dto ? dto : NotFound();
}
