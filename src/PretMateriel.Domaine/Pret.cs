namespace PretMateriel.Domaine;

/// <summary>Prêt d'un équipement à un employé pour une durée limitée.</summary>
public class Pret
{
    public const int DureeMaximaleEnJours = 30;
    public const int MaximumPretsActifsParEmploye = 3;

    public int Id { get; private set; }
    public int EquipementId { get; private set; }
    public Equipement Equipement { get; private set; } = null!;
    public int EmployeId { get; private set; }
    public Employe Employe { get; private set; } = null!;
    public DateOnly DatePret { get; private set; }
    public DateOnly DateRetourPrevue { get; private set; }
    public DateOnly? DateRetour { get; private set; }

    // Utilisé par EF Core.
    private Pret() { }

    public Pret(Equipement equipement, Employe employe, DateOnly datePret, DateOnly dateRetourPrevue)
    {
        if (dateRetourPrevue <= datePret)
            throw new ErreurMetier("La date de retour prévue doit être après la date du prêt.");

        if (dateRetourPrevue > datePret.AddDays(DureeMaximaleEnJours))
            throw new ErreurMetier($"Un prêt ne peut pas dépasser {DureeMaximaleEnJours} jours.");

        Equipement = equipement;
        EquipementId = equipement.Id;
        Employe = employe;
        EmployeId = employe.Id;
        DatePret = datePret;
        DateRetourPrevue = dateRetourPrevue;
    }

    public void Retourner(DateOnly dateRetour)
    {
        if (DateRetour is not null)
            throw new ErreurMetier("Cet équipement a déjà été retourné.");

        if (dateRetour < DatePret)
            throw new ErreurMetier("La date de retour ne peut pas précéder la date du prêt.");

        DateRetour = dateRetour;
    }

    public bool EstEnRetard(DateOnly aujourdhui) =>
        DateRetour is null && aujourdhui > DateRetourPrevue;
}
