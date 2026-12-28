using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using PretMateriel.Domaine;

namespace PretMateriel.Api.Services;

/// <summary>Traduit les règles métier et les doublons en réponses 409 (ProblemDetails).</summary>
public class GestionnaireErreurs(IProblemDetailsService problemes) : IExceptionHandler
{
    // Codes SQL Server : violation d'un index unique ou d'une contrainte unique.
    private static readonly int[] CodesDoublon = [2601, 2627];

    public async ValueTask<bool> TryHandleAsync(HttpContext http, Exception exception, CancellationToken ct)
    {
        var detail = exception switch
        {
            ErreurMetier e => e.Message,
            DbUpdateException { InnerException: SqlException sql } when CodesDoublon.Contains(sql.Number)
                => "Cet enregistrement existe déjà ou l'équipement vient d'être prêté.",
            _ => null
        };
        if (detail is null)
            return false;

        http.Response.StatusCode = StatusCodes.Status409Conflict;
        return await problemes.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = http,
            Exception = exception,
            ProblemDetails = new ProblemDetails { Status = StatusCodes.Status409Conflict, Title = "Opération refusée", Detail = detail }
        });
    }
}
