namespace PretMateriel.Domaine;

public class Equipement
{
    public int Id { get; private set; }
    public string Nom { get; private set; }
    public string NumeroSerie { get; private set; }

    public Equipement(string nom, string numeroSerie)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(nom);
        ArgumentException.ThrowIfNullOrWhiteSpace(numeroSerie);

        Nom = nom.Trim();
        NumeroSerie = numeroSerie.Trim().ToUpperInvariant();
    }
}
