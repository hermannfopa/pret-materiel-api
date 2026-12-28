# Prêt de matériel : API ASP.NET Core

API REST qui gère le prêt d'équipements informatiques aux employés.
Projet personnel de démonstration, avec des données fictives, réalisé avec l'aide de Claude.

[![CI](../../actions/workflows/ci.yml/badge.svg)](../../actions/workflows/ci.yml)

## Technologies

C#, .NET 10, ASP.NET Core Web API, Entity Framework Core, SQL Server, SQLite (démo et tests), JWT, Swagger, xUnit, GitHub Actions.

## Règles métier

- Un équipement ne peut avoir qu'un seul prêt actif.
- Un employé peut avoir au plus 3 prêts actifs.
- Un prêt dure de 1 à 30 jours; après la date prévue, il est signalé en retard.
- Seul le rôle `Gestionnaire` peut gérer les employés et les prêts.

## Structure

| Projet | Rôle |
|---|---|
| `PretMateriel.Domaine` | Entités et règles métier, sans dépendance externe |
| `PretMateriel.Infrastructure` | EF Core, configuration SQL Server et migrations |
| `PretMateriel.Api` | Contrôleurs, service de prêts, authentification, gestion des erreurs |
| `PretMateriel.Tests` | Tests unitaires et tests d'intégration de l'API |

## Points d'accès

| Méthode | Route | Description |
|---|---|---|
| GET | `/api/equipements`, `/api/equipements/{id}` | Équipements et disponibilité (accès libre) |
| POST | `/api/equipements` | Ajouter un équipement |
| GET, POST | `/api/employes` | Lister ou ajouter des employés |
| GET | `/api/prets?enRetard=true` | Lister les prêts, tous ou en retard |
| GET | `/api/prets/{id}` | Consulter un prêt |
| POST | `/api/prets` | Prêter un équipement |
| POST | `/api/prets/{id}/retour` | Enregistrer un retour |

## Démarrage

Prérequis : SDK .NET 10 et SQL Server (LocalDB par défaut, voir `appsettings.Development.json`).

```bash
dotnet tool restore
dotnet ef database update -p src/PretMateriel.Infrastructure -s src/PretMateriel.Api
dotnet user-jwts create --project src/PretMateriel.Api --role Gestionnaire
dotnet run --project src/PretMateriel.Api --launch-profile https
```

Ouvrir ensuite `https://localhost:7155/swagger`, cliquer sur **Authorize** et coller le jeton.

## Démo en ligne

**[Essayer la démo](https://pret-materiel-demo-bdhchpa5cefxame8.canadaeast-01.azurewebsites.net/)** (hébergée sur le plan gratuit d'Azure, donc parfois lente au premier chargement)

Avec `Demo__Active=true`, l'application affiche une page d'essai à la racine. Ce mode, prévu pour l'hébergement gratuit d'Azure App Service, diffère de l'exécution normale :

- les données fictives sont dans une base SQLite temporaire, remise à neuf toutes les heures;
- un jeton d'essai de 30 minutes est fourni sans compte, signé par une clé aléatoire gardée en mémoire;
- l'ajout d'équipements et d'employés est bloqué, et le nombre de requêtes par minute est limité.

```bash
Demo__Active=true dotnet run --project src/PretMateriel.Api --launch-profile http
```

## Tests

```bash
dotnet test
```

Les tests d'intégration utilisent SQLite en mémoire : aucun serveur n'est requis.

## Choix techniques

- **Demandes simultanées** : un index unique filtré (`DateRetour IS NULL`) empêche de prêter deux fois le même équipement. L'API répond alors 409.
- **Erreurs** : les règles métier non respectées sont renvoyées au format standard `ProblemDetails`.
- **Temps** : `TimeProvider` permet de tester les retards avec une horloge fixe.

## Limites connues

- La limite de 3 prêts par employé est vérifiée par l'application, sans verrou en base : deux demandes simultanées pourraient la dépasser.
- Les jetons viennent de l'outil de développement `dotnet user-jwts`; une mise en production demanderait un fournisseur d'identité.
