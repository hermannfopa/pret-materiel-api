using System.Net;
using System.Net.Http.Json;
using PretMateriel.Api;
using PretMateriel.Api.Contrats;

namespace PretMateriel.Tests.Integration;

public sealed class PretsApiTests : IDisposable
{
    private static readonly DateOnly RetourPrevu = new(2026, 1, 12);

    private readonly ApiFactory _factory = new();
    private readonly HttpClient _client;

    public PretsApiTests() => _client = _factory.CreerClient(Roles.Gestionnaire);

    public void Dispose() => _factory.Dispose();

    [Fact]
    public async Task Cycle_complet_pret_puis_retour()
    {
        var equipement = await CreerEquipement("SN-1");
        var employe = await CreerEmploye();

        var pret = await Lire<PretDto>(await Preter(equipement.Id, employe.Id), HttpStatusCode.Created);
        Assert.Equal(new DateOnly(2026, 1, 5), pret.DatePret);
        Assert.False(await EstDisponible(equipement.Id));

        var retour = await _client.PostAsync($"/api/prets/{pret.Id}/retour", null);
        Assert.Equal(new DateOnly(2026, 1, 5), (await Lire<PretDto>(retour, HttpStatusCode.OK)).DateRetour);
        Assert.True(await EstDisponible(equipement.Id));

        // Une fois retourné, l'équipement peut être prêté de nouveau.
        Assert.Equal(HttpStatusCode.Created, (await Preter(equipement.Id, employe.Id)).StatusCode);
    }

    [Fact]
    public async Task Equipement_deja_prete_retourne_409()
    {
        var equipement = await CreerEquipement("SN-1");
        var employe = await CreerEmploye();
        await Preter(equipement.Id, employe.Id);

        Assert.Equal(HttpStatusCode.Conflict, (await Preter(equipement.Id, employe.Id)).StatusCode);
    }

    [Fact]
    public async Task Quatrieme_pret_actif_retourne_409()
    {
        var employe = await CreerEmploye();
        for (var i = 1; i <= 3; i++)
            Assert.Equal(HttpStatusCode.Created, (await Preter((await CreerEquipement($"SN-{i}")).Id, employe.Id)).StatusCode);

        Assert.Equal(HttpStatusCode.Conflict, (await Preter((await CreerEquipement("SN-4")).Id, employe.Id)).StatusCode);
    }

    [Fact]
    public async Task Filtre_en_retard_ne_retourne_que_les_prets_echus()
    {
        var employe = await CreerEmploye();
        await Preter((await CreerEquipement("SN-1")).Id, employe.Id);
        await Preter((await CreerEquipement("SN-2")).Id, employe.Id, RetourPrevu.AddDays(10));

        _factory.Horloge.Maintenant = _factory.Horloge.Maintenant.AddDays(8);
        var prets = await _client.GetFromJsonAsync<List<PretDto>>("/api/prets?enRetard=true");

        var pret = Assert.Single(prets!);
        Assert.True(pret.EnRetard);
        Assert.Equal(RetourPrevu, pret.DateRetourPrevue);
    }

    [Fact]
    public async Task Liste_des_equipements_indique_la_disponibilite()
    {
        var prete = await CreerEquipement("SN-1");
        var libre = await CreerEquipement("SN-2");
        await Preter(prete.Id, (await CreerEmploye()).Id);

        // Consultation permise sans authentification.
        var liste = await _factory.CreerClient(null).GetFromJsonAsync<List<EquipementDto>>("/api/equipements");

        Assert.False(liste!.Single(e => e.Id == prete.Id).Disponible);
        Assert.True(liste!.Single(e => e.Id == libre.Id).Disponible);
    }

    [Fact]
    public async Task Employe_inexistant_retourne_404()
    {
        var equipement = await CreerEquipement("SN-1");
        Assert.Equal(HttpStatusCode.NotFound, (await Preter(equipement.Id, 999)).StatusCode);
    }

    [Fact]
    public async Task Courriel_invalide_retourne_400()
    {
        var reponse = await _client.PostAsJsonAsync("/api/employes", new CreerEmploye("Alex", "pas-un-courriel"));
        Assert.Equal(HttpStatusCode.BadRequest, reponse.StatusCode);
    }

    [Theory]
    [InlineData(null, HttpStatusCode.Unauthorized)]
    [InlineData("Lecteur", HttpStatusCode.Forbidden)]
    public async Task Prets_reserves_aux_gestionnaires(string? role, HttpStatusCode attendu)
    {
        var reponse = await _factory.CreerClient(role).GetAsync("/api/prets");
        Assert.Equal(attendu, reponse.StatusCode);
    }

    private Task<HttpResponseMessage> Preter(int equipementId, int employeId, DateOnly? retour = null) =>
        _client.PostAsJsonAsync("/api/prets", new CreerPret(equipementId, employeId, retour ?? RetourPrevu));

    private async Task<EquipementDto> CreerEquipement(string numeroSerie) =>
        await Lire<EquipementDto>(await _client.PostAsJsonAsync("/api/equipements", new CreerEquipement("Portable", numeroSerie)), HttpStatusCode.Created);

    private async Task<EmployeDto> CreerEmploye() =>
        await Lire<EmployeDto>(await _client.PostAsJsonAsync("/api/employes", new CreerEmploye("Alex", "alex@exemple.ca")), HttpStatusCode.Created);

    private async Task<bool> EstDisponible(int id) =>
        (await _client.GetFromJsonAsync<EquipementDto>($"/api/equipements/{id}"))!.Disponible;

    private static async Task<T> Lire<T>(HttpResponseMessage reponse, HttpStatusCode attendu)
    {
        Assert.Equal(attendu, reponse.StatusCode);
        return (await reponse.Content.ReadFromJsonAsync<T>())!;
    }
}
