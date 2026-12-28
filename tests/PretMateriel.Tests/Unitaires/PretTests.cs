using PretMateriel.Domaine;

namespace PretMateriel.Tests.Unitaires;

public class PretTests
{
    private static readonly DateOnly Jour = new(2026, 1, 5);

    private static Pret NouveauPret(int dureeEnJours) =>
        new(new Equipement("Portable", "sn-1"), new Employe("Alex", "alex@exemple.ca"), Jour, Jour.AddDays(dureeEnJours));

    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    [InlineData(31)]
    public void Duree_invalide_est_refusee(int duree) =>
        Assert.Throws<ErreurMetier>(() => NouveauPret(duree));

    [Theory]
    [InlineData(1)]
    [InlineData(30)]
    public void Duree_aux_limites_est_acceptee(int duree) =>
        Assert.Equal(Jour.AddDays(duree), NouveauPret(duree).DateRetourPrevue);

    [Fact]
    public void Pret_est_en_retard_seulement_apres_la_date_prevue()
    {
        var pret = NouveauPret(7);

        Assert.False(pret.EstEnRetard(Jour.AddDays(7)));
        Assert.True(pret.EstEnRetard(Jour.AddDays(8)));
    }

    [Fact]
    public void Pret_retourne_n_est_plus_en_retard()
    {
        var pret = NouveauPret(7);
        pret.Retourner(Jour.AddDays(10));

        Assert.False(pret.EstEnRetard(Jour.AddDays(11)));
    }

    [Fact]
    public void Double_retour_est_refuse()
    {
        var pret = NouveauPret(7);
        pret.Retourner(Jour.AddDays(2));

        Assert.Throws<ErreurMetier>(() => pret.Retourner(Jour.AddDays(3)));
    }
}
