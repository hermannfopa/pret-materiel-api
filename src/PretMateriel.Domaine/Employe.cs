namespace PretMateriel.Domaine;

public class Employe
{
    public int Id { get; private set; }
    public string Nom { get; private set; }
    public string Courriel { get; private set; }

    public Employe(string nom, string courriel)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(nom);
        ArgumentException.ThrowIfNullOrWhiteSpace(courriel);

        Nom = nom.Trim();
        Courriel = courriel.Trim().ToLowerInvariant();
    }
}
