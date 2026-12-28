using System.Security.Claims;
using System.Security.Cryptography;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using PretMateriel.Infrastructure;

namespace PretMateriel.Api.Demo;

/// <summary>
/// Mode démonstration publique (« Demo:Active » = true) : base SQLite temporaire remise à neuf
/// toutes les heures, jeton d'essai sans compte et limite de requêtes par visiteur.
/// </summary>
public static class DemoEnLigne
{
    private const string Emetteur = "pret-materiel-demo";
    private static readonly TimeSpan DureeJeton = TimeSpan.FromMinutes(30);

    public static bool EstActive(IConfiguration configuration) => configuration.GetValue<bool>("Demo:Active");

    public static void AddDemoEnLigne(this WebApplicationBuilder builder)
    {
        var fichier = builder.Configuration["Demo:Fichier"] ?? Path.Combine(Path.GetTempPath(), "pret-materiel-demo.db");
        builder.Services.AddDbContext<PretMaterielContext>(o => o.UseSqlite($"Data Source={fichier}"));
        builder.Services.AddSingleton<DonneesDemo>();
        builder.Services.AddHostedService<ReinitialisationHoraire>();

        // Clé aléatoire gardée en mémoire : aucun secret à configurer, les jetons expirent au redémarrage.
        var cle = new SymmetricSecurityKey(RandomNumberGenerator.GetBytes(32));
        builder.Services.AddSingleton(new SigningCredentials(cle, SecurityAlgorithms.HmacSha256));
        builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(o =>
            o.TokenValidationParameters = new TokenValidationParameters
            {
                ValidIssuer = Emetteur,
                ValidAudience = Emetteur,
                IssuerSigningKey = cle
            });

        // Azure App Service transmet l'adresse du visiteur dans X-Forwarded-For.
        builder.Services.Configure<ForwardedHeadersOptions>(o =>
        {
            o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
            o.KnownIPNetworks.Clear();
            o.KnownProxies.Clear();
        });

        var parMinute = builder.Configuration.GetValue("Demo:RequetesParMinute", 60);
        builder.Services.AddRateLimiter(o =>
        {
            o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            o.GlobalLimiter = PartitionedRateLimiter.CreateChained(
                PartitionedRateLimiter.Create<HttpContext, string>(http => Fenetre(http.Connection.RemoteIpAddress?.ToString() ?? "inconnu", parMinute)),
                PartitionedRateLimiter.Create<HttpContext, string>(_ => Fenetre("tous", parMinute * 10)));
        });
    }

    public static void UseDemoEnLigne(this WebApplication app)
    {
        app.UseForwardedHeaders();
        app.UseDefaultFiles();
        app.UseStaticFiles();
        app.UseRateLimiter();
    }

    public static void MapDemoEnLigne(this WebApplication app) =>
        app.MapPost("/api/demo/jeton", (SigningCredentials signature) => new
        {
            jeton = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
            {
                Issuer = Emetteur,
                Audience = Emetteur,
                Expires = DateTime.UtcNow.Add(DureeJeton),
                SigningCredentials = signature,
                Subject = new ClaimsIdentity([new Claim(ClaimTypes.Role, Roles.Gestionnaire)])
            }),
            expireDansMinutes = (int)DureeJeton.TotalMinutes
        }).WithTags("Démo");

    private static RateLimitPartition<string> Fenetre(string cle, int limite) =>
        RateLimitPartition.GetFixedWindowLimiter(cle, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = limite,
            Window = TimeSpan.FromMinutes(1)
        });
}
