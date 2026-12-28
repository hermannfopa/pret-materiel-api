using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace PretMateriel.Api.Demo;

/// <summary>Bloque la saisie de texte libre dans la démo publique, pour éviter les contenus indésirables.</summary>
[AttributeUsage(AttributeTargets.Method)]
public class InterditEnDemoAttribute : ActionFilterAttribute
{
    public override void OnActionExecuting(ActionExecutingContext contexte)
    {
        if (!DemoEnLigne.EstActive(contexte.HttpContext.RequestServices.GetRequiredService<IConfiguration>()))
            return;

        contexte.Result = new ObjectResult(new ProblemDetails
        {
            Status = StatusCodes.Status403Forbidden,
            Title = "Désactivé dans la démo en ligne",
            Detail = "L'ajout d'équipements et d'employés est possible en lançant le projet localement."
        })
        { StatusCode = StatusCodes.Status403Forbidden };
    }
}
