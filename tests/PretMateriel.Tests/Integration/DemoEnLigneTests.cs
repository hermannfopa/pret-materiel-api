using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using PretMateriel.Api.Contrats;
using PretMateriel.Api.Demo;

namespace PretMateriel.Tests.Integration;

/// <summary>Teste la configuration réelle de la démo : vrai jeton JWT, SQLite et limite de requêtes.</summary>
public sealed class DemoEnLigneTests : IDisposable
{
    private readonly string _fichier = Path.Combine(Path.GetTempPath(), $"demo-{Guid.NewGuid():N}.db");
    private readonly List<WebApplicationFactory<Program>> _factories = [];

    public void Dispose()
    {
        _factories.ForEach(f => f.Dispose());
        SqliteConnection.ClearAllPools();
        File.Delete(_fichier);
    }

    private WebApplicationFactory<Program> Demarrer(int parMinute = 1000)
    {
        var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(b => b
            .UseEnvironment("Production")
            .UseSetting("Demo:Active", "true")
            .UseSetting("Demo:Fichier", _fichier)
            .UseSetting("Demo:RequetesParMinute", parMinute.ToString()));
        _factories.Add(factory);
        return factory;
    }

    private static async Task<HttpClient> Connecter(WebApplicationFactory<Program> factory)
    {
        var client = factory.CreateClient();
        var reponse = await (await client.PostAsync("/api/demo/jeton", null)).Content.ReadFromJsonAsync<Jeton>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", reponse!.jeton);
        return client;
    }

    [Fact]
    public async Task Page_d_accueil_et_swagger_sont_accessibles()
    {
        var client = Demarrer().CreateClient();
        Assert.Contains("Prêt de matériel", await client.GetStringAsync("/"));
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/swagger/v1/swagger.json")).StatusCode);
    }

    [Fact]
    public async Task Jeton_obligatoire_pour_les_prets()
    {
        var factory = Demarrer();
        Assert.Equal(HttpStatusCode.Unauthorized, (await factory.CreateClient().GetAsync("/api/prets")).StatusCode);

        var prets = await (await Connecter(factory)).GetFromJsonAsync<List<PretDto>>("/api/prets");
        Assert.Contains(prets!, p => p.EnRetard);
    }

    [Fact]
    public async Task Ajout_de_texte_libre_est_bloque()
    {
        var client = await Connecter(Demarrer());
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsJsonAsync("/api/employes", new CreerEmploye("X", "x@exemple.ca"))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsJsonAsync("/api/equipements", new CreerEquipement("X", "X-1"))).StatusCode);
    }

    [Fact]
    public async Task Demandes_simultanees_un_seul_pret_accepte()
    {
        var client = await Connecter(Demarrer());
        var libre = (await client.GetFromJsonAsync<List<EquipementDto>>("/api/equipements"))!.First(e => e.Disponible);
        var employe = (await client.GetFromJsonAsync<List<EmployeDto>>("/api/employes"))![2];
        var demande = new CreerPret(libre.Id, employe.Id, DateOnly.FromDateTime(DateTime.Now).AddDays(7));

        var reponses = await Task.WhenAll(Enumerable.Range(0, 10).Select(_ => client.PostAsJsonAsync("/api/prets", demande)));

        Assert.Single(reponses, r => r.StatusCode == HttpStatusCode.Created);
        Assert.Equal(9, reponses.Count(r => r.StatusCode == HttpStatusCode.Conflict));
    }

    [Fact]
    public async Task Reinitialisation_retablit_les_donnees()
    {
        var factory = Demarrer();
        var client = await Connecter(factory);
        foreach (var pret in (await client.GetFromJsonAsync<List<PretDto>>("/api/prets"))!)
            await client.PostAsync($"/api/prets/{pret.Id}/retour", null);

        await factory.Services.GetRequiredService<DonneesDemo>().ReinitialiserAsync(CancellationToken.None);

        var prets = await client.GetFromJsonAsync<List<PretDto>>("/api/prets");
        Assert.Equal(2, prets!.Count(p => p.DateRetour is null));
    }

    [Fact]
    public async Task Exces_de_requetes_retourne_429_par_visiteur()
    {
        var factory = Demarrer(parMinute: 3);

        Assert.Equal([200, 200, 200, 429], await Appeler("203.0.113.1", 4));
        Assert.Equal([200], await Appeler("203.0.113.2", 1));

        async Task<List<int>> Appeler(string adresse, int fois)
        {
            var client = factory.CreateClient();
            client.DefaultRequestHeaders.Add("X-Forwarded-For", adresse + ":5000");
            var codes = new List<int>();
            for (var i = 0; i < fois; i++)
                codes.Add((int)(await client.GetAsync("/api/equipements")).StatusCode);
            return codes;
        }
    }

    private record Jeton(string jeton);
}
