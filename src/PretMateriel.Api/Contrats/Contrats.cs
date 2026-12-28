using System.ComponentModel.DataAnnotations;

namespace PretMateriel.Api.Contrats;

public record CreerEquipement(
    [Required, StringLength(100)] string Nom,
    [Required, StringLength(50)] string NumeroSerie);

public record EquipementDto(int Id, string Nom, string NumeroSerie, bool Disponible);

public record CreerEmploye(
    [Required, StringLength(100)] string Nom,
    [Required, EmailAddress, StringLength(254)] string Courriel);

public record EmployeDto(int Id, string Nom, string Courriel);

public record CreerPret(
    [Range(1, int.MaxValue)] int EquipementId,
    [Range(1, int.MaxValue)] int EmployeId,
    DateOnly DateRetourPrevue);

public record PretDto(
    int Id,
    string Equipement,
    string Employe,
    DateOnly DatePret,
    DateOnly DateRetourPrevue,
    DateOnly? DateRetour,
    bool EnRetard);
