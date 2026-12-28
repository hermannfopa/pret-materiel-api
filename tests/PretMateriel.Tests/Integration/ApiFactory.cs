using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PretMateriel.Infrastructure;

namespace PretMateriel.Tests.Integration;

/// <summary>Démarre l'API en mémoire avec SQLite, une horloge fixe et une authentification de test.</summary>
public class ApiFactory : WebApplicationFactory<Program>
{
    private readonly SqliteConnection _connexion = new("DataSource=:memory:");

    public HorlogeFixe Horloge { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureTestServices(services =>
        {
            _connexion.Open();
            services.RemoveAll<DbContextOptions<PretMaterielContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<PretMaterielContext>>();
            services.AddDbContext<PretMaterielContext>(o => o.UseSqlite(_connexion));

            services.AddSingleton<TimeProvider>(Horloge);
            services.AddAuthentication(AuthentificationDeTest.Nom)
                .AddScheme<AuthenticationSchemeOptions, AuthentificationDeTest>(AuthentificationDeTest.Nom, null);

            using var portee = services.BuildServiceProvider().CreateScope();
            portee.ServiceProvider.GetRequiredService<PretMaterielContext>().Database.EnsureCreated();
        });
    }

    public HttpClient CreerClient(string? role)
    {
        var client = CreateClient();
        if (role is not null)
            client.DefaultRequestHeaders.Add(AuthentificationDeTest.EnTete, role);
        return client;
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
            _connexion.Dispose();
    }
}

public class HorlogeFixe : TimeProvider
{
    public DateTimeOffset Maintenant { get; set; } = new(2026, 1, 5, 12, 0, 0, TimeSpan.Zero);

    public override DateTimeOffset GetUtcNow() => Maintenant;
    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
}

public class AuthentificationDeTest(
    IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string Nom = "Test";
    public const string EnTete = "X-Role-Test";

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue(EnTete, out var role))
            return Task.FromResult(AuthenticateResult.NoResult());

        var identite = new ClaimsIdentity([new Claim(ClaimTypes.Role, role.ToString())], Nom);
        return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identite), Nom)));
    }
}
