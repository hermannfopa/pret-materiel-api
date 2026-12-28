namespace PretMateriel.Domaine;

/// <summary>Violation d'une règle métier. L'API la traduit en réponse 409.</summary>
public class ErreurMetier(string message) : Exception(message);
