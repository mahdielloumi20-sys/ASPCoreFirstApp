# ASPCoreFirstApp : location de films

Application ASP.NET Core MVC (.NET 10), réalisée pour la matière *Frameworks de développement* (TP1 à TP4) :
catalogue de films, location, avis des clients et comptes utilisateurs.

## Architecture

`Controller → Service → Repository → DbContext` : aucun contrôleur ne référence un `DbContext`.

| Donnée | Technologie | Base |
|---|---|---|
| Catalogue (`Movie`, `Genre`) | SQL Server, `ApplicationDbContext` | `CinemaDb` |
| Location (`Customer`, `MembershipType`, `Rental`) | SQL Server, `RentalDbContext` | `CinemaRentalDb` |
| Comptes et rôles | ASP.NET Core Identity, `AppIdentityDbContext` | `CinemaIdentityDb` |
| Avis des clients | MongoDB | `CinemaReviews` |

Les opérations qui touchent plusieurs bases (location, inscription) ne sont pas atomiques : elles sont protégées par compensation (inscription), concurrence optimiste `RowVersion` (location) et création paresseuse du client.

## Prérequis

- SDK .NET 10
- SQL Server LocalDB (`(localdb)\mssqllocaldb`)
- MongoDB en local (`mongodb://localhost:27017`)
- Outil EF Core : `dotnet tool install --global dotnet-ef`

## Installation

```powershell
# 1. Bases de données (trois contextes : --context est obligatoire)
dotnet ef database update --context ApplicationDbContext
dotnet ef database update --context RentalDbContext
dotnet ef database update --context AppIdentityDbContext

# 2. Mot de passe de l'administrateur : User Secrets (jamais dans le dépôt)
dotnet user-secrets set "SeedAdmin:Password" "<mot de passe : 8 caractères min., majuscule, minuscule, chiffre>"

# 3. Lancement
dotnet run
```

Au démarrage, les rôles `Admin` et `Customer` et le compte `admin@cinema.local` sont créés s'ils n'existent pas (l'adresse se règle dans `appsettings.json`, section `SeedAdmin`).

## Rôles et droits

| Profil | Droits |
|---|---|
| Anonyme | Liste et détails des films, liste des genres |
| Client (rôle `Customer`) | + louer un film, « Mes locations » |
| Administrateur (rôle `Admin`) | + créer, modifier, supprimer films et genres, liste des clients et des utilisateurs |

## Documentation

- Réponses aux questions **Q1 à Q11**, SQL généré, captures du scénario : [`docs/REPONSES_TP4.md`](docs/REPONSES_TP4.md)

## Versions (étiquettes Git)

- `tp3` : état du TP3 (TP1 à TP3 terminés)
- `tp4` : état final du TP4
